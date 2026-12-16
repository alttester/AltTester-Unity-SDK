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

using System;
using AltTester.AltTesterSDK.Driver;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace AltTester.AltTesterUnitySDK.Commands
{
    /// <summary>
    /// Turns an AltObject sent as an argument (CallComponentMethod, CallStaticMethod,
    /// SetComponentProperty) into the live object it points to.
    /// </summary>
    /// <remarks>
    /// The drivers serialize an AltObject argument as JSON with its <c>id</c>. Without this
    /// converter Newtonsoft deserializes that JSON by calling the public <c>GameObject</c>
    /// constructor, which adds a new, empty GameObject to the scene and passes it to the
    /// method instead of the object the test found. For Component types it fails or, for
    /// MonoBehaviours, builds a detached instance with <c>new</c>.
    /// The id is matched the same way FindObject(By.ID) matches it, through
    /// <see cref="AltObjectIdExtensions.GetObjectInstanceId"/> (in <see cref="AltRunner.GetGameObject"/>).
    /// </remarks>
    internal class AltObjectArgumentConverter : JsonConverter
    {
        public override bool CanRead { get { return true; } }

        public override bool CanWrite { get { return false; } }

        public override bool CanConvert(Type objectType)
        {
            return IsUnityObjectArgumentType(objectType);
        }

        public static bool IsUnityObjectArgumentType(Type type)
        {
            return type == typeof(UnityEngine.GameObject)
                || type == typeof(UnityEngine.Object)
                || typeof(UnityEngine.Component).IsAssignableFrom(type);
        }

        public override object ReadJson(JsonReader reader, Type objectType, object existingValue, JsonSerializer serializer)
        {
            if (reader.TokenType == JsonToken.Null)
                return null;

            JToken token = JToken.Load(reader);
            JObject altObjectJson = token as JObject;
            int id;
            if (!tryGetId(altObjectJson == null ? null : altObjectJson["id"], out id))
            {
                throw new FailedToParseArgumentsException(string.Format(
                    "Could not parse parameter '{0}' to type {1}. Pass an AltObject (for example the result of FindObject) or null.",
                    token.ToString(Formatting.None), objectType));
            }

            JToken nameToken = altObjectJson["name"];
            string name = nameToken != null && nameToken.Type == JTokenType.String ? nameToken.Value<string>() : null;

            UnityEngine.GameObject gameObject = AltRunner.GetGameObject(id, throwError: false);
            if (gameObject == null)
            {
                throw new NotFoundException(string.Format(
                    "Object with id={0}{1} passed as an argument of type {2} was not found",
                    id, name == null ? "" : " and name=" + name, objectType));
            }

            if (objectType == typeof(UnityEngine.GameObject) || objectType == typeof(UnityEngine.Object))
                return gameObject;

            UnityEngine.Component component = gameObject.GetComponent(objectType);
            if (component == null)
            {
                throw new ComponentNotFoundException(string.Format(
                    "Component {0} not found on object with id={1} and name={2} passed as an argument",
                    objectType, id, gameObject.name));
            }
            return component;
        }

        /// <summary>
        /// Reads an AltObject id. Rejects anything that is not an integer in the Int32 range, so an
        /// id like 2147483648 is reported as a parse error instead of an OverflowException.
        /// </summary>
        private static bool tryGetId(JToken idToken, out int id)
        {
            id = 0;
            if (idToken == null || idToken.Type != JTokenType.Integer)
                return false;

            // JSON integers parse to long, or to BigInteger when they don't fit in a long.
            object rawId = ((JValue)idToken).Value;
            if (!(rawId is long || rawId is int))
                return false;

            long longId = Convert.ToInt64(rawId);
            if (longId < int.MinValue || longId > int.MaxValue)
                return false;

            id = (int)longId;
            return true;
        }

        public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer)
        {
            throw new NotSupportedException("AltObjectArgumentConverter only reads arguments");
        }
    }
}
