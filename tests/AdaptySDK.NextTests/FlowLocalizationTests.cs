// The ask and its answer cross the transport, so these need the no-op bridge, as TransportTests do.
#if !UNITY_IOS && !UNITY_ANDROID

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using AdaptySDK.Noop;
using AdaptySDK.Serialization;
using AdaptySDK.TestSupport;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using NUnit.Framework.Constraints;

namespace AdaptySDK.NextTests
{
    /// <summary>
    /// Flow localization (contract 4.6.1): the create request always carries
    /// <c>preferred_locales</c> and <c>localization_strategy</c>, and a custom resolver answers
    /// <c>flow_view_did_ask_localization</c> while the view is being built. The ask cases follow
    /// the React Native SDK's <c>flow-localization-event.test.ts</c>.
    /// </summary>
    [TestFixture]
    public class FlowLocalizationTests
    {
        private const string Ask = "flow_view_did_ask_localization";
        private const string Answer = "flow_view_did_answer_localization";

        private List<KeyValuePair<string, JObject>> _sent;
        private Func<string, JObject, string> _reply;
        private TextWriter _console;
        private StringWriter _log;

        [SetUp]
        public void Setup()
        {
            _sent = new List<KeyValuePair<string, JObject>>();
            _reply = null;
            AdaptyNoop.Handler = (method, request) =>
            {
                var parsed = JObject.Parse(request);
                _sent.Add(new KeyValuePair<string, JObject>(method, parsed));
                return _reply?.Invoke(method, parsed) ?? "{\"success\":true}";
            };

            _console = Console.Out;
            _log = new StringWriter();
            Console.SetOut(_log);
        }

        [TearDown]
        public void TearDown()
        {
            AdaptyNoop.Handler = null;
            Console.SetOut(_console);
            AdaptyUILocalizationResolvers.ResetLocalizationResolvers();
        }

        /// <summary>
        /// NUnit compares two <c>JObject</c>s as plain collections of their values, so
        /// <c>{"event_id":"x"}</c> equals <c>{"eventId":"x"}</c>; this compares keys too.
        /// </summary>
        private static EqualConstraint JsonEqualTo(object expected) =>
            Is.EqualTo(expected).Using<JToken>(JToken.EqualityComparer);

        private static AdaptyFlow Flow() =>
            AdaptyJson.Deserialize<AdaptyFlow>(Snapshots.LoadResponse("flow-minimal"));

        private static string ViewReply =>
            "{\"success\":{\"id\":\"view-1\",\"placement_id\":\"p\",\"variation_id\":\"var\",\"locale\":\"pt\"}}";

        private JObject Request(string method) => _sent.Single(entry => entry.Key == method).Value;

        // The answers without the method key the transport adds, which the filter already checked.
        private List<JObject> Answers() =>
            _sent
                .Where(entry => entry.Key == Answer)
                .Select(entry =>
                {
                    Assert.That((string)entry.Value["method"], Is.EqualTo(Answer));
                    var body = (JObject)entry.Value.DeepClone();
                    body.Remove("method");
                    return body;
                })
                .ToList();

        private static string AskJson(
            string eventId,
            string resolverId,
            string extra = null,
            string preferredLocales = "[\"pt-BR\",\"en\"]",
            string locales = "[\"en\",\"pt\"]",
            string defaultLocale = "en"
        ) =>
            "{\"id\":\"" + Ask + "\""
            + (eventId is null ? "" : ",\"event_id\":\"" + eventId + "\"")
            + ",\"resolver_id\":\"" + resolverId + "\""
            + (preferredLocales is null ? "" : ",\"preferred_locales\":" + preferredLocales)
            + ",\"locales\":" + locales
            + (defaultLocale is null ? "" : ",\"default_locale\":\"" + defaultLocale + "\"")
            + (extra ?? "")
            + "}";

        // --- the create request ---

        [Test]
        public void ACallWithoutParametersSendsTheLocalizationDefaults()
        {
            AdaptyUI.CreateFlowView(Flow(), new string[0], (_, __) => { });

            var request = Request("adapty_ui_create_flow_view");
            Assert.Multiple(() =>
            {
                Assert.That(request["preferred_locales"], JsonEqualTo(new JArray()));
                Assert.That(
                    request["localization_strategy"],
                    JsonEqualTo(new JObject { ["resolver"] = "auto" })
                );
                Assert.That(request.ContainsKey("locale"), Is.False);
            });
        }

