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


using AltTester.AltTesterSDK.Driver;
using UnityEngine;

namespace AltTester.AltTesterUnitySDK.Commands
{
    /// <summary>
    /// Fills the text of the rows that findObjects and getAllLoadedScenesAndObjects return when the command was
    /// sent with withText. The text is the one getText returns, or null when the object has no text.
    /// Without withText the rows are left as they are, so their JSON doesn't change.
    /// </summary>
    static class AltObjectTexts
    {
        public static AltObjectLight WithText(AltObjectLight row, GameObject gameObject, bool withText)
        {
            if (withText)
                SetText(row, AltGetTextCommand.TryGetText(gameObject, out var text) ? text : null);
            return row;
        }

        public static AltObject WithText(AltObject row, GameObject gameObject, bool withText)
        {
            if (withText)
            {
                row.serializeText = true;
                row.text = AltGetTextCommand.TryGetText(gameObject, out var text) ? text : null;
            }
            return row;
        }

        /// <summary>
        /// A row that is not an object (a scene, DontDestroyOnLoad, "UIToolkit Elements"): its text is null.
        /// </summary>
        public static AltObjectLight Marker(string name, bool withText)
        {
            var row = new AltObjectLight(name);
            if (withText)
                SetText(row, null);
            return row;
        }


        private static void SetText(AltObjectLight row, string text)
        {
            row.serializeText = true;
            row.text = text;
        }
    }
}
