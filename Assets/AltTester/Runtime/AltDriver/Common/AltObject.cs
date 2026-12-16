/*
    Copyright(C) 2026 Altom Consulting
*/

using System;
using System.Collections.Generic;
using System.Threading;
using AltTester.AltTesterSDK.Driver.Commands;

namespace AltTester.AltTesterSDK.Driver
{
    public class AltObject
    {
        public string name;
        public int id;
        public int x;
        public int y;
        public int z;
        public int mobileY;
        public string type;
        public bool enabled;
        public float worldX;
        public float worldY;
        public float worldZ;
        public int idCamera;
        public int transformParentId;
        public int transformId;
        private string textValue;

        /// <summary>
        /// The object's text, as GetText returns it, or null when the object has no text.
        /// Only set when FindObjects was sent with withText; null otherwise, also when the SDK is older than the flag.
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
        /// The SDK sets it for replies to commands sent with withText, so other replies and the objects
        /// the driver sends back as command arguments are unchanged.
        /// </summary>
        [Newtonsoft.Json.JsonIgnore]
        public bool serializeText;
        [Newtonsoft.Json.JsonIgnore]
        public IDriverCommunication CommHandler;

        public bool ShouldSerializetext()
        {
            return serializeText;
        }

        public AltObject(string name, int id = 0, int x = 0, int y = 0, int z = 0, int mobileY = 0, string type = "", bool enabled = true, float worldX = 0, float worldY = 0, float worldZ = 0, int idCamera = 0, int transformParentId = 0, int transformId = 0)
        {
            this.name = name;
            this.id = id;
            this.x = x;
            this.y = y;
            this.z = z;
            this.mobileY = mobileY;
            this.type = type;
            this.enabled = enabled;
            this.worldX = worldX;
            this.worldY = worldY;
            this.worldZ = worldZ;
            this.idCamera = idCamera;
            this.transformParentId = transformParentId;
            this.transformId = transformId;
        }

        public AltObject UpdateObject()
        {
            var altObject = new AltFindObject(CommHandler, By.ID, this.id.ToString(), By.NAME, "", this.enabled).Execute();
            x = altObject.x;
            y = altObject.y;
            z = altObject.z;
            id = altObject.id;
            name = altObject.name;
            mobileY = altObject.mobileY;
            type = altObject.type;
            enabled = altObject.enabled;
            worldX = altObject.worldX;
            worldY = altObject.worldY;
            worldZ = altObject.worldZ;
            idCamera = altObject.idCamera;
            transformParentId = altObject.transformParentId;
            transformId = altObject.transformId;

            CommHandler.SleepFor(CommHandler.GetDelayAfterCommand());
            return this;
        }
        public AltObject GetParent()
        {
            var altObject = new AltFindObject(CommHandler, By.PATH, "//*[@id=" + this.id + "]/..", By.NAME, "", true).Execute();
            CommHandler.SleepFor(CommHandler.GetDelayAfterCommand());
            return altObject;
        }

        [Obsolete("getParent is deprecated, please use GetParent instead.")]
        public AltObject getParent()
        {
            var altObject = new AltFindObject(CommHandler, By.PATH, "//*[@id=" + this.id + "]/..", By.NAME, "", true).Execute();
            CommHandler.SleepFor(CommHandler.GetDelayAfterCommand());
            return altObject;
        }
        public AltObject FindObjectFromObject(By by, string value, By cameraBy = By.NAME, string cameraValue = "", bool enabled = true)
        {
            var findObject = new AltFindObjectFromObject(CommHandler, by, value, cameraBy, cameraValue, enabled, this).Execute();
            CommHandler.SleepFor(CommHandler.GetDelayAfterCommand());
            return findObject;
        }
        public AltVector2 GetScreenPosition()
        {
            return new AltVector2(x, y);
        }

        [Obsolete("getScreenPosition is deprecated, please use GetScreenPosition instead.")]
        public AltVector2 getScreenPosition()
        {
            return new AltVector2(x, y);
        }
        public AltVector3 GetWorldPosition()
        {
            return new AltVector3(worldX, worldY, worldZ);
        }

