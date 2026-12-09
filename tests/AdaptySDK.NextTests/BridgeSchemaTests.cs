using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Nodes;
using AdaptySDK.TestSupport;
using Json.Schema;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Yaml2JsonNode;

namespace AdaptySDK.NextTests
{
    /// <summary>
    /// Every imported RN bridge sample against <c>cross_platform.yaml</c>, as JSON Schema 2020-12:
    /// a request by its <c>method</c>, an event by its <c>id</c>, a reply by the request sample it
    /// answers. A contract change that leaves a sample behind fails here, before a contract test
    /// plays a sample the native side would no longer send.
    /// </summary>
    /// <remarks>
    /// Seven RN samples do not conform today. They are listed in <see cref="KnownNonConforming"/>
    /// with the reason, so a new mismatch fails while those stay visible; an entry that starts to
    /// conform fails too, so the list only shrinks. The fix for six of them belongs in the RN
    /// repository, after which a refresh of the fixtures removes them here; the promoted-purchase
    /// event is a contract defect instead (see its entry). Unity's decoder is more lenient than
    /// the schema on dates (it accepts a time without fractional seconds) and on a subscription's
    /// billing_plan_id (it may be absent), which is why <see cref="BridgeContractTests"/> and
    /// <see cref="EventBridgeContractTests"/> can play some of these samples as successes.
    /// </remarks>
    [TestFixture]
    public class BridgeSchemaTests
    {
        private static readonly IReadOnlyDictionary<string, string> KnownNonConforming =
            new Dictionary<string, string>
            {
                ["installation/GET_CURRENT_INSTALLATION_STATUS_RESPONSE_DETERMINED"] =
                    "install_time has no fractional seconds",
                ["purchase/RESTORE_PURCHASES_RESPONSE_WITH_PREMIUM"] = "activated_at has no fractional seconds",
                ["events/EVENT_DID_LOAD_LATEST_PROFILE"] = "activated_at has no fractional seconds",
                ["bridge-samples-event-adapty-handler/PROFILE_DID_LOAD_LATEST_EMPTY"] =
                    "is_test_user and timestamp missing, customer_user_id null",
                ["bridge-samples-event-adapty-handler/PROFILE_DID_LOAD_LATEST_WITH_PREMIUM"] =
                    "billing_plan_id missing",
                ["events/EVENT_DID_RECEIVE_PROMOTED_PURCHASE"] =
                    "a contract defect, not RN's: the event is iOS-only, yet AdaptyProduct.Subscription "
                    + "requires the Android-only renewal_type and base_plan_id beside the iOS-only keys, "
                    + "so no real payload can conform; the fix belongs in cross_platform.yaml (AdaptySDK-iOS)",
                ["user-management/IDENTIFY_REQUEST_WITH_APP_ACCOUNT_TOKEN"] = "app_account_token is not a UUID",
            };

        /// <summary>
        /// Replies with no request sample to pair with: the method they answer, named here.
        /// </summary>
        private static readonly IReadOnlyDictionary<string, string> ReplyMethods = new Dictionary<string, string>
        {
            ["ADAPTY_UI_OPEN_URL_RESPONSE_SUCCESS"] = "adapty_ui_open_url",
            ["ADAPTY_UI_REQUEST_APP_REVIEW_RESPONSE_SUCCESS"] = "adapty_ui_request_app_review",
        };

        public static IEnumerable<TestCaseData> Samples() =>
            BridgeSamples.ModuleNames()
                .SelectMany(module => BridgeSamples.All(module).Select(sample => (module, sample.Key)))
                .Select(s => new TestCaseData(s.module, s.Key).SetName($"{s.module}/{s.Key}"));

        [TestCaseSource(nameof(Samples))]
        public void SampleConformsToTheContract(string module, string name)
        {
            var key = module + "/" + name;
            var definition = DefinitionFor(module, name);
            var errors = Contract.Errors(definition, BridgeSamples.Get(module, name));

            if (KnownNonConforming.TryGetValue(key, out var reason))
            {
                Assert.That(
                    errors,
                    Is.Not.Empty,
                    $"{key} conforms to {definition} now; remove it from KnownNonConforming ({reason})"
                );
                return;
            }

            Assert.That(
                errors,
                Is.Empty,
                $"{key} does not conform to {definition}:\n  " + string.Join("\n  ", errors)
            );
        }

        [Test]
        public void EveryKnownNonConformingSampleExists()
        {
            var all = new HashSet<string>(
                BridgeSamples.ModuleNames()
                    .SelectMany(module => BridgeSamples.All(module).Select(s => module + "/" + s.Key))
            );

            Assert.That(KnownNonConforming.Keys.Where(k => !all.Contains(k)), Is.Empty);
        }

