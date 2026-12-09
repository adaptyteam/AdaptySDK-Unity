using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Runtime.CompilerServices;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace AdaptySDK.TestSupport
{
    /// <summary>
    /// The React Native SDK's bridge samples, imported as JSON: the requests and replies its
    /// contract tests exchange with a mocked native module. The contract is shared by every
    /// cross-platform SDK, so the same bytes are what the Unity bridge sends and receives.
    /// </summary>
    /// <remarks>
    /// One file per RN module under <c>Fixtures/bridge/</c>, keyed by the RN constant name, so a
    /// sample is found here by the name its RN test uses. Where they come from and how to refresh
    /// them is in that folder's README.
    /// </remarks>
    public static class BridgeSamples
    {
        private static readonly string BridgeDirectory = Path.Combine(
            ResolveSharedDirectory(),
            "Fixtures",
            "bridge"
        );

        private static readonly Dictionary<string, JObject> Modules = new Dictionary<string, JObject>();

        /// <summary>
        /// A sample as a token, read without date parsing so strings stay as they were written.
        /// </summary>
        public static JToken Get(string module, string name)
        {
            if (!Modules.TryGetValue(module, out var samples))
            {
                samples = (JObject)Parse(File.ReadAllText(Path.Combine(BridgeDirectory, module + ".json")));
                Modules[module] = samples;
            }

            var sample = samples[name];
            Assert.That(sample, Is.Not.Null, $"no sample '{name}' in Fixtures/bridge/{module}.json");
            return sample.DeepClone();
        }

        /// <summary>
        /// The imported modules, by file name without <c>.json</c>, in a stable order.
        /// </summary>
        public static IReadOnlyList<string> ModuleNames() =>
            Directory.EnumerateFiles(BridgeDirectory, "*.json")
                .Select(Path.GetFileNameWithoutExtension)
                .OrderBy(name => name, System.StringComparer.Ordinal)
                .ToList();

        /// <summary>
        /// Every sample of a module, by its RN constant name, in file order.
        /// </summary>
        public static IReadOnlyList<KeyValuePair<string, JToken>> All(string module) =>
            ((JObject)Parse(File.ReadAllText(Path.Combine(BridgeDirectory, module + ".json"))))
                .Properties()
                .Select(p => new KeyValuePair<string, JToken>(p.Name, p.Value))
                .ToList();

        /// <summary>
        /// A sample as the JSON text the native side would hand back.
        /// </summary>
        public static string Json(string module, string name) =>
            Get(module, name).ToString(Formatting.None);

        /// <summary>
        /// The sample's <c>success</c> member as text: what a reply decodes into a model from.
        /// </summary>
        public static string Success(string module, string name) =>
            Get(module, name)["success"].ToString(Formatting.None);

        /// <summary>
        /// Every key the sample names is in the request with the same value; the request may carry
        /// more. The same partial match RN's <c>expectNativeCall</c> makes with
        /// <c>toMatchObject</c>: a wrapper adds keys of its own, and the approved transport
        /// snapshots, not these samples, are what pin the request byte for byte.
        /// </summary>
        public static void AssertRequestContains(JToken sample, string actualJson) =>
            AssertNoDifferences(Differences(sample, actualJson, exact: false), "differs from", actualJson);

        /// <summary>
        /// The request is the sample and nothing else: for a method whose whole request is the
        /// sample, where an extra key would be a contract change rather than a wrapper's own.
        /// </summary>
        public static void AssertRequestEquals(JToken sample, string actualJson) =>
            AssertNoDifferences(Differences(sample, actualJson, exact: true), "is not exactly", actualJson);

        /// <summary>
        /// What the two assertions above report, one line per difference: what the sample names
        /// and the request does not carry, and with <paramref name="exact"/> also what the request
        /// carries and the sample does not name.
        /// </summary>
        public static List<string> Differences(JToken sample, string actualJson, bool exact)
        {
            var actual = Parse(actualJson);
            var differences = new List<string>();
            Contains(sample, actual, "$", differences);
            if (exact)
            {
                Extras(actual, sample, "$", differences);
            }

            return differences;
        }

        private static void AssertNoDifferences(List<string> differences, string verb, string actualJson) =>
            Assert.That(
                differences,
                Is.Empty,
                $"the request {verb} the RN sample:\n  "
                    + string.Join("\n  ", differences)
                    + "\nrequest:\n"
                    + actualJson
            );

        /// <summary>
        /// The reverse walk of <see cref="AssertRequestEquals"/>: records only what the request
        /// has and the sample lacks. Value mismatches were already found going the other way.
        /// </summary>
        private static void Extras(JToken request, JToken sample, string path, List<string> extras)
        {
            if (request is JObject map && sample is JObject sampleMap)
            {
                foreach (var property in map.Properties())
                {
                    var key = path + "." + property.Name;
                    if (sampleMap.TryGetValue(property.Name, out var value))
                    {
                        Extras(property.Value, value, key, extras);
                    }
                    else
                    {
                        extras.Add($"{key}: not in the sample, got {Describe(property.Value)}");
                    }
                }
            }
            else if (request is JArray list && sample is JArray sampleList && list.Count == sampleList.Count)
            {
                for (var i = 0; i < list.Count; i++)
                {
                    Extras(list[i], sampleList[i], $"{path}[{i}]", extras);
                }
            }
        }

        private static void Contains(JToken expected, JToken actual, string path, List<string> mismatches)
        {
            switch (expected)
            {
                case JObject map:
                    if (!(actual is JObject actualMap))
                    {
                        mismatches.Add($"{path}: expected an object, got {Describe(actual)}");
                        return;
                    }

                    foreach (var property in map.Properties())
                    {
                        var key = path + "." + property.Name;
                        if (!actualMap.TryGetValue(property.Name, out var value))
                        {
                            mismatches.Add($"{key}: missing");
                            continue;
                        }

                        Contains(property.Value, value, key, mismatches);
                    }

                    return;

                case JArray list:
                    if (!(actual is JArray actualList) || actualList.Count != list.Count)
                    {
                        mismatches.Add($"{path}: expected {list.Count} items, got {Describe(actual)}");
                        return;
                    }

                    for (var i = 0; i < list.Count; i++)
                    {
                        Contains(list[i], actualList[i], $"{path}[{i}]", mismatches);
                    }

                    return;

                default:
                    if (!SameValue((JValue)expected, actual as JValue))
                    {
                        mismatches.Add($"{path}: expected {Describe(expected)}, got {Describe(actual)}");
                    }

                    return;
            }
        }

        /// <summary>
        /// Numbers compare by value: the SDK writes a timeout of 5 seconds as <c>5.0</c>, which is
        /// the same JSON number as RN's <c>5</c>. Two integers compare exactly, as big integers,
        /// so ids past 2^53 that a double would round together still differ; an integer equals a
        /// float only when the float is that whole number.
        /// </summary>
        private static bool SameValue(JValue expected, JValue actual)
        {
            if (actual == null)
            {
                return false;
            }

            var expectedInteger = AsInteger(expected);
            var actualInteger = AsInteger(actual);
            if (expectedInteger.HasValue && actualInteger.HasValue)
            {
                return expectedInteger.Value == actualInteger.Value;
            }

            if (expected.Type == JTokenType.Float && actual.Type == JTokenType.Float)
            {
                return System.Convert.ToDouble(expected.Value) == System.Convert.ToDouble(actual.Value);
            }

            if (expectedInteger.HasValue && actual.Type == JTokenType.Float)
            {
                return WholeNumber(actual) == expectedInteger;
            }

            if (actualInteger.HasValue && expected.Type == JTokenType.Float)
            {
                return WholeNumber(expected) == actualInteger;
            }

            return JToken.DeepEquals(expected, actual);
        }

        private static BigInteger? AsInteger(JValue value)
        {
            if (value.Type != JTokenType.Integer)
            {
                return null;
            }

            return value.Value is BigInteger big ? big : new BigInteger(System.Convert.ToInt64(value.Value));
        }

        private static BigInteger? WholeNumber(JValue value)
        {
            var number = System.Convert.ToDouble(value.Value);
            return double.IsFinite(number) && Math.Floor(number) == number ? new BigInteger(number) : (BigInteger?)null;
        }

        private static string Describe(JToken token) =>
            token == null ? "nothing" : token.ToString(Formatting.None);

        private static JToken Parse(string json)
        {
            using (var reader = new JsonTextReader(new StringReader(json))
            {
                DateParseHandling = DateParseHandling.None,
                FloatParseHandling = FloatParseHandling.Double,
            })
            {
                return JToken.Load(reader);
            }
        }

        private static string ResolveSharedDirectory([CallerFilePath] string callerPath = null) =>
            Path.GetDirectoryName(callerPath);
    }
}
