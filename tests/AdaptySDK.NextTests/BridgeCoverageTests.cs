using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using AdaptySDK.TestSupport;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace AdaptySDK.NextTests
{
    /// <summary>
    /// The coverage gate for the bridge contract tests, after the RN SDK's
    /// <c>scripts/check-bridge-api-test-coverage.js</c>: every request method in
    /// <c>cross_platform.yaml</c> is either played by a contract test or listed below as a known
    /// gap. A method the contract adds fails here until it is played or listed, and a listed
    /// method that gets played, or gets a sample, fails until the list is updated, so the lists
    /// only shrink.
    /// </summary>
    /// <remarks>
    /// Stricter than RN's script, which counts a method once a sample of it exists: here a method
    /// counts once a contract test sends it and matches the request sample, found by
    /// <c>AssertSent</c>/<c>AssertSentExactly</c> in the <c>*BridgeContractTests.cs</c> sources.
    /// Those tests compile in the Editor configuration only, but their sources are read on every
    /// leg, so the gate runs everywhere. A method missing here may still be pinned byte for byte by
    /// <see cref="TransportTests"/>; this gate is about agreeing with what RN sends.
    /// </remarks>
    [TestFixture]
    public class BridgeCoverageTests
    {
        /// <summary>
        /// Methods with an RN sample that no contract test plays yet.
        /// </summary>
        private static readonly ISet<string> NotYetPlayed = new HashSet<string>
        {
            "activate",
            "adapty_ui_create_flow_view",
            "adapty_ui_destroy_flow_view",
            "adapty_ui_dismiss_flow_view",
            "adapty_ui_present_flow_view",
            "adapty_ui_send_app_message",
            "adapty_ui_show_dialog",
            "create_web_paywall_url",
            "get_paywall_products",
            "get_pending_store_message_types",
            "get_profile",
            "identify",
            "log_show_flow",
            "logout",
            "make_promoted_purchase",
            "make_purchase",
            "open_web_paywall",
            "preload_flows",
            "preload_flows_for_default_audience",
            "present_code_redemption_sheet",
            "report_transaction",
            "restore_purchases",
            "set_fallback",
            "set_integration_identifiers",
            "set_log_level",
            "show_store_messages",
            "update_collecting_refund_data_consent",
            "update_external_attribution_data",
            "update_profile",
            "update_refund_preference",
        };

        /// <summary>
        /// Methods RN has no request sample for, so there is nothing to play. RN's own gate lists
        /// the same debt (its <c>KNOWN_UNCOVERED</c> and <c>INTERNAL_METHODS</c>).
        /// </summary>
        private static readonly ISet<string> NoRnSample = new HashSet<string>
        {
            "adapty_ui_open_url",
            "adapty_ui_request_app_review",
            "flow_view_did_answer_permission",
            "get_log_level",
            "get_sdk_version",
            "observer_purchase_did_finish",
            "observer_purchase_did_start",
            "observer_restore_did_finish",
            "observer_restore_did_start",
        };

        private static readonly Regex Played = new Regex(
            @"AssertSent(?:Exactly)?\(\s*""([a-z_]+)""",
            RegexOptions.Compiled
        );

        [Test]
        public void EveryContractMethodIsPlayedOrAKnownGap()
        {
            var played = PlayedMethods();
            var unaccounted = BridgeSchemaTests.Contract.RequestMethods()
                .Where(m => !played.Contains(m) && !NotYetPlayed.Contains(m) && !NoRnSample.Contains(m))
                .ToList();

            Assert.That(
                unaccounted,
                Is.Empty,
                "cross_platform.yaml has methods no bridge contract test plays: add a test, "
                    + "or list them in NotYetPlayed (RN has a sample) or NoRnSample (it has none)"
            );
        }

        [Test]
        public void TheKnownGapsOnlyShrink()
        {
            var methods = new HashSet<string>(BridgeSchemaTests.Contract.RequestMethods());
            var played = PlayedMethods();
            var sampled = SampledMethods();

            Assert.Multiple(() =>
            {
                Assert.That(NotYetPlayed.Concat(NoRnSample).Where(m => !methods.Contains(m)), Is.Empty, "no longer in cross_platform.yaml: remove");
                Assert.That(NotYetPlayed.Concat(NoRnSample).Where(played.Contains), Is.Empty, "played now: remove from the gap lists");
                Assert.That(NotYetPlayed.Where(m => !sampled.Contains(m)), Is.Empty, "no RN sample: move to NoRnSample");
                Assert.That(NoRnSample.Where(sampled.Contains), Is.Empty, "RN has a sample now: move to NotYetPlayed");
            });
        }

        [Test]
        public void EveryPlayedMethodIsInTheContract()
        {
            var methods = new HashSet<string>(BridgeSchemaTests.Contract.RequestMethods());
            Assert.That(PlayedMethods().Where(m => !methods.Contains(m)), Is.Empty);
        }

        private static ISet<string> PlayedMethods() =>
            new HashSet<string>(
                Directory.EnumerateFiles(TestsDirectory(), "*BridgeContractTests.cs")
                    .SelectMany(file => Played.Matches(File.ReadAllText(file)).Select(m => m.Groups[1].Value))
            );

        private static ISet<string> SampledMethods() =>
            new HashSet<string>(
                BridgeSamples.ModuleNames()
                    .SelectMany(BridgeSamples.All)
                    .Select(s => s.Value as JObject)
                    .Where(o => o?["method"]?.Type == JTokenType.String)
                    .Select(o => (string)o["method"])
            );

        private static string TestsDirectory([CallerFilePath] string callerPath = null) =>
            Path.GetDirectoryName(callerPath);
    }
}
