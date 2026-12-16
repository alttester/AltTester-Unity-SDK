using System.Collections.Generic;
using System.Linq;
using AltTester.AltTesterSDK.Driver;
using AltTester.AltTesterSDK.Driver.Commands;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace AltTester.AltTesterSDK.Driver.Tests
{
    /// <summary>
    /// Checks the withText flag of getAllLoadedScenesAndObjects and findObjects: each row's text must be what a
    /// getText for that object returns (null where getText fails), and replies without the flag must have no text key.
    /// The rows are read as raw JSON so the presence of the key can be checked.
    /// </summary>
    public abstract class TestWithTextBase : TestBase
    {
        protected List<JObject> GetAllLoadedScenesAndObjectsRaw(bool withText, bool enabled = true)
        {
            var cmdParams = new AltGetAllLoadedScenesAndObjectsParams("//*", By.NAME, "//*", enabled) { withText = withText };
            return SendRaw(cmdParams);
        }

        protected List<JObject> FindObjectsRaw(string path, bool withText, bool enabled = true)
        {
            var cmdParams = new AltFindObjectsParams(path, By.NAME, "//", enabled) { withText = withText };
            return SendRaw(cmdParams);
        }

        private List<JObject> SendRaw(CommandParams cmdParams)
        {
            altDriver.CommunicationHandler.Send(cmdParams);
            return altDriver.CommunicationHandler.Recvall<List<JObject>>(cmdParams);
        }

        /// <summary>
        /// A row that stands for a scene, DontDestroyOnLoad or "UIToolkit Elements" rather than an object.
        /// </summary>
        protected static bool IsMarker(JObject row)
        {
            return row.Value<int>("id") == 0 && row.Value<string>("type") == "";
        }

        /// <summary>
        /// The text getText returns for the object of a row, or null when getText fails.
        /// </summary>
        protected string GetTextOrNull(JObject row)
        {
            var altObject = row.ToObject<AltObject>();
            altObject.CommHandler = altDriver.CommunicationHandler;
            try
            {
                return altObject.GetText();
            }
            catch (CommandResponseTimeoutException)
            {
                throw;
            }
            catch (AltException)
            {
                return null;
            }
        }

        protected void AssertEveryRowHasTheTextOfGetText(List<JObject> rows)
        {
            Assert.IsNotEmpty(rows);
            var differences = new List<string>();
            foreach (var row in rows)
            {
                Assert.IsTrue(row.ContainsKey("text"), "Row without text: " + row);
                var text = row["text"].Type == JTokenType.Null ? null : row.Value<string>("text");
                var expected = IsMarker(row) ? null : GetTextOrNull(row);
                if (text != expected)
                    differences.Add(string.Format("{0} (id {1}): withText {2}, getText {3}", row.Value<string>("name"), row.Value<int>("id"), Quote(text), Quote(expected)));
            }
            Assert.IsEmpty(differences, string.Join("\n", differences));
        }

        protected static void AssertNoRowHasText(List<JObject> rows)
        {
            Assert.IsNotEmpty(rows);
            foreach (var row in rows)
                Assert.IsFalse(row.ContainsKey("text"), "Row with text although withText was not set: " + row);
        }

        /// <summary>
        /// Without the text key, the rows with and without withText must be the same.
        /// </summary>
        protected static void AssertSameRowsApartFromText(List<JObject> withoutText, List<JObject> withText, params string[] ignoredKeys)
        {
            Assert.AreEqual(withoutText.Count, withText.Count);
            for (int i = 0; i < withoutText.Count; i++)
            {
                var expected = (JObject)withoutText[i].DeepClone();
                var actual = (JObject)withText[i].DeepClone();
                actual.Remove("text");
                foreach (var key in ignoredKeys)
                {
                    expected.Remove(key);
                    actual.Remove(key);
                }
                Assert.IsTrue(JToken.DeepEquals(expected, actual), string.Format("Row {0} differs: {1} vs {2}", i, expected, actual));
            }
        }

        protected static JObject Row(List<JObject> rows, string name)
        {
            var row = rows.FirstOrDefault(r => r.Value<string>("name") == name);
            Assert.IsNotNull(row, "No row named " + name);
            return row;
        }

        protected static string TextOf(JObject row)
        {
            return row["text"].Type == JTokenType.Null ? null : row.Value<string>("text");
        }

        private static string Quote(string text)
        {
            return text == null ? "null" : "\"" + text + "\"";
        }
    }

    /// <summary>
    /// Scene 1 has UI Text, InputField, TextMeshProUGUI, TMP_InputField, buttons whose caption is a child Text
    /// and plain 3D objects.
    /// </summary>
    [TestFixture]
    [Timeout(180000)]
    public class TestWithTextScene1 : TestWithTextBase
    {
        public TestWithTextScene1()
        {
            sceneName = "Scene 1 AltDriverTestScene";
        }

        [Test]
        public void TestGetAllLoadedScenesAndObjectsWithTextMatchesGetText()
        {
            var rows = GetAllLoadedScenesAndObjectsRaw(withText: true);
            AssertEveryRowHasTheTextOfGetText(rows);

            Assert.IsNull(TextOf(Row(rows, sceneName)));
            Assert.IsNotNull(TextOf(Row(rows, "UnityUIInputField")));   // InputField
            Assert.IsNotNull(TextOf(Row(rows, "TextMeshInputField")));  // TMP_InputField
            Assert.IsNotNull(TextOf(Row(rows, "CapsuleInfo")));         // Text
            Assert.IsNull(TextOf(Row(rows, "Capsule")));                // no text component

            // A button has no text of its own: its caption is the child Text.
            var button = Row(rows, "UIButton");
            Assert.IsNull(TextOf(button));
            var caption = rows.Single(r => r.Value<int>("transformParentId") == button.Value<int>("transformId"));
            Assert.IsNotNull(TextOf(caption));

            // TextMeshProUGUI: the Text under the TMP_InputField's Text Area.
            var textArea = Row(rows, "Text Area");
            var tmpText = rows.Single(r => r.Value<int>("transformParentId") == textArea.Value<int>("transformId") && r.Value<string>("name") == "Text");
            Assert.IsNotNull(TextOf(tmpText));
        }

        [Test]
        public void TestGetAllLoadedScenesAndObjectsWithoutTextIsUnchanged()
        {
            var withoutText = GetAllLoadedScenesAndObjectsRaw(withText: false);
            AssertNoRowHasText(withoutText);
            AssertSameRowsApartFromText(withoutText, GetAllLoadedScenesAndObjectsRaw(withText: true));
        }

        [Test]
        public void TestGetAllLoadedScenesAndObjectsWithTextIncludesDisabledObjects()
        {
            AssertEveryRowHasTheTextOfGetText(GetAllLoadedScenesAndObjectsRaw(withText: true, enabled: false));
        }

        [Test]
        public void TestFindObjectsWithTextMatchesGetText()
        {
            var rows = FindObjectsRaw("//*", withText: true);
            AssertEveryRowHasTheTextOfGetText(rows);
            Assert.IsNotNull(TextOf(Row(rows, "UnityUIInputField")));
            Assert.IsNull(TextOf(Row(rows, "Capsule")));
        }

        [Test]
        public void TestFindObjectsWithoutTextIsUnchanged()
        {
            var withoutText = FindObjectsRaw("//*", withText: false);
            AssertNoRowHasText(withoutText);
            // Screen and world positions can move between two calls (animated objects), so they are not compared.
            AssertSameRowsApartFromText(withoutText, FindObjectsRaw("//*", withText: true), "x", "y", "z", "mobileY", "worldX", "worldY", "worldZ");
        }

        [Test]
        public void TestDriverMethodsPassWithText()
        {
            var elements = altDriver.GetAllElements(withText: true);
            Assert.AreEqual(altDriver.FindObject(By.NAME, "CapsuleInfo").GetText(), elements.First(e => e.name == "CapsuleInfo").text);
            Assert.IsNull(elements.First(e => e.name == "Capsule").text);

            var hierarchy = altDriver.GetAllLoadedScenesAndObjects(withText: true);
            Assert.AreEqual(altDriver.FindObject(By.NAME, "UnityUIInputField").GetText(), hierarchy.First(e => e.name == "UnityUIInputField").text);

            Assert.IsTrue(AltDriver.RowsCarryText(elements));
            Assert.IsTrue(elements.All(e => e.textSent));
            Assert.IsTrue(AltDriver.RowsCarryText(hierarchy));
            Assert.IsTrue(hierarchy.All(e => e.textSent));

            var found = altDriver.FindObjects(By.NAME, "CapsuleInfo", withText: true);
            Assert.IsTrue(AltDriver.RowsCarryText(found));
            Assert.AreEqual(found[0].GetText(), found[0].text);
            var contained = altDriver.FindObjectsWhichContain(By.NAME, "Capsule", withText: true);
            Assert.IsTrue(contained.All(e => e.textSent));
            Assert.IsNull(contained.First(e => e.name == "Capsule").text);
            Assert.IsFalse(AltDriver.RowsCarryText(altDriver.FindObjects(By.NAME, "CapsuleInfo")));

            var elementsWithoutText = altDriver.GetAllElements();
            Assert.IsTrue(elementsWithoutText.All(e => e.text == null && !e.textSent));
            Assert.IsFalse(AltDriver.RowsCarryText(elementsWithoutText));
            var hierarchyWithoutText = altDriver.GetAllLoadedScenesAndObjects();
            Assert.IsTrue(hierarchyWithoutText.All(e => e.text == null && !e.textSent));
            Assert.IsFalse(AltDriver.RowsCarryText(hierarchyWithoutText));
        }

        [Test]
        public void TestObjectFromWithTextReplyIsSentWithoutText()
        {
            // An object read with withText is sent back as a command argument without its text.
            var inputField = altDriver.GetAllElements(withText: true).First(e => e.name == "UnityUIInputField");
            Assert.IsFalse(Newtonsoft.Json.JsonConvert.SerializeObject(inputField).Contains("\"text\""));
            Assert.AreEqual(inputField.text, inputField.GetText());
        }
    }

    /// <summary>
    /// Scene 15 has UI Toolkit Labels, a TextField, Buttons and a Toggle.
    /// </summary>
    [TestFixture]
    [Timeout(180000)]
    public class TestWithTextScene15 : TestWithTextBase
    {
        public TestWithTextScene15()
        {
            sceneName = "Scene 15 UIToolkit";
        }

        [Test]
        public void TestGetAllLoadedScenesAndObjectsWithTextMatchesGetText()
        {
            var rows = GetAllLoadedScenesAndObjectsRaw(withText: true);
            AssertEveryRowHasTheTextOfGetText(rows);

            Assert.IsNull(TextOf(Row(rows, "UIToolkit Elements")));
            Assert.IsNotNull(TextOf(Row(rows, "counter-label")));   // Label
            Assert.IsNotNull(TextOf(Row(rows, "textfield-name")));  // TextField
        }

        [Test]
        public void TestGetAllLoadedScenesAndObjectsWithoutTextIsUnchanged()
        {
            var withoutText = GetAllLoadedScenesAndObjectsRaw(withText: false);
            AssertNoRowHasText(withoutText);
            AssertSameRowsApartFromText(withoutText, GetAllLoadedScenesAndObjectsRaw(withText: true));
        }

        [Test]
        public void TestFindObjectsWithTextMatchesGetText()
        {
            var rows = FindObjectsRaw("//*", withText: true);
            AssertEveryRowHasTheTextOfGetText(rows);
            Assert.IsNotNull(TextOf(Row(rows, "counter-label")));
            Assert.IsNotNull(TextOf(Row(rows, "textfield-name")));
        }
    }
}
