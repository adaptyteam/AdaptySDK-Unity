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

namespace AdaptySDK.NextTests
{
    /// <summary>
    /// Flow localization (contract 4.5): the create request always carries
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

        private static string AskJson(string eventId, string resolverId, string extra = null) =>
            "{\"id\":\"" + Ask + "\""
            + (eventId is null ? "" : ",\"event_id\":\"" + eventId + "\"")
            + ",\"resolver_id\":\"" + resolverId + "\""
            + ",\"preferred_locales\":[\"pt-BR\",\"en\"]"
            + ",\"locales\":[\"en\",\"pt\"],\"default_locale\":\"en\""
            + (extra ?? "")
            + "}";

        // --- the create request ---

        [Test]
        public void ACallWithoutParametersSendsTheLocalizationDefaults()
        {
            AdaptyUI.CreateFlowView(Flow(), (_, __) => { });

            var request = Request("adapty_ui_create_flow_view");
            Assert.Multiple(() =>
            {
                Assert.That(request["preferred_locales"], Is.EqualTo(new JArray()));
                Assert.That(
                    request["localization_strategy"],
                    Is.EqualTo(new JObject { ["resolver"] = "auto" })
                );
                Assert.That(request.ContainsKey("locale"), Is.False);
            });
        }

        [Test]
        public void EmptyParametersSendTheSameDefaults()
        {
            AdaptyUI.CreateFlowView(Flow(), new AdaptyUICreateFlowViewParameters(), (_, __) => { });

            var request = Request("adapty_ui_create_flow_view");
            Assert.That(request["preferred_locales"], Is.EqualTo(new JArray()));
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
                new AdaptyUICreateFlowViewParameters()
                    .SetPreferredLocales("pt-BR", "en")
                    .SetLocalizationStrategy(strategy),
                (_, __) => { }
            );

