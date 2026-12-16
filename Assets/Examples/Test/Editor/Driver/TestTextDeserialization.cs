using System.Collections.Generic;
using System.Globalization;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using NUnit.Framework;

namespace AltTester.AltTesterSDK.Driver.Tests
{
    /// <summary>
    /// Needs no app: checks that a driver can tell "the object has no text" (text key with null) from
    /// "the SDK ignored withText" (no text key), and that sending an object back never adds the text.
    /// </summary>
    [TestFixture]
    public class TestTextDeserialization
    {
        // The settings DriverCommunicationHandler deserializes replies with.
        private static readonly JsonSerializerSettings settings = new JsonSerializerSettings
        {
            ContractResolver = new DefaultContractResolver(),
            ReferenceLoopHandling = ReferenceLoopHandling.Ignore,
            Culture = CultureInfo.InvariantCulture,
            Formatting = Formatting.None
        };

        private const string row = "{\"name\":\"Title\",\"id\":21734,\"transformId\":21736,\"transformParentId\":21720,\"type\":\"GameObject\",\"enabled\":true,\"idCamera\":0";

        [TestCase(row + ",\"text\":\"Settings\"}", true, "Settings")]
        [TestCase(row + ",\"text\":\"\"}", true, "")]
        [TestCase(row + ",\"text\":null}", true, null)]
        [TestCase(row + "}", false, null)]
        public void TestAltObjectLightTextKey(string json, bool textSent, string text)
        {
            var light = JsonConvert.DeserializeObject<AltObjectLight>(json, settings);
            Assert.AreEqual(textSent, light.textSent);
            Assert.AreEqual(text, light.text);
            Assert.AreEqual(textSent, AltDriver.RowsCarryText(new List<AltObjectLight> { light }));
        }

        [TestCase(row + ",\"x\":10,\"y\":20,\"text\":\"Settings\"}", true, "Settings")]
        [TestCase(row + ",\"x\":10,\"y\":20,\"text\":null}", true, null)]
        [TestCase(row + ",\"x\":10,\"y\":20}", false, null)]
        public void TestAltObjectTextKey(string json, bool textSent, string text)
        {
            var altObject = JsonConvert.DeserializeObject<AltObject>(json, settings);
            Assert.AreEqual(textSent, altObject.textSent);
            Assert.AreEqual(text, altObject.text);
            Assert.AreEqual(10, altObject.x);
            Assert.AreEqual(textSent, AltDriver.RowsCarryText(new List<AltObject> { altObject }));
        }

        [Test]
        public void TestRowsCarryTextOnAList()
        {
            // With withText every row has the key; the scene row's text is null.
            var rows = JsonConvert.DeserializeObject<List<AltObjectLight>>("[{\"name\":\"Main\",\"text\":null}," + row + ",\"text\":\"Settings\"}]", settings);
            Assert.IsTrue(AltDriver.RowsCarryText(rows));

            var oldSdkRows = JsonConvert.DeserializeObject<List<AltObjectLight>>("[{\"name\":\"Main\"}," + row + "}]", settings);
            Assert.IsFalse(AltDriver.RowsCarryText(oldSdkRows));

            Assert.IsFalse(AltDriver.RowsCarryText(new List<AltObjectLight>()));
            Assert.IsFalse(AltDriver.RowsCarryText((List<AltObject>)null));
        }

        [Test]
        public void TestObjectReadWithTextIsSerializedWithoutText()
        {
            var altObject = JsonConvert.DeserializeObject<AltObject>(row + ",\"text\":\"Settings\"}", settings);
            var json = JsonConvert.SerializeObject(altObject, settings);
            Assert.IsFalse(json.Contains("\"text\""), json);
            Assert.IsFalse(json.Contains("textSent"), json);

            var light = JsonConvert.DeserializeObject<AltObjectLight>(row + ",\"text\":null}", settings);
            json = JsonConvert.SerializeObject(light, settings);
            Assert.IsFalse(json.Contains("\"text\""), json);
            Assert.IsFalse(json.Contains("textSent"), json);
        }

        [Test]
        public void TestSdkWritesTextOnlyWhenAsked()
        {
            var light = new AltObjectLight("Main");
            Assert.AreEqual("{\"name\":\"Main\",\"id\":0,\"enabled\":true,\"idCamera\":0,\"transformParentId\":0,\"transformId\":0,\"type\":\"\"}", JsonConvert.SerializeObject(light, settings));

            light.serializeText = true;
            StringAssert.EndsWith(",\"text\":null}", JsonConvert.SerializeObject(light, settings));
        }
    }
}
