/*
    Copyright(C) 2026 Altom Consulting

    This program is free software: you can redistribute it and/or modify
    it under the terms of the GNU General Public License as published by
    the Free Software Foundation, either version 3 of the License, or
    (at your option) any later version.

    This program is distributed in the hope that it will be useful,
    but WITHOUT ANY WARRANTY; without even the implied warranty of
    MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the
    GNU General Public License for more details.

    You should have received a copy of the GNU General Public License
    along with this program. If not, see <https://www.gnu.org/licenses/>.
*/

using System.Collections.Generic;
using AltTester.AltTesterSDK.Driver;
using AltTester.AltTesterSDK.Driver.Commands;

namespace AltTester.AltTesterUnitySDK.Commands
{
    class AltOldGetAllLoadedScenesAndObjectsCommand : AltOldBaseFindObjetsCommand<List<AltObjectLight>>
    {
        public AltOldGetAllLoadedScenesAndObjectsCommand(AltGetAllLoadedScenesAndObjectsParams cmdParams) : base(cmdParams)
        {
            withText = cmdParams.withText;
        }

        private readonly bool withText;

        public override List<AltObjectLight> Execute()
        {
            List<AltObjectLight> foundObjects = new List<AltObjectLight>();
            for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
            {
                var scene = UnityEngine.SceneManagement.SceneManager.GetSceneAt(i);
                foundObjects.Add(AltObjectTexts.Marker(scene.name, withText));
                foreach (UnityEngine.GameObject rootGameObject in UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).GetRootGameObjects())
                {
                    if (CommandParams.enabled == false || rootGameObject.activeSelf)
                    {
                        foundObjects.Add(AltObjectTexts.WithText(AltRunner._altRunner.GameObjectToAltObjectLight(rootGameObject), rootGameObject, withText));
                        foundObjects.AddRange(getAllChildren(rootGameObject));
                    }
                }
            }

            var doNotDestroyOnLoadObjects = AltRunner.GetDontDestroyOnLoadObjects();
            if (doNotDestroyOnLoadObjects.Length != 0)
            {
                foundObjects.Add(AltObjectTexts.Marker("DontDestroyOnLoad", withText));
            }
            foreach (var destroyOnLoadObject in AltRunner.GetDontDestroyOnLoadObjects())
            {
                if (CommandParams.enabled == false || destroyOnLoadObject.activeSelf)
                {
                    foundObjects.Add(AltObjectTexts.WithText(AltRunner._altRunner.GameObjectToAltObjectLight(destroyOnLoadObject), destroyOnLoadObject, withText));
                    foundObjects.AddRange(getAllChildren(destroyOnLoadObject));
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