        [Test]
        public void EmptyParametersSendTheSameDefaults()
        {
            AdaptyUI.CreateFlowView(Flow(), new string[0], new AdaptyUICreateFlowViewParameters(), (_, __) => { });

            var request = Request("adapty_ui_create_flow_view");
            Assert.That(request["preferred_locales"], JsonEqualTo(new JArray()));
            Assert.That((string)request["localization_strategy"]["resolver"], Is.EqualTo("auto"));
        }

        [TestCase("auto")]
        [TestCase("system")]
        [TestCase("legacy")]
        public void ABuiltInStrategySendsItsResolverAndNoCustomId(string resolver)
        {
            var strategy = resolver == "auto"
                ? AdaptyUILocalizationStrategy.Auto
                : resolver == "system"
                    ? AdaptyUILocalizationStrategy.System
                    : AdaptyUILocalizationStrategy.Legacy;

            AdaptyUI.CreateFlowView(
                Flow(),
                new[] { "pt-BR", "en" },
                new AdaptyUICreateFlowViewParameters()
                    .SetLocalizationStrategy(strategy),
                (_, __) => { }
            );

            var request = Request("adapty_ui_create_flow_view");
            Assert.Multiple(() =>
            {
                Assert.That(request["preferred_locales"], JsonEqualTo(new JArray("pt-BR", "en")));
                Assert.That(
                    request["localization_strategy"],
                    JsonEqualTo(new JObject { ["resolver"] = resolver })
                );
            });
        }

        [Test]
        public void ACustomStrategySendsItsFallbackAndAFreshCustomId()
        {
            var parameters = new AdaptyUICreateFlowViewParameters().SetLocalizationStrategy(
                AdaptyUILocalizationStrategy.Custom((_, __) => null, AdaptyUILocalizationResolver.Legacy)
            );

            AdaptyUI.CreateFlowView(Flow(), new string[0], parameters, (_, __) => { });
            AdaptyUI.CreateFlowView(Flow(), new string[0], parameters, (_, __) => { });

            var requests = _sent.Select(entry => entry.Value).ToList();
            var first = (string)requests[0]["localization_strategy"]["custom_id"];
            var second = (string)requests[1]["localization_strategy"]["custom_id"];

            Assert.Multiple(() =>
            {
                Assert.That((string)requests[0]["localization_strategy"]["resolver"], Is.EqualTo("legacy"));
                Assert.That(first, Does.Match("^[0-9a-f]{32}$"));
                Assert.That(second, Is.Not.EqualTo(first));
                Assert.That(
                    parameters.ToString(),
                    Does.Not.Contain(first),
                    "the id is the call's, not the parameters'"
                );
            });
        }

        /// <summary>
        /// The start payload moves the request into a dictionary so the transport can encode it;
        /// the custom id added to the strategy before that has to survive the move.
        /// </summary>
        [Test]
        public void ACustomStrategyAndAStartPayloadAreSentTogether()
        {
            var parameters = new AdaptyUICreateFlowViewParameters()
                .SetLocalizationStrategy(AdaptyUILocalizationStrategy.Custom((_, __) => null))
                .SetStartPayload(new Dictionary<string, object> { { "userName", "Ann" } });

            AdaptyUI.CreateFlowView(Flow(), new[] { "pt-BR" }, parameters, (_, __) => { });

            var request = Request("adapty_ui_create_flow_view");
            Assert.Multiple(() =>
            {
                Assert.That((string)request["localization_strategy"]["custom_id"], Does.Match("^[0-9a-f]{32}$"));
                Assert.That(request["start_payload"], JsonEqualTo(JObject.Parse("{\"userName\":\"Ann\"}")));
                Assert.That(request["preferred_locales"], JsonEqualTo(JArray.Parse("[\"pt-BR\"]")));
            });
        }

