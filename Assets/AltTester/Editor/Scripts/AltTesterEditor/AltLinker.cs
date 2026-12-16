/*
    Copyright(C) 2026 Altom Consulting
*/

using System.IO;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.UnityLinker;
using UnityEngine;

namespace AltTester.AltTesterUnitySDK.Editor
{
    /// <summary>
    /// Keeps the code AltTester® reaches through reflection from being stripped in instrumented builds: the AltTester®
    /// assemblies and AltTester.NLog, the TextMeshPro members used by the get/set text commands, and the System.Core expression
    /// interpreter. Builds without ALTTESTER get an empty link.xml, so they don't carry this code.
    /// </summary>
    internal class AltLinker : IUnityLinkerProcessor
    {
        // The AltTester® assemblies are listed under both names, all with ignoreIfMissing: the released package ships
        // precompiled modules, and the source project (sdk-package) builds them from assembly definitions. Without
        // them, Managed Stripping Level Low and higher removes the constructors of the command parameter classes and
        // AltAxis, which are created from JSON through reflection.
        private const string instrumentedBuildLinkXml =
@"<linker>
    <assembly fullname=""AltTesterCommandsModule"" preserve=""all"" ignoreIfMissing=""1"" />
    <assembly fullname=""AltTesterCommonModule"" preserve=""all"" ignoreIfMissing=""1"" />
    <assembly fullname=""AltTesterCommunicationModule"" preserve=""all"" ignoreIfMissing=""1"" />
    <assembly fullname=""AltTesterDriverModule"" preserve=""all"" ignoreIfMissing=""1"" />
    <assembly fullname=""AltTesterInputModule"" preserve=""all"" ignoreIfMissing=""1"" />
    <assembly fullname=""AltTesterLoggingModule"" preserve=""all"" ignoreIfMissing=""1"" />
    <assembly fullname=""AltTesterProxyModule"" preserve=""all"" ignoreIfMissing=""1"" />
    <assembly fullname=""AltTesterUIModule"" preserve=""all"" ignoreIfMissing=""1"" />
    <assembly fullname=""AltTester.AltTesterUnitySDK"" preserve=""all"" ignoreIfMissing=""1"" />
    <assembly fullname=""AltTester.AltTesterUnitySDK.Driver"" preserve=""all"" ignoreIfMissing=""1"" />
    <assembly fullname=""AltTester.NLog"" preserve=""all"" ignoreIfMissing=""1"" />
    <assembly fullname=""System.Core"">
        <type fullname=""System.Linq.Expressions.Interpreter.LightLambda"" preserve=""all"" />
    </assembly>
    <assembly fullname=""Unity.TextMeshPro"" ignoreIfMissing=""1"">
        <type fullname=""TMPro.TMP_Text"">
            <property name=""text"" />
        </type>
        <type fullname=""TMPro.TMP_InputField"">
            <property name=""text"" />
            <property name=""onValueChanged"" />
            <property name=""onSubmit"" />
            <property name=""onEndEdit"" />
        </type>
    </assembly>
{0}</linker>
";

        private const string panelRendererLinkXml =
@"    <assembly fullname=""UnityEngine.UIElementsModule"">
        <type fullname=""UnityEngine.UIElements.PanelRenderer"">
            <property name=""panelSettings"" />
        </type>
    </assembly>
";

        private const string propertyLinkXml =
@"    <assembly fullname=""{0}"">
        <type fullname=""{1}"">
            <property name=""{2}"" />
        </type>
    </assembly>
";

        public int callbackOrder => 0;

        public string GenerateAdditionalLinkXmlFile(BuildReport report, UnityLinkerBuildPipelineData data)
        {
            var linkXmlPath = Path.Combine(Path.GetDirectoryName(Application.dataPath), "Temp", "AltTesterLink.xml");
            Directory.CreateDirectory(Path.GetDirectoryName(linkXmlPath));
            var hasPanelRenderer = System.Type.GetType("UnityEngine.UIElements.PanelRenderer, UnityEngine.UIElementsModule") != null;
            var linkXml = AltBuildInstrumentation.IsInstrumentedBuild(data.target)
                ? string.Format(instrumentedBuildLinkXml, (hasPanelRenderer ? panelRendererLinkXml : "") + BackButtonLeavesAppLinkXml())
                : "<linker />\n";
            File.WriteAllText(linkXmlPath, linkXml);
            return linkXmlPath;
        }

        /// <summary>
        /// The Input module reads backButtonLeavesApp through reflection (Application on Unity 6.7 and newer, Input
        /// before that), so the linker can't see it. Keep whichever one this Unity version has.
        /// </summary>
        private static string BackButtonLeavesAppLinkXml()
        {
            const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static;
            var property = typeof(Application).GetProperty("backButtonLeavesApp", flags)
                ?? System.Type.GetType("UnityEngine.Input, UnityEngine.InputLegacyModule")?.GetProperty("backButtonLeavesApp", flags);
            if (property == null)
                return "";
            var type = property.DeclaringType;
            return string.Format(propertyLinkXml, type.Assembly.GetName().Name, type.FullName, property.Name);
        }
    }
}