        [Obsolete("getWorldPosition is deprecated, please use GetWorldPosition instead.")]
        public AltVector3 getWorldPosition()
        {
            return new AltVector3(worldX, worldY, worldZ);
        }
        public T GetComponentProperty<T>(string componentName, string propertyName, string assemblyName, int maxDepth = 2)
        {
            var propertyValue = new AltGetComponentProperty<T>(CommHandler, componentName, propertyName, assemblyName, maxDepth, this).Execute();
            CommHandler.SleepFor(CommHandler.GetDelayAfterCommand());
            return propertyValue;
        }
        public T WaitForComponentProperty<T>(string componentName, string propertyName, T propertyValue, string assemblyName, double timeout = 20, double interval = 0.5, bool getPropertyAsString = false, int maxDepth = 2)
        {
            if (CommHandler.GetImplicitTimeout() != -1 && timeout == 20)
                timeout = CommHandler.GetImplicitTimeout();
            var propertyFound = new AltWaitForComponentProperty<T>(CommHandler, componentName, propertyName, propertyValue, assemblyName, timeout, interval, getPropertyAsString, maxDepth, this).Execute();
            CommHandler.SleepFor(CommHandler.GetDelayAfterCommand());
            return propertyFound;
        }
        public void SetComponentProperty(string componentName, string propertyName, object value, string assemblyName)
        {
            new AltSetComponentProperty(CommHandler, componentName, propertyName, value, assemblyName, this).Execute();
            CommHandler.SleepFor(CommHandler.GetDelayAfterCommand());
        }

        public T CallComponentMethod<T>(string componentName, string methodName, string assemblyName, object[] parameters, string[] typeOfParameters = null)
        {
            var result = new AltCallComponentMethod<T>(CommHandler, componentName, methodName, parameters, typeOfParameters, assemblyName, this).Execute();
            CommHandler.SleepFor(CommHandler.GetDelayAfterCommand());
            return result;
        }

        public string GetText()
        {
            var text = new AltGetText(CommHandler, this).Execute();
            CommHandler.SleepFor(CommHandler.GetDelayAfterCommand());
            return text;
        }

        public AltObject SetText(string text, bool submit = false)
        {
            var altObject = new AltSetText(CommHandler, this, text, submit).Execute();
            CommHandler.SleepFor(CommHandler.GetDelayAfterCommand());
            return altObject;
        }

        /// <summary>
        /// Click current object
        /// </summary>
        /// <param name="count">Number of times to click</param>
        /// <param name="interval">Interval between clicks in seconds</param>
        /// <param name="wait">Wait for command to finish</param>
        /// <returns>The clicked object</returns>
        public AltObject Click(int count = 1, float interval = 0.1f, bool wait = true)
        {
            var altObject = new AltClickElement(CommHandler, this, count, interval, wait).Execute();
            CommHandler.SleepFor(CommHandler.GetDelayAfterCommand());
            return altObject;
        }

        [Obsolete("PointerUpFromObject is deprecated, please use PointerUp instead.")]
        public AltObject PointerUpFromObject()
        {
            return PointerUp();
        }

        public AltObject PointerUp()
        {
            var altObject = new AltPointerUpFromObject(CommHandler, this).Execute();
            CommHandler.SleepFor(CommHandler.GetDelayAfterCommand());
            return altObject;
        }

        [Obsolete("PointerDownFromObject is deprecated, please use PointerDown instead.")]
        public AltObject PointerDownFromObject()
        {
            return PointerDown();
        }

        public AltObject PointerDown()
        {
            var altObject = new AltPointerDownFromObject(CommHandler, this).Execute();
            CommHandler.SleepFor(CommHandler.GetDelayAfterCommand());
            return altObject;
        }

        [Obsolete("PointerEnterObject is deprecated, please use PointerEnter instead.")]
        public AltObject PointerEnterObject()
        {
            return PointerEnter();
        }

        public AltObject PointerEnter()
        {
            var altObject = new AltPointerEnterObject(CommHandler, this).Execute();
            CommHandler.SleepFor(CommHandler.GetDelayAfterCommand());
            return altObject;
        }

