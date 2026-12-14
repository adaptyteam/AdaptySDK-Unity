using AdaptySDK.TestSupport;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace AdaptySDK.NextTests
{
    /// <summary>
    /// The matcher behind <see cref="BridgeContractTests"/>. A matcher that says yes too easily
    /// turns every contract test into a pass, so its rules are pinned here on their own.
    /// </summary>
    [TestFixture]
    public class BridgeSamplesTests
    {
        [TestCase("5", "5.0")]
        [TestCase("5.0", "5")]
        [TestCase("0.5", "0.5")]
        [TestCase("9007199254740993", "9007199254740993")]
        [TestCase("123456789012345678901234567890", "123456789012345678901234567890")]
        public void NumbersThatAreTheSameValueMatch(string sample, string sent) =>
            Assert.That(Differences($"{{\"n\":{sample}}}", $"{{\"n\":{sent}}}", exact: false), Is.Empty);

        // 2^53 and 2^53 + 1 are one double: compared as doubles they would match.
        [TestCase("9007199254740992", "9007199254740993")]
        [TestCase("123456789012345678901234567890", "123456789012345678901234567891")]
        [TestCase("5", "5.5")]
        [TestCase("5.5", "5")]
        [TestCase("9007199254740993", "9007199254740992.0")]
        public void NumbersThatDifferDoNotMatch(string sample, string sent) =>
            Assert.That(Differences($"{{\"n\":{sample}}}", $"{{\"n\":{sent}}}", exact: false), Has.Count.EqualTo(1));

        [Test]
        public void APartialMatchAllowsKeysTheSampleDoesNotName() =>
            Assert.That(Differences("{\"a\":1}", "{\"a\":1,\"b\":{\"c\":2}}", exact: false), Is.Empty);

        [Test]
        public void AnExactMatchReportsEveryKeyTheSampleDoesNotName()
        {
            var differences = Differences("{\"a\":{\"x\":1}}", "{\"a\":{\"x\":1,\"y\":2},\"b\":3}", exact: true);

            Assert.That(differences, Has.Count.EqualTo(2));
            Assert.That(differences[0], Does.StartWith("$.a.y:"));
            Assert.That(differences[1], Does.StartWith("$.b:"));
        }

        [Test]
        public void AMissingKeyIsReportedEitherWay()
        {
            Assert.That(Differences("{\"a\":1}", "{}", exact: false), Is.EqualTo(new[] { "$.a: missing" }));
            Assert.That(Differences("{\"a\":1}", "{}", exact: true), Is.EqualTo(new[] { "$.a: missing" }));
        }

        [TestCase("{\"n\":\"5\"}", "{\"n\":5}")]
        [TestCase("{\"n\":5}", "{\"n\":\"5\"}")]
        [TestCase("{\"n\":true}", "{\"n\":\"true\"}")]
        [TestCase("{\"n\":{\"a\":1}}", "{\"n\":1}")]
        [TestCase("{\"n\":1}", "{\"n\":{\"a\":1}}")]
        [TestCase("{\"n\":[1]}", "{\"n\":1}")]
        [TestCase("{\"n\":null}", "{\"n\":0}")]
        public void ValuesOfDifferentKindsDoNotMatch(string sample, string sent) =>
            Assert.That(Differences(sample, sent, exact: false), Has.Count.EqualTo(1));

        [Test]
        public void NullIsNotTheSameAsAMissingKey()
        {
            Assert.That(Differences("{\"a\":null}", "{}", exact: false), Is.EqualTo(new[] { "$.a: missing" }));
            Assert.That(Differences("{}", "{\"a\":null}", exact: true), Has.Count.EqualTo(1));
            Assert.That(Differences("{\"a\":null}", "{\"a\":null}", exact: true), Is.Empty);
        }

        [Test]
        public void ArraysMustHaveTheSameLength() =>
            Assert.That(Differences("{\"a\":[1,2]}", "{\"a\":[1,2,3]}", exact: false), Has.Count.EqualTo(1));

        private static System.Collections.Generic.List<string> Differences(string sample, string sent, bool exact) =>
            BridgeSamples.Differences(JToken.Parse(sample), sent, exact);
    }
}