        [Test]
        public void AStartPayloadThatCannotBeEncodedLeavesNoResolverBehind()
        {
            var loop = new Dictionary<string, object>();
            loop["self"] = loop;
            var parameters = new AdaptyUICreateFlowViewParameters()
                .SetLocalizationStrategy(AdaptyUILocalizationStrategy.Custom((_, __) => "pt"))
                .SetStartPayload(loop);

            AdaptyError error = null;
            AdaptyUI.CreateFlowView(Flow(), new string[0], parameters, (_, e) => error = e);

            Assert.Multiple(() =>
            {
                Assert.That(error?.Code, Is.EqualTo(AdaptyErrorCode.WrongParam));
                Assert.That(_sent, Is.Empty, "nothing should have reached the bridge");
                Assert.That(AdaptyUILocalizationResolvers.Count, Is.Zero, "the resolver was left registered");
            });
        }

        [Test]
        public void ANullStrategyMeansAuto()
        {
            var parameters = new AdaptyUICreateFlowViewParameters()
                .SetLocalizationStrategy(AdaptyUILocalizationStrategy.System)
                .SetLocalizationStrategy(null);

            Assert.That(parameters.LocalizationStrategy, Is.SameAs(AdaptyUILocalizationStrategy.Auto));
        }

        [Test]
        public void PreferredLocalesAreSentInOrder()
        {
            AdaptyUI.CreateFlowView(Flow(), new List<string> { "pt-BR", "en", "de" }, (_, __) => { });

            Assert.That(
                Request("adapty_ui_create_flow_view")["preferred_locales"],
                JsonEqualTo(new JArray("pt-BR", "en", "de"))
            );
        }

        /// <summary>
        /// As the native SDKs do: blank identifiers are dropped and the rest trimmed, so a
        /// <c>string</c> variable that was passed to the retired <c>SetLocale</c> can be wrapped in
        /// an array unchanged, null included.
        /// </summary>
        [TestCase(new[] { "es" }, new[] { "es" })]
        [TestCase(new[] { " pt-BR ", "", null, "  ", "en" }, new[] { "pt-BR", "en" })]
        [TestCase(new string[] { null }, new string[0])]
        public void BlankPreferredLocalesAreDropped(string[] given, string[] expected)
        {
            AdaptyUI.CreateFlowView(Flow(), given, (_, __) => { });

            Assert.That(
                Request("adapty_ui_create_flow_view")["preferred_locales"],
                JsonEqualTo(new JArray(expected))
            );
        }

        [Test]
        public void NullPreferredLocalesFailWithWrongParamAndSendNothing()
        {
            var calls = new List<(AdaptyUIFlowView view, AdaptyError error)>();

            AdaptyUI.CreateFlowView(
                Flow(),
                null,
                new AdaptyUICreateFlowViewParameters().SetLocalizationStrategy(
                    AdaptyUILocalizationStrategy.Custom((_, __) => "pt")
                ),
                (created, error) => calls.Add((created, error))
            );

            Assert.Multiple(() =>
            {
                Assert.That(calls, Has.Count.EqualTo(1), "the completion handler is called once");
                Assert.That(calls[0].error?.Code, Is.EqualTo(AdaptyErrorCode.WrongParam));
                Assert.That(calls[0].error?.Detail, Does.Contain("preferredLocales is null"));
                Assert.That(calls[0].view, Is.Null);
                Assert.That(_sent, Is.Empty);
                Assert.That(AdaptyUILocalizationResolvers.Count, Is.Zero, "nothing to answer, so nothing registered");
            });
        }

        [Test]
        public void TheShortOverloadFailsNullPreferredLocalesToo()
        {
            var calls = new List<AdaptyError>();

            AdaptyUI.CreateFlowView(Flow(), (IReadOnlyList<string>)null, (_, error) => calls.Add(error));

            Assert.That(calls.Select(e => e?.Code), Is.EqualTo(new AdaptyErrorCode?[] { AdaptyErrorCode.WrongParam }));
            Assert.That(_sent, Is.Empty);
        }

        [Test]
        public void DuplicatePreferredLocalesAreSentAsGiven()
        {
            AdaptyUI.CreateFlowView(Flow(), new[] { "en", "pt", "en" }, (_, __) => { });

            Assert.That(
                Request("adapty_ui_create_flow_view")["preferred_locales"],
                JsonEqualTo(new JArray("en", "pt", "en")),
                "the native SDKs keep duplicates, so the SDK does not dedupe on their behalf"
            );
        }