        /// <summary>
        /// The schema definition a sample is an instance of, or a failure naming why there is none.
        /// </summary>
        private static string DefinitionFor(string module, string name)
        {
            var sample = BridgeSamples.Get(module, name);

            if (sample is JObject request && request["method"]?.Type == JTokenType.String)
            {
                return Contract.Request((string)request["method"]);
            }

            if (sample is JObject @event && @event["id"]?.Type == JTokenType.String
                && Contract.Event((string)@event["id"]) is string eventDefinition)
            {
                return eventDefinition;
            }

            var cut = name.IndexOf("_RESPONSE", StringComparison.Ordinal);
            Assert.That(cut, Is.GreaterThan(0), $"{module}/{name} is no request, event or reply: map it here");

            if (!ReplyMethods.TryGetValue(name, out var method))
            {
                var prefix = name.Substring(0, cut) + "_REQUEST";
                var methods = BridgeSamples.All(module)
                    .Where(s => s.Key.StartsWith(prefix, StringComparison.Ordinal) && s.Value is JObject)
                    .Select(s => (string)s.Value["method"])
                    .Distinct()
                    .ToList();
                Assert.That(
                    methods,
                    Has.Count.EqualTo(1),
                    $"{module}/{name}: no single {prefix}* sample to pair with; name its method in ReplyMethods"
                );
                method = methods[0];
            }

            return Contract.Response(method);
        }

        /// <summary>
        /// <c>cross_platform.yaml</c>, built once per definition. The file keeps requests, replies,
        /// events and assets in sections of its own (<c>$requests</c>, <c>$events</c>,
        /// <c>$assets</c>) beside <c>$defs</c>; those are not JSON Schema keywords, so they are
        /// folded into <c>$defs</c> here, where every <c>$ref</c> can reach them. Names do not
        /// collide across the sections, which <see cref="Load"/> checks.
        /// </summary>
        internal static class Contract
        {
            private static readonly Lazy<JsonObject> Document = new Lazy<JsonObject>(Load);
            private static readonly Dictionary<string, JsonSchema> Built = new Dictionary<string, JsonSchema>();

            public static string Request(string method) =>
                Find("Request", method, "method")
                ?? throw new AssertionException($"cross_platform.yaml has no request for method '{method}'");

            public static string Response(string method) =>
                Request(method).Replace(".Request", ".Response");

            public static string Event(string id) => Find(null, id, "id");

            /// <summary>
            /// The <c>method</c> of every request in the <c>$requests</c> section.
            /// </summary>
            public static IReadOnlyList<string> RequestMethods() =>
                Document.Value["$defs"].AsObject()
                    .Where(d => d.Key.EndsWith(".Request", StringComparison.Ordinal))
                    .Select(d => (string)d.Value?["properties"]?["method"]?["const"])
                    .Where(m => m != null)
                    .OrderBy(m => m, StringComparer.Ordinal)
                    .ToList();

            public static List<string> Errors(string definition, JToken sample)
            {
                if (!Built.TryGetValue(definition, out var schema))
                {
                    var root = new JsonObject
                    {
                        ["$schema"] = "https://json-schema.org/draft/2020-12/schema",
                        ["$defs"] = Document.Value["$defs"].DeepClone(),
                        ["$ref"] = "#/$defs/" + definition,
                    };
                    schema = JsonSchema.Build(
                        JsonDocument.Parse(root.ToJsonString()).RootElement,
                        new BuildOptions { SchemaRegistry = new SchemaRegistry() }
                    );
                    Built[definition] = schema;
                }

                var results = schema.Evaluate(
                    JsonDocument.Parse(sample.ToString(Newtonsoft.Json.Formatting.None)).RootElement,
                    new EvaluationOptions { OutputFormat = OutputFormat.List }
                );
                if (results.IsValid)
                {
                    return new List<string>();
                }

                var errors = (results.Details ?? new List<EvaluationResults>())
                    .Where(d => d.Errors != null)
                    .SelectMany(d => d.Errors.Select(e => $"{d.InstanceLocation}: {e.Value}"))
                    .Distinct()
                    .ToList();

                // An invalid result always names its errors in practice; never let one that does
                // not pass as conforming.
                return errors.Count > 0 ? errors : new List<string> { "invalid, with no error reported" };
            }

            private static string Find(string suffix, string value, string key) =>
                Document.Value["$defs"].AsObject()
                    .Where(d => suffix == null || d.Key.EndsWith("." + suffix, StringComparison.Ordinal))
                    .Where(d => (string)d.Value?["properties"]?[key]?["const"] == value)
                    .Select(d => d.Key)
                    .SingleOrDefault();

            private static JsonObject Load()
            {
                var yaml = YamlSerializer.Parse(File.ReadAllText(ContractPath()));
                var document = yaml.ToJsonNode().Single().AsObject();
                var defs = document["$defs"].AsObject();

                foreach (var section in new[] { "$requests", "$events", "$assets" })
                {
                    foreach (var entry in document[section].AsObject().ToList())
                    {
                        Assert.That(defs.ContainsKey(entry.Key), Is.False, $"{section}/{entry.Key} is also in $defs");
                        defs[entry.Key] = entry.Value.DeepClone();
                    }
                }

                // The assets section is folded in too, so its references move with it.
                var text = document.ToJsonString().Replace("#/$assets/", "#/$defs/");
                var folded = JsonNode.Parse(text).AsObject();
                return folded;
            }

            private static string ContractPath([CallerFilePath] string callerPath = null) =>
                Path.Combine(Path.GetDirectoryName(callerPath), "..", "..", "cross_platform.yaml");
        }
    }
}
