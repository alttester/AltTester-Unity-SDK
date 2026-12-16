/*
    Copyright(C) 2026 Altom Consulting
*/

using NUnit.Framework;

namespace AltTester.AltTesterSDK.Driver.Tests
{
    public class TestServerVersion
    {
        [TestCase("2.4.1", "2.4.1")]
        [TestCase("2.4.0", "2.4.3")]
        [TestCase("2.4.7", "2.4.0")]
        [TestCase("2.4.1-hotfix.1", "2.4.1")]
        [TestCase("1.3.0", "2.4.1")]
        [TestCase("1.0.0", "2.4.1")]
        public void TestSupportedServerVersions(string serverVersion, string driverVersion)
        {
            Assert.IsTrue(AltDriver.IsServerVersionSupported(serverVersion, driverVersion));
        }

        [TestCase("2.3.2", "2.4.1")]
        [TestCase("2.5.0", "2.4.1")]
        [TestCase("2.2.0", "2.4.1")]
        [TestCase("3.4.1", "2.4.1")]
        [TestCase("", "2.4.1")]
        [TestCase("unknown", "2.4.1")]
        public void TestUnsupportedServerVersions(string serverVersion, string driverVersion)
        {
            Assert.IsTrue(!AltDriver.IsServerVersionSupported(serverVersion, driverVersion));
        }
    }
}