        /// <summary>
        /// The 4.4 signatures and the old locale API fail the build with a message that points to
        /// the preferred locales and the docs, as the native SDKs' old locale API does.
        /// </summary>
        [TestCase(typeof(AdaptyUI), "CreateFlowView", new[] { typeof(AdaptyFlow), typeof(Action<AdaptyUIFlowView, AdaptyError>) })]
        [TestCase(typeof(AdaptyUI), "CreateFlowView", new[] { typeof(AdaptyFlow), typeof(AdaptyUICreateFlowViewParameters), typeof(Action<AdaptyUIFlowView, AdaptyError>) })]
        [TestCase(typeof(AdaptyUICreateFlowViewParameters), "SetLocale", new[] { typeof(string) })]
        public void TheRetiredSignaturesFailTheBuildPointingToTheDocs(Type type, string name, Type[] parameters)
        {
            var obsolete = type.GetMethod(name, parameters)?.GetCustomAttribute<ObsoleteAttribute>();

            Assert.That(obsolete?.IsError, Is.True, "meant to fail the build");
            Assert.That(obsolete.Message, Does.Contain("preferredLocales").And.Contain("https://adapty.io/docs/"));
        }

        [Test]
        public void TheRetiredLocalePropertyFailsTheBuild()
        {
            var obsolete = typeof(AdaptyUICreateFlowViewParameters)
                .GetProperty("Locale")
                .GetCustomAttribute<ObsoleteAttribute>();

            Assert.That(obsolete?.IsError, Is.True);
            Assert.That(obsolete.Message, Is.EqualTo(AdaptyUI.PreferredLocalesRequired));
        }

        /// <summary>
        /// Reached only by reflection, since the build refuses them: the old overloads build the
        /// view in the flow's default localization, which is what they did in 4.6 before the break.
        /// </summary>
        [Test]
        public void TheRetiredOverloadsSendNoPreferredLocales()
        {
            typeof(AdaptyUI)
                .GetMethod("CreateFlowView", new[] { typeof(AdaptyFlow), typeof(Action<AdaptyUIFlowView, AdaptyError>) })
                .Invoke(null, new object[] { Flow(), (Action<AdaptyUIFlowView, AdaptyError>)((_, __) => { }) });

            Assert.That(Request("adapty_ui_create_flow_view")["preferred_locales"], JsonEqualTo(new JArray()));
        }

        [Test]
        public void TheRetiredOverloadWithParametersKeepsThem()
        {
            var parameters = new AdaptyUICreateFlowViewParameters()
                .SetLocalizationStrategy(AdaptyUILocalizationStrategy.System)
                .SetCustomLayoutId("tablet_wide");

            typeof(AdaptyUI)
                .GetMethod(
                    "CreateFlowView",
                    new[] { typeof(AdaptyFlow), typeof(AdaptyUICreateFlowViewParameters), typeof(Action<AdaptyUIFlowView, AdaptyError>) }
                )
                .Invoke(null, new object[] { Flow(), parameters, (Action<AdaptyUIFlowView, AdaptyError>)((_, __) => { }) });

            var request = Request("adapty_ui_create_flow_view");
            Assert.Multiple(() =>
            {
                Assert.That(request["preferred_locales"], JsonEqualTo(new JArray()));
                Assert.That((string)request["localization_strategy"]["resolver"], Is.EqualTo("system"));
                Assert.That((string)request["custom_layout_id"], Is.EqualTo("tablet_wide"));
            });
        }

        /// <summary>
        /// Code compiled against 4.4 reaches these by reflection only. With the preferred locales an
        /// argument of the call, there is nothing on the parameters for them to set.
        /// </summary>
        [Test]
        public void TheRetiredLocaleMembersChangeNothing()
        {
            var parameters = new AdaptyUICreateFlowViewParameters().SetCustomLayoutId("tablet_wide");
            var before = parameters.ToString();

            var returned = typeof(AdaptyUICreateFlowViewParameters).GetMethod("SetLocale").Invoke(parameters, new object[] { "es" });
            var locale = typeof(AdaptyUICreateFlowViewParameters).GetProperty("Locale");
            locale.SetValue(parameters, "pt");

            Assert.Multiple(() =>
            {
                Assert.That(returned, Is.SameAs(parameters));
                Assert.That(locale.GetValue(parameters), Is.Null);
                Assert.That(parameters.ToString(), Is.EqualTo(before));
            });
        }

