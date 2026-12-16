/*
    Copyright(C) 2026 Altom Consulting
*/

using System.Collections.Generic;
using System.Linq;
using AltTester.AltTesterSDK.Driver;
using AltTester.AltTesterSDK.Driver.Commands;
using UnityEngine;
using UnityEngine.UIElements;

namespace AltTester.AltTesterUnitySDK.Commands
{
    class AltGetAllLoadedScenesAndObjectsCommand : AltBaseFindObjectsCommand<List<AltObjectLight>>
    {
        public AltGetAllLoadedScenesAndObjectsCommand(AltGameGetAllLoadedScenesAndObjectsParams cmdParams) : base(cmdParams)
        {
            withText = cmdParams.withText;
        }

        private readonly bool withText;

        public override List<AltObjectLight> Execute()
        {
            if (AltRunner._altRunner == null)
            {
                Debug.LogError("[AltGetAllLoadedScenesAndObjectsCommand] AltRunner._altRunner is null. Cannot execute command.");
                return new List<AltObjectLight>();
            }
            List<AltObjectLight> foundObjects = new List<AltObjectLight>();
            for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
            {
                var scene = UnityEngine.SceneManagement.SceneManager.GetSceneAt(i);
                foundObjects.Add(AltObjectTexts.Marker(scene.name, withText));
                var rootObjects = UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).GetRootGameObjects();
                foreach (UnityEngine.GameObject rootGameObject in rootObjects)
                {
                    if (CommandParams.enabled == false || rootGameObject.activeSelf)
                    {
                        try
                        {

                            foundObjects.Add(AltObjectTexts.WithText(AltRunner._altRunner.GameObjectToAltObjectLight(rootGameObject), rootGameObject, withText));
                            foundObjects.AddRange(getAllChildren(rootGameObject));
                        }
                        catch (System.Exception ex)
                        {
                            Debug.LogError("Error while fetching root game object: " + rootGameObject + " and converting it to AltObjectLight with exception: " + ex.Message);
                        }
                    }
                }
            }

            var doNotDestroyOnLoadObjects = AltRunner.GetDontDestroyOnLoadObjects();
            if (doNotDestroyOnLoadObjects.Length != 0)
            {
                foundObjects.Add(AltObjectTexts.Marker("DontDestroyOnLoad", withText));
            }
            List<UIDocument> uiDocumentsDontDestroy = new List<UIDocument>();
            foreach (var destroyOnLoadObject in AltRunner.GetDontDestroyOnLoadObjects())
            {
                try
                {

                    foundObjects.Add(AltObjectTexts.WithText(AltRunner._altRunner.GameObjectToAltObjectLight(destroyOnLoadObject), destroyOnLoadObject, withText));
                    foundObjects.AddRange(getAllChildren(destroyOnLoadObject));
                }
                catch (System.Exception ex)
                {
                    Debug.LogError("Error while fetching DontDestroyOnLoad game object: " + destroyOnLoadObject + " and converting it to AltObjectLight with exception: " + ex.Message);
                }
            }

            return foundObjects;

        }

        private List<AltObjectLight> getAllChildren(UnityEngine.GameObject gameObject)
        {
            List<AltObjectLight> children = new List<AltObjectLight>();
            for (int i = 0; i < gameObject.transform.childCount; i++)
            {
                var child = gameObject.transform.GetChild(i).gameObject;
                if (CommandParams.enabled == false || child.activeSelf)
                {
                    children.Add(AltObjectTexts.WithText(AltRunner._altRunner.GameObjectToAltObjectLight(child), child, withText));
                    children.AddRange(getAllChildren(child));
                }

            }
            return children;
        }
    }
}
