/*
    Copyright(C) 2026 Altom Consulting
*/

namespace AltTester.AltTesterSDK.Driver
{
    public class AltObjectLight
    {
        public string name;
        public int id;
        public bool enabled;
        public int idCamera;
        public int transformParentId;
        public int transformId;
        public string type;
        private string textValue;

        /// <summary>
        /// The object's text, as GetText returns it, or null when the object has no text.
        /// Only set when the command was sent with withText; null otherwise, also when the SDK is older than the flag.
        /// Use <see cref="textSent"/> to tell "no text" from "the SDK sent no text".
        /// </summary>
        public string text
        {
            get { return textValue; }
            set
            {
                textValue = value;
                textSent = true;
            }
        }

        /// <summary>
        /// True when <see cref="text"/> was set, which for an object read from a reply means the reply had a text key
        /// (null included). False when the command had no withText, or the SDK is older than the flag and ignored it.
        /// </summary>
        [Newtonsoft.Json.JsonIgnore]
        public bool textSent { get; private set; }
        /// <summary>
        /// When true, <see cref="text"/> is written when this object is serialized, null included.
        /// The SDK sets it for replies to commands sent with withText, so replies without the flag are unchanged.
        /// </summary>
        [Newtonsoft.Json.JsonIgnore]
        public bool serializeText;

        public bool ShouldSerializetext()
        {
            return serializeText;
        }

        public AltObjectLight(string name, string type = "", int id = 0, bool enabled = true, int idCamera = 0, int transformParentId = 0, int transformId = 0)
        {
            this.name = name;
            this.id = id;
            this.enabled = enabled;
            this.idCamera = idCamera;
            this.transformParentId = transformParentId;
            this.transformId = transformId;
            this.type = type;
        }
    }
}