        [Test]
        public void ACustomStrategyNeedsAResolver() =>
            Assert.Throws<ArgumentNullException>(() => AdaptyUILocalizationStrategy.Custom(null));

        // --- the ask ---

        /// <summary>
        /// The native side asks while it is building the view, so the ask arrives before the
        /// create request completes - here, from inside the bridge call itself.
        /// </summary>
        [Test]
        public void AnAskDuringCreationIsAnsweredWithTheResolversChoice()
        {
            IReadOnlyList<string> seenPreferred = null;
            AdaptyUILocalizationSource seenSource = null;
            AdaptyUIFlowView view = null;

            _reply = (method, request) =>
            {
                if (method != "adapty_ui_create_flow_view")
                {
                    return null;
                }

                var resolverId = (string)request["localization_strategy"]["custom_id"];
                Adapty.OnMessage(Ask, AskJson("evt-1", resolverId));
                return ViewReply;
            };

            AdaptyUI.CreateFlowView(
                Flow(),
                new[] { "pt-BR", "en" },
                new AdaptyUICreateFlowViewParameters()
                    .SetLocalizationStrategy(
                        AdaptyUILocalizationStrategy.Custom(
                            (preferred, source) =>
                            {
                                seenPreferred = preferred;
                                seenSource = source;
                                return "pt";
                            }
                        )
                    ),
                (created, _) => view = created
            );

            Assert.Multiple(() =>
            {
                Assert.That(seenPreferred, Is.EqualTo(new[] { "pt-BR", "en" }));
                Assert.That(seenSource.Locales, Is.EqualTo(new[] { "en", "pt" }));
                Assert.That(seenSource.DefaultLocale, Is.EqualTo("en"));
                Assert.That(
                    Answers(),
                    JsonEqualTo(new[] { new JObject { ["event_id"] = "evt-1", ["result"] = "pt" } })
                );
                Assert.That(view?.Locale, Is.EqualTo("pt"));
                Assert.That(AdaptyUILocalizationResolvers.Count, Is.Zero, "not removed on completion");
                Assert.That(_log.ToString(), Does.Not.Contain("WARN").And.Not.Contain("ERROR"), "a valid answer is not a bug");
                Assert.That(
                    seenPreferred,
                    Is.Not.InstanceOf<List<string>>(),
                    "the resolver must not get the SDK's own list"
                );
            });
        }

        [Test]
        public void AnAskForAnUnknownResolverIsAnsweredWithoutAResult()
        {
            Adapty.OnMessage(Ask, AskJson("evt-1", "nobody"));

            Assert.That(Answers(), JsonEqualTo(new[] { new JObject { ["event_id"] = "evt-1" } }));
            Assert.That(
                _log.ToString(),
                Does.Not.Contain("WARN").And.Not.Contain("ERROR"),
                "an ask after the create completed is normal, not a bug"
            );
        }

        [Test]
        public void AnAskAfterCreationSucceededIsAnsweredWithoutAResult()
        {
            _reply = (method, _) => method == "adapty_ui_create_flow_view" ? ViewReply : null;
            var called = false;
            AdaptyUIFlowView view = null;
            AdaptyUI.CreateFlowView(
                Flow(),
                new string[0],
                new AdaptyUICreateFlowViewParameters().SetLocalizationStrategy(
                    AdaptyUILocalizationStrategy.Custom((_, __) => { called = true; return "pt"; })
                ),
                (created, _) => view = created
            );
            Assert.That(view, Is.Not.Null, "the creation is meant to succeed here");
            var resolverId = (string)Request("adapty_ui_create_flow_view")["localization_strategy"]["custom_id"];

            Adapty.OnMessage(Ask, AskJson("evt-1", resolverId));

            Assert.That(called, Is.False);
            Assert.That(Answers(), JsonEqualTo(new[] { new JObject { ["event_id"] = "evt-1" } }));
        }

