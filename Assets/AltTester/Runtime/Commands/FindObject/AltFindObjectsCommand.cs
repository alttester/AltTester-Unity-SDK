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
    class AltFindObjectsCommand : AltBaseFindObjectsCommand<List<AltObject>>
    {
        public AltFindObjectsCommand(AltGameFindObjectsParams cmdParams) : base(cmdParams)
        {
            withText = cmdParams.withText;
        }

        private readonly bool withText;

        public override List<AltObject> Execute()
        {
            UnityEngine.Camera camera = null;
            if (IsCameraSpecified(CommandParams.cameraConditions))
            {
                camera = GetCamera(CommandParams.cameraConditions);
                if (camera == null) throw new CameraNotFoundException();
            }
            var foundObjects = new List<AltObject>();
            foreach (UnityEngine.GameObject testableObject in FindObjects(null, CommandParams.objectConditions, 0, false, CommandParams.enabled))
            {
                foundObjects.Add(AltObjectTexts.WithText(AltRunner._altRunner.GameObjectToAltObject(testableObject, camera), testableObject, withText));
            }

            return foundObjects;
        }
    }


}
