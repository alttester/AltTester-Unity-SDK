/*
    Copyright(C) 2026 Altom Consulting
*/

using System;
using AltTester.AltTesterSDK.Driver.Proxy;
using NUnit.Framework;

namespace AltTester.AltTesterSDK.Driver.Tests
{
    [NonParallelizable]
    public class TestProxyFinder
    {
        private const string Target = "http://127.0.0.1:13000";
        private const string OldProxy = "http://127.0.0.1:8888";
        private const string NewProxy = "http://127.0.0.1:9999";

        private string savedProxy;

        [SetUp]
        public void SetUp()
        {
            savedProxy = Environment.GetEnvironmentVariable("HTTP_PROXY");
            ProxyFinder.ClearCache();
            setProxy(OldProxy);
            Assert.AreEqual(OldProxy, getProxy());
            setProxy(NewProxy);
        }

        [TearDown]
        public void TearDown()
        {
            setProxy(savedProxy);
            ProxyFinder.ClearCache();
        }

        private static void setProxy(string proxy) => Environment.SetEnvironmentVariable("HTTP_PROXY", proxy);

        private static string getProxy() => new ProxyFinder().GetProxy(Target, "127.0.0.1");

        [Test]
        public void TestFoundProxyIsReused()
        {
            Assert.AreEqual(OldProxy, getProxy());
        }

        [Test]
        public void TestForgottenProxyIsLookedUpAgain()
        {
            ProxyFinder.ForgetProxy(Target, OldProxy);

            Assert.AreEqual(NewProxy, getProxy());
        }

        [Test]
        public void TestForgettingAnotherProxyKeepsTheFoundOne()
        {
            ProxyFinder.ForgetProxy(Target, "http://127.0.0.1:7777");
            ProxyFinder.ForgetProxy(Target, null);

            Assert.AreEqual(OldProxy, getProxy());
        }
    }
}