        [Test]
        public void TheResolverIsRemovedWhenCreationFails()
        {
            _reply = (method, _) =>
                method == "adapty_ui_create_flow_view"
                    ? "{\"error\":{\"adapty_code\":2002,\"message\":\"no flow\"}}"
                    : null;
            AdaptyError reported = null;

            AdaptyUI.CreateFlowView(
                Flow(),
                new string[0],
                new AdaptyUICreateFlowViewParameters().SetLocalizationStrategy(
                    AdaptyUILocalizationStrategy.Custom((_, __) => "pt")
                ),
                (_, error) => reported = error
            );

            Assert.That(reported, Is.Not.Null);
            Assert.That(AdaptyUILocalizationResolvers.Count, Is.Zero);
        }

        [Test]
        public void AResolverReturningNullIsAnsweredWithoutAResultAndNoWarning()
        {
            var id = AdaptyUILocalizationResolvers.Register((_, __) => null);

            Adapty.OnMessage(Ask, AskJson("evt-1", id));

            Assert.That(Answers(), JsonEqualTo(new[] { new JObject { ["event_id"] = "evt-1" } }));
            Assert.That(_log.ToString(), Does.Not.Contain("WARN"));
        }

        [Test]
        public void AThrowingResolverIsAnsweredWithoutAResultAndTheErrorIsLogged()
        {
            var id = AdaptyUILocalizationResolvers.Register(
                (_, __) => throw new InvalidOperationException("the app's own bug")
            );

            Assert.DoesNotThrow(() => Adapty.OnMessage(Ask, AskJson("evt-1", id)));

            Assert.That(Answers(), JsonEqualTo(new[] { new JObject { ["event_id"] = "evt-1" } }));
            Assert.That(_log.ToString(), Does.Contain("ERROR").And.Contain("the app's own bug"));
        }

        [Test]
        public void AnIdTheFlowDoesNotHaveIsPassedOnWithAWarning()
        {
            var id = AdaptyUILocalizationResolvers.Register((_, __) => "PT");

            Adapty.OnMessage(Ask, AskJson("evt-1", id));

            Assert.That(
                Answers(),
                JsonEqualTo(new[] { new JObject { ["event_id"] = "evt-1", ["result"] = "PT" } })
            );
            Assert.That(_log.ToString(), Does.Contain("WARN").And.Contain("'PT'"));
        }

        [Test]
        public void TheDefaultLocaleIsAValidAnswer()
        {
            var id = AdaptyUILocalizationResolvers.Register((_, source) => source.DefaultLocale);

            // Not among the locales, so only the default-locale rule can accept it.
            Adapty.OnMessage(Ask, AskJson("evt-1", id, locales: "[\"pt\",\"es\"]", defaultLocale: "en"));

            Assert.That((string)Answers().Single()["result"], Is.EqualTo("en"));
            Assert.That(_log.ToString(), Does.Not.Contain("WARN"));
        }

        [Test]
        public void AnAskWithoutADefaultLocaleStillReachesTheResolver()
        {
            AdaptyUILocalizationSource seen = null;
            var id = AdaptyUILocalizationResolvers.Register((_, source) => { seen = source; return "pt"; });

            Adapty.OnMessage(Ask, AskJson("evt-1", id, defaultLocale: null));

            Assert.That(seen, Is.Not.Null, "default_locale is optional in the contract");
            Assert.That(seen.DefaultLocale, Is.Null);
            Assert.That(
                Answers(),
                JsonEqualTo(new[] { new JObject { ["event_id"] = "evt-1", ["result"] = "pt" } })
            );
        }

        [Test]
        public void AnAskWithoutPreferredLocalesIsAnsweredWithoutAResult()
        {
            var called = false;
            var id = AdaptyUILocalizationResolvers.Register((_, __) => { called = true; return "pt"; });

            Adapty.OnMessage(Ask, AskJson("evt-1", id, preferredLocales: null));

            Assert.That(called, Is.False, "preferred_locales is required in the contract");
            Assert.That(Answers(), JsonEqualTo(new[] { new JObject { ["event_id"] = "evt-1" } }));
        }