            var request = Request("adapty_ui_create_flow_view");
            Assert.Multiple(() =>
            {
                Assert.That(request["preferred_locales"], Is.EqualTo(new JArray("pt-BR", "en")));
                Assert.That(
                    request["localization_strategy"],
                    Is.EqualTo(new JObject { ["resolver"] = resolver })
                );
            });
        }

        [Test]
        public void ACustomStrategySendsItsFallbackAndAFreshCustomId()
        {
            var parameters = new AdaptyUICreateFlowViewParameters().SetLocalizationStrategy(
                AdaptyUILocalizationStrategy.Custom((_, __) => null, AdaptyUILocalizationResolver.Legacy)
            );

            AdaptyUI.CreateFlowView(Flow(), parameters, (_, __) => { });
            AdaptyUI.CreateFlowView(Flow(), parameters, (_, __) => { });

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

        [Test]
        public void ANullStrategyMeansAuto()
        {
            var parameters = new AdaptyUICreateFlowViewParameters()
                .SetLocalizationStrategy(AdaptyUILocalizationStrategy.System)
                .SetLocalizationStrategy(null);

            Assert.That(parameters.LocalizationStrategy, Is.SameAs(AdaptyUILocalizationStrategy.Auto));
        }

        [Test]
        public void PreferredLocalesAreCopied()
        {
            var mine = new List<string> { "de" };
            var parameters = new AdaptyUICreateFlowViewParameters().SetPreferredLocales(mine);
            mine.Add("fr");

            Assert.That(parameters.PreferredLocales, Is.EqualTo(new[] { "de" }));
            Assert.That(
                parameters.PreferredLocales,
                Is.Not.InstanceOf<List<string>>(),
                "the view must not hand out the storage"
            );
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("  ")]
        public void ABlankPreferredLocaleIsRejected(string locale)
        {
            var parameters = new AdaptyUICreateFlowViewParameters();

            Assert.Throws<ArgumentException>(() => parameters.SetPreferredLocales("en", locale));
        }

        [Test]
        public void NullPreferredLocalesMeanNone()
        {
            var parameters = new AdaptyUICreateFlowViewParameters()
                .SetPreferredLocales("en")
                .SetPreferredLocales((IEnumerable<string>)null);

            Assert.That(parameters.PreferredLocales, Is.Empty);
        }

        [Test]
        public void ACustomStrategyNeedsAResolver() =>
            Assert.Throws<ArgumentNullException>(() => AdaptyUILocalizationStrategy.Custom(null));

        /// <summary>
        /// The old setter is an error to call, like the native SDKs' old locale API, but still maps
        /// as they do, so code compiled against it before keeps its meaning.
        /// </summary>
        [TestCase("es", new[] { "es" })]
        [TestCase(null, new string[0])]
        [TestCase("", new string[0])]
        public void TheRetiredSetLocaleMapsToOnePreferredLocale(string locale, string[] expected)
        {
            var parameters = new AdaptyUICreateFlowViewParameters().SetPreferredLocales("de", "fr");
            var setLocale = typeof(AdaptyUICreateFlowViewParameters).GetMethod("SetLocale");

            Assert.That(
                setLocale.GetCustomAttribute<ObsoleteAttribute>()?.IsError,
                Is.True,
                "SetLocale is meant to fail the build"
            );

            setLocale.Invoke(parameters, new object[] { locale });

            Assert.That(parameters.PreferredLocales, Is.EqualTo(expected));
        }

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
                new AdaptyUICreateFlowViewParameters()
                    .SetPreferredLocales("pt-BR", "en")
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
                    Is.EqualTo(new[] { new JObject { ["event_id"] = "evt-1", ["result"] = "pt" } })
                );
                Assert.That(view?.Locale, Is.EqualTo("pt"));
                Assert.That(AdaptyUILocalizationResolvers.Count, Is.Zero, "not removed on completion");
            });
        }

        [Test]
        public void AnAskForAnUnknownResolverIsAnsweredWithoutAResult()
        {
            Adapty.OnMessage(Ask, AskJson("evt-1", "nobody"));

            Assert.That(Answers(), Is.EqualTo(new[] { new JObject { ["event_id"] = "evt-1" } }));
        }

        [Test]
        public void AnAskAfterCreationCompletedIsAnsweredWithoutAResult()
        {
            var called = false;
            AdaptyUI.CreateFlowView(
                Flow(),
                new AdaptyUICreateFlowViewParameters().SetLocalizationStrategy(
                    AdaptyUILocalizationStrategy.Custom((_, __) => { called = true; return "pt"; })
                ),
                (_, __) => { }
            );
            var resolverId = (string)Request("adapty_ui_create_flow_view")["localization_strategy"]["custom_id"];

            Adapty.OnMessage(Ask, AskJson("evt-1", resolverId));

            Assert.That(called, Is.False);
            Assert.That(Answers(), Is.EqualTo(new[] { new JObject { ["event_id"] = "evt-1" } }));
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

            Assert.That(Answers(), Is.EqualTo(new[] { new JObject { ["event_id"] = "evt-1" } }));
            Assert.That(_log.ToString(), Does.Not.Contain("WARN"));
        }

        [Test]
        public void AThrowingResolverIsAnsweredWithoutAResultAndTheErrorIsLogged()
        {
            var id = AdaptyUILocalizationResolvers.Register(
                (_, __) => throw new InvalidOperationException("the app's own bug")
            );

            Assert.DoesNotThrow(() => Adapty.OnMessage(Ask, AskJson("evt-1", id)));

            Assert.That(Answers(), Is.EqualTo(new[] { new JObject { ["event_id"] = "evt-1" } }));
            Assert.That(_log.ToString(), Does.Contain("ERROR").And.Contain("the app's own bug"));
        }

        [Test]
        public void AnIdTheFlowDoesNotHaveIsPassedOnWithAWarning()
        {
            var id = AdaptyUILocalizationResolvers.Register((_, __) => "PT");

            Adapty.OnMessage(Ask, AskJson("evt-1", id));

            Assert.That(
                Answers(),
                Is.EqualTo(new[] { new JObject { ["event_id"] = "evt-1", ["result"] = "PT" } })
            );
            Assert.That(_log.ToString(), Does.Contain("WARN").And.Contain("'PT'"));
        }

        [Test]
        public void TheDefaultLocaleIsAValidAnswer()
        {
            var id = AdaptyUILocalizationResolvers.Register((_, source) => source.DefaultLocale);

            Adapty.OnMessage(Ask, AskJson("evt-1", id));

            Assert.That((string)Answers().Single()["result"], Is.EqualTo("en"));
            Assert.That(_log.ToString(), Does.Not.Contain("WARN"));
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
                Is.EqualTo(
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

            Assert.That(Answers(), Is.EqualTo(new[] { new JObject { ["event_id"] = "evt-1" } }));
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
                (_, __) => { }
            );

            var schema = Request("adapty_ui_create_flow_view")["flow"]["ui_schema"];
            Assert.That(schema["locales"], Is.EqualTo(new JArray("en", "pt")));
            Assert.That((string)schema["default_locale"], Is.EqualTo("en"));
        }
    }
}

#endif
