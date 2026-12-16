/*
    Copyright(C) 2026 Altom Consulting
*/

using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace AltTester.AltTesterUnitySDK.Editor
{
    /// <summary>
    /// Removes the NLog.dll and NLog.xml that AltTester® 2.4.1 and older shipped, when a newer package was imported
    /// over them.
    /// </summary>
    /// <remarks>
    /// Since 2.4.2, AltTester® ships its NLog as AltTester.NLog.dll, with its own assembly name and namespace, so it
    /// doesn't conflict with a project's own NLog. The renamed files keep the GUIDs of the old ones. Importing the
    /// .unitypackage over 2.4.1 therefore puts AltTester.NLog.dll into the old nlog.4.7.9 folder, next to the old
    /// NLog.dll, which stays loaded: Unity never deletes files on import.
    ///
    /// Only NLog.dll and NLog.xml in the same folder as AltTester's AltTester.NLog.dll are removed, and only under
    /// Assets/, in a 3rdParty folder (Package Manager installs replace the whole package). A project's own NLog lives
    /// in another folder and is never touched.
    /// </remarks>
    [InitializeOnLoad]
    public static class AltLegacyNLogCleanup
    {
        private const string altTesterNLogName = "AltTester.NLog";
        private const string altTesterNLogFileName = altTesterNLogName + ".dll";
        private static readonly string[] leftoverFileNames = { "NLog.dll", "NLog.xml" };

        static AltLegacyNLogCleanup()
        {
            EditorApplication.delayCall += RemoveLeftovers;
        }

        public static void RemoveLeftovers()
        {
            foreach (string guid in AssetDatabase.FindAssets(altTesterNLogName, new[] { "Assets" }))
            {
                foreach (string leftover in GetLeftoverPaths(AssetDatabase.GUIDToAssetPath(guid), File.Exists))
                {
                    if (AssetDatabase.DeleteAsset(leftover))
                        Debug.Log("AltTester®: removed " + leftover + ", left over from AltTester® 2.4.1 or older. AltTester® now uses " + altTesterNLogFileName + ".");
                    else
                        Debug.LogWarning("AltTester®: couldn't remove " + leftover + ", left over from AltTester® 2.4.1 or older. Delete it by hand: it can conflict with your project's own NLog.");
                }
            }
        }

        /// <summary>
        /// Returns the NLog files an older AltTester® left next to <paramref name="altTesterNLogPath"/>, the asset path
        /// of AltTester.NLog.dll. <paramref name="fileExists"/> checks a path relative to the project folder.
        /// </summary>
        public static List<string> GetLeftoverPaths(string altTesterNLogPath, Func<string, bool> fileExists)
        {
            var leftovers = new List<string>();
            if (string.IsNullOrEmpty(altTesterNLogPath))
                return leftovers;

            string path = altTesterNLogPath.Replace('\\', '/');
            if (Path.GetFileName(path) != altTesterNLogFileName
                || !path.StartsWith("Assets/", StringComparison.Ordinal)
                || path.IndexOf("/3rdParty/", StringComparison.Ordinal) < 0)
                return leftovers;

            string folder = path.Substring(0, path.Length - altTesterNLogFileName.Length);
            foreach (string fileName in leftoverFileNames)
            {
                if (fileExists(folder + fileName))
                    leftovers.Add(folder + fileName);
            }
            return leftovers;
        }
    }
}