        [Test]
        public void AnAskWithoutLocalesIsAnsweredWithoutAResult()
        {
            var called = false;
            var id = AdaptyUILocalizationResolvers.Register((_, __) => { called = true; return "pt"; });
            var ask = JObject.Parse(AskJson("evt-1", id));
            ask.Remove("locales");

            Adapty.OnMessage(Ask, ask.ToString());

            Assert.That(called, Is.False, "locales is required in the contract");
            Assert.That(Answers(), JsonEqualTo(new[] { new JObject { ["event_id"] = "evt-1" } }));
        }

        [Test]
        public void TheSourceKeepsItsOwnCopyOfTheLocales()
        {
            var locales = new List<string> { "en", "pt" };
            var source = new AdaptyUILocalizationSource(locales, "en");
            locales.Add("de");

            Assert.That(source.Locales, Is.EqualTo(new[] { "en", "pt" }));
            Assert.That(source.Locales, Is.Not.InstanceOf<List<string>>());
        }

        [Test]
        public void AFailedAnswerIsLogged()
        {
            _reply = (method, _) =>
                method == Answer ? "{\"error\":{\"adapty_code\":3001,\"message\":\"no such event\"}}" : null;
            var id = AdaptyUILocalizationResolvers.Register((_, __) => "pt");

            Adapty.OnMessage(Ask, AskJson("evt-1", id));

            Assert.That(Answers(), Has.Count.EqualTo(1));
            Assert.That(_log.ToString(), Does.Contain("ERROR").And.Contain(Answer));
        }

        [Test]
        public void EmptyPreferredLocalesReachTheResolverEmpty()
        {
            IReadOnlyList<string> seen = null;
            var id = AdaptyUILocalizationResolvers.Register((preferred, __) => { seen = preferred; return null; });

            Adapty.OnMessage(Ask, AskJson("evt-1", id, preferredLocales: "[]"));

            Assert.That(seen, Is.Not.Null.And.Empty);
        }

        /// <summary>
        /// One create completing must remove its own resolver only: here the second create starts
        /// and completes while the first is still in flight, and the first is asked after that.
        /// </summary>
        [Test]
        public void ACompletingCreateLeavesTheOtherCreatesResolver()
        {
            var firstAsked = false;
            var creates = 0;
            _reply = (method, request) =>
            {
                if (method != "adapty_ui_create_flow_view")
                {
                    return null;
                }

                if (++creates == 1)
                {
                    var firstId = (string)request["localization_strategy"]["custom_id"];
                    AdaptyUI.CreateFlowView(
                        Flow(),
                        new string[0],
                        new AdaptyUICreateFlowViewParameters().SetLocalizationStrategy(
                            AdaptyUILocalizationStrategy.Custom((_, __) => "en")
                        ),
                        (_, __) => { }
                    );
                    Adapty.OnMessage(Ask, AskJson("evt-1", firstId));
                }
                return ViewReply;
            };

            AdaptyUI.CreateFlowView(
                Flow(),
                new string[0],
                new AdaptyUICreateFlowViewParameters().SetLocalizationStrategy(
                    AdaptyUILocalizationStrategy.Custom((_, __) => { firstAsked = true; return "pt"; })
                ),
                (_, __) => { }
            );

            Assert.That(creates, Is.EqualTo(2));
            Assert.That(firstAsked, Is.True);
            Assert.That(
                Answers(),
                JsonEqualTo(new[] { new JObject { ["event_id"] = "evt-1", ["result"] = "pt" } })
            );
            Assert.That(AdaptyUILocalizationResolvers.Count, Is.Zero);
        }

        [Test]
        public void ACustomStrategyFallsBackToAutoByDefault()
        {
            var strategy = AdaptyUILocalizationStrategy.Custom((_, __) => null);

            AdaptyUI.CreateFlowView(
                Flow(),
                new string[0],
                new AdaptyUICreateFlowViewParameters().SetLocalizationStrategy(strategy),
                (_, __) => { }
            );

            Assert.That(strategy.Resolver, Is.EqualTo(AdaptyUILocalizationResolver.Auto));
            Assert.That(
                (string)Request("adapty_ui_create_flow_view")["localization_strategy"]["resolver"],
                Is.EqualTo("auto")
            );
        }