        [Obsolete("PointerExitObject is deprecated, please use PointerExit instead.")]
        public AltObject PointerExitObject()
        {
            return PointerExit();
        }

        public AltObject PointerExit()
        {
            var altObject = new AltPointerExitObject(CommHandler, this).Execute();
            CommHandler.SleepFor(CommHandler.GetDelayAfterCommand());
            return altObject;
        }

        /// <summary>
        /// Tap current object
        /// </summary>
        /// <param name="count">Number of taps</param>
        /// <param name="interval">Interval in seconds</param>
        /// <param name="wait">Wait for command to finish</param>
        /// <returns>The tapped object</returns>
        public AltObject Tap(int count = 1, float interval = 0.1f, bool wait = true)
        {
            var altObject = new AltTapElement(CommHandler, this, count, interval, wait).Execute();
            CommHandler.SleepFor(CommHandler.GetDelayAfterCommand());
            return altObject;
        }

        public System.Collections.Generic.List<AltComponent> GetAllComponents()
        {
            var altObject = new AltGetAllComponents(CommHandler, this).Execute();
            CommHandler.SleepFor(CommHandler.GetDelayAfterCommand());
            return altObject;
        }

        public System.Collections.Generic.List<AltProperty> GetAllProperties(AltComponent altComponent, AltPropertiesSelections altPropertiesSelections = AltPropertiesSelections.ALLPROPERTIES)
        {
            var altObject = new AltGetAllProperties(CommHandler, altComponent, this, altPropertiesSelections).Execute();
            CommHandler.SleepFor(CommHandler.GetDelayAfterCommand());
            return altObject;
        }

        public System.Collections.Generic.List<AltProperty> GetAllFields(AltComponent altComponent, AltFieldsSelections altFieldsSelections = AltFieldsSelections.ALLFIELDS)
        {
            var altObject = new AltGetAllFields(CommHandler, altComponent, this, altFieldsSelections).Execute();
            CommHandler.SleepFor(CommHandler.GetDelayAfterCommand());
            return altObject;
        }

        public System.Collections.Generic.List<string> GetAllMethods(AltComponent altComponent, AltMethodSelection methodSelection = AltMethodSelection.ALLMETHODS)
        {
            var altObject = new AltGetAllMethods(CommHandler, altComponent, methodSelection).Execute();
            CommHandler.SleepFor(CommHandler.GetDelayAfterCommand());
            return altObject;
        }
        public T GetVisualElementProperty<T>(string propertyName)
        {
            if (type != "UIToolkit")
            {
                throw new WrongAltObjectTypeException("This method is only available for VisualElement objects");
            }
            var propertyValue = new AltGetVisualElementProperty<T>(CommHandler, propertyName, this).Execute();
            CommHandler.SleepFor(CommHandler.GetDelayAfterCommand());
            return propertyValue;
        }
        public T WaitForVisualElementProperty<T>(string propertyName, T propertyValue, double timeout = 20, double interval = 0.5, bool getPropertyAsString = false)
        {
            if (CommHandler.GetImplicitTimeout() != -1 && timeout == 20)
                timeout = CommHandler.GetImplicitTimeout();
            if (type != "UIToolkit")
            {
                throw new WrongAltObjectTypeException("This method is only available for VisualElement objects");
            }
            var value = new AltWaitForVisualElementProperty<T>(CommHandler, propertyName, propertyValue, timeout, interval, getPropertyAsString, this).Execute();
            CommHandler.SleepFor(CommHandler.GetDelayAfterCommand());
            return value;
        }
        public Dictionary<string, object> GetAllVisualElementProperties()
        {
            if (type != "UIToolkit")
            {
                throw new WrongAltObjectTypeException("This method is only available for VisualElement objects");
            }
            var propertyValue = new AltGetAllVisualElementProperties(CommHandler, this).Execute();
            CommHandler.SleepFor(CommHandler.GetDelayAfterCommand());
            return propertyValue;
        }

    }
}