        [Test]
        public void AThrowingCompletionHandlerStillRemovesTheResolver()
        {
            _reply = (method, _) => method == "adapty_ui_create_flow_view" ? ViewReply : null;

            try
            {
                AdaptyUI.CreateFlowView(
                    Flow(),
                    new string[0],
                    new AdaptyUICreateFlowViewParameters().SetLocalizationStrategy(
                        AdaptyUILocalizationStrategy.Custom((_, __) => "pt")
                    ),
                    (_, __) => throw new InvalidOperationException("the app's own bug")
                );
            }
            catch (Exception)
            {
                // How the SDK reports the app's exception is not what this test is about.
            }

            Assert.That(AdaptyUILocalizationResolvers.Count, Is.Zero);
        }

        [Test]
        public void ConcurrentAsksAreAnsweredWithTheirOwnEventIds()
        {
            var pt = AdaptyUILocalizationResolvers.Register((_, __) => "pt");
            var en = AdaptyUILocalizationResolvers.Register((_, __) => "en");

            Adapty.OnMessage(Ask, AskJson("evt-1", pt));
            Adapty.OnMessage(Ask, AskJson("evt-2", en));

            Assert.That(
                Answers(),
                JsonEqualTo(
                    new[]
                    {
                        new JObject { ["event_id"] = "evt-1", ["result"] = "pt" },
                        new JObject { ["event_id"] = "evt-2", ["result"] = "en" },
                    }
                )
            );
        }

        [Test]
        public void AnAskWithoutAnEventIdIsNotAnswered()
        {
            var called = false;
            var id = AdaptyUILocalizationResolvers.Register((_, __) => { called = true; return "pt"; });

            Assert.DoesNotThrow(() => Adapty.OnMessage(Ask, AskJson(null, id)));

            Assert.That(Answers(), Is.Empty);
            Assert.That(called, Is.False);
        }

        [Test]
        public void AMalformedAskIsStillAnswered()
        {
            Assert.DoesNotThrow(
                () => Adapty.OnMessage(Ask, "{\"id\":\"" + Ask + "\",\"event_id\":\"evt-1\"}")
            );

            Assert.That(Answers(), JsonEqualTo(new[] { new JObject { ["event_id"] = "evt-1" } }));
        }

        [Test]
        public void AskingNeedsNoListener()
        {
            Adapty.SetEventListener(null);
            Adapty.SetFlowsEventsListener(null);
            Adapty.SetSystemRequestsHandler(null);
            var id = AdaptyUILocalizationResolvers.Register((_, __) => "pt");

            Adapty.OnMessage(Ask, AskJson("evt-1", id));

            Assert.That((string)Answers().Single()["result"], Is.EqualTo("pt"));
        }

        [Test]
        public void TheResolversAreClearedForANewPlayModeRun()
        {
            AdaptyUILocalizationResolvers.Register((_, __) => "pt");

            AdaptyUILocalizationResolvers.ResetLocalizationResolvers();

            Assert.That(AdaptyUILocalizationResolvers.Count, Is.Zero);
        }

        /// <summary>
        /// The flow's localization list rides inside <c>ui_schema</c>, which the SDK hands back to
        /// the create request untouched.
        /// </summary>
        [Test]
        public void TheUiSchemaLocalesReachTheCreateRequestUnchanged()
        {
            var json = JObject.Parse(Snapshots.LoadResponse("flow-full"));
            Assert.That(json["ui_schema"], Is.Not.Null, "the fixture lost its ui_schema");
            json["ui_schema"]["locales"] = new JArray("en", "pt");
            json["ui_schema"]["default_locale"] = "en";

            AdaptyUI.CreateFlowView(
                AdaptyJson.Deserialize<AdaptyFlow>(json.ToString()),
                new string[0],
                (_, __) => { }
            );

            var schema = Request("adapty_ui_create_flow_view")["flow"]["ui_schema"];
            Assert.That(schema["locales"], JsonEqualTo(new JArray("en", "pt")));
            Assert.That((string)schema["default_locale"], Is.EqualTo("en"));
        }
    }
}

#endif
