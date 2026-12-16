/*
    Copyright(C) 2026 Altom Consulting
*/

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using AltTester;
using AltTester.AltTesterSDK.Driver.Commands;
using AltTester.AltTesterSDK.Driver.Communication;
using AltTester.AltTesterSDK.Driver.Logging;
using AltTester.AltTesterSDK.Driver.Notifications;

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("AltDriver.Tests")]

namespace AltTester.AltTesterSDK.Driver
{
    public enum By
    {
        TAG, LAYER, NAME, COMPONENT, PATH, ID, TEXT
    }

    public class AltDriver
    {
        private static readonly NLog.Logger logger = DriverLogManager.Instance.GetCurrentClassLogger();
        private readonly IDriverCommunication communicationHandler;
        private static object driverLock = new object();
        public static string VERSION => AltTesterVersion.VERSION;

        public IDriverCommunication CommunicationHandler { get { return communicationHandler; } }

        /// <summary>
        /// Initiates AltDriver and begins connection with the instrumented Unity application through to AltServer.
        /// </summary>
        /// <param name="host">The IP or hostname AltTester® Server is listening on.</param>
        /// <param name="port">The port AltTester® Server is listening on.</param>
        /// <param name="enableLogging">If true it enables driver commands logging to log file and Unity.</param>
        /// <param name="connectTimeout">The connect timeout in seconds.</param>
        /// <param name="appName">The name of the Unity application.</param>
        /// <param name="secureMode">If true it enables secure mode for communication between driver and AltTester® Server.</param>
        public AltDriver(string host = "127.0.0.1", int port = 13000, string appName = "__default__", bool enableLogging = false, int connectTimeout = 60, string platform = "unknown", string platformVersion = "unknown", string deviceInstanceId = "unknown", string appId = "unknown", string driverType = "SDK", bool secureMode = false)
        {
            lock (driverLock)
            {
#if UNITY_EDITOR || ALTTESTER
                var defaultLevels = new Dictionary<AltLogger, AltLogLevel> { { AltLogger.File, AltLogLevel.Debug }, { AltLogger.Unity, AltLogLevel.Debug } };
#else
                var defaultLevels = new Dictionary<AltLogger, AltLogLevel> { { AltLogger.File, AltLogLevel.Debug }, { AltLogger.Console, AltLogLevel.Debug } };
#endif


                if (enableLogging)
                {
                    DriverLogManager.SetupAltDriverLogging(defaultLevels);
                }
                else
                {
                    DriverLogManager.StopLogging();
                }

                logger.Debug(
                    "Connecting to AltTester(R) on host: '{0}', port: '{1}', appName: '{2}', platform: '{3}', platformVersion: '{4}', deviceInstanceId: '{5}' and driverType: '{6}'.",
                    host,
                    port,
                    appName,
                    platform,
                    platformVersion,
                    deviceInstanceId,
                    driverType
                );
                if (driverType == "SDK")
                    driverType = "csharp_" + VERSION;
                while (true)
                {
                    communicationHandler = new DriverCommunicationHandler(host, port, connectTimeout, appName, platform, platformVersion, deviceInstanceId, appId, driverType, secureMode);
                    try
                    {
                        communicationHandler.Connect();
                    }
                    catch
                    {
                        closeAfterFailedConnect(communicationHandler);
                        throw;
                    }

                    try
                    {
                        checkServerVersion();
                        break;
                    }
                    catch (NullReferenceException)//There is a strange situation when sometimes checkServerVersion throws that command params is null. I investigated but didn't find the cause.
                    {
                        communicationHandler.Close();
                    }
                    catch
                    {
                        closeAfterFailedConnect(communicationHandler);
                        throw;
                    }
                }
            }
        }

        private static void closeAfterFailedConnect(IDriverCommunication handler)
        {
            try
            {
                handler.Close();
            }
            catch (Exception e)
            {
                logger.Debug(e, "Failed to close the connection after a failed connect.");
            }
        }

        private static void splitVersion(string version, out string major, out string minor)
        {
            var parts = version.Split(new[] { "." }, StringSplitOptions.None);
            major = parts[0];
            minor = parts.Length > 1 ? parts[1] : string.Empty;
        }

        /// <summary>
        /// Returns whether the driver supports the AltTester(R) SDK it connected to. Unity SDKs (2.x and later) must
        /// match the driver's major and minor version; each can have its own patch version. Unreal SDKs (1.x) have
        /// their own version line and are always accepted.
        /// </summary>
        internal static bool IsServerVersionSupported(string serverVersion, string driverVersion)
        {
            splitVersion(serverVersion, out string majorServer, out string minorServer);
            splitVersion(driverVersion, out string majorDriver, out string minorDriver);

            if (!int.TryParse(majorServer, out int serverMajor) || !int.TryParse(minorServer, out int serverMinor) ||
                !int.TryParse(majorDriver, out int driverMajor) || !int.TryParse(minorDriver, out int driverMinor))
            {
                return false;
            }

            if (serverMajor == 1)
            {
                return true;
            }

            return serverMajor == driverMajor && serverMinor == driverMinor;
        }

        private void checkServerVersion()
        {
            string serverVersion = GetServerVersion();

            if (!IsServerVersionSupported(serverVersion, VERSION))
            {
                splitVersion(VERSION, out string majorDriver, out string minorDriver);
                logger.Warn($"Version mismatch. AltDriver version is {VERSION}. AltTester(R) version is {serverVersion}. Use an AltDriver with the same major and minor version ({majorDriver}.{minorDriver}.x) as the AltTester(R) Unity SDK.");
            }
        }

        public void Stop()
        {
            communicationHandler.Close();
        }
        public void SetImplicitTimeout(float value)
        {
            if (value < 0)
                throw new ArgumentOutOfRangeException("Timeout cannot be negative");
            communicationHandler.SetImplicitTimeout(value);
        }
        public float GetImplicitTimeout()
        {
            return communicationHandler.GetImplicitTimeout();
        }
        public void ResetInput()
        {
            new AltResetInput(communicationHandler).Execute();
        }

        public void SetCommandResponseTimeout(int commandTimeout)
        {
            communicationHandler.SetCommandTimeout(commandTimeout);
        }

        public void SetDelayAfterCommand(float delay)
        {
            communicationHandler.SetDelayAfterCommand(delay);
        }

        public float GetDelayAfterCommand()
        {
            return communicationHandler.GetDelayAfterCommand();
        }

        public string GetServerVersion()
        {
            string serverVersion = new AltGetServerVersion(communicationHandler).Execute();
            communicationHandler.SleepFor(communicationHandler.GetDelayAfterCommand());
            return serverVersion;
        }

        public void SetLogging(bool enableLogging)
        {
            if (enableLogging)
                DriverLogManager.ResumeLogging();
            else
                DriverLogManager.StopLogging();
        }

        public void LoadScene(string scene, bool loadSingle = true)
        {
            new AltLoadScene(communicationHandler, scene, loadSingle).Execute();
            communicationHandler.SleepFor(communicationHandler.GetDelayAfterCommand());
        }

        public void UnloadScene(string scene)
        {
            new AltUnloadScene(communicationHandler, scene).Execute();
            communicationHandler.SleepFor(communicationHandler.GetDelayAfterCommand());
        }

        public List<string> GetAllLoadedScenes()
        {
            var sceneList = new AltGetAllLoadedScenes(communicationHandler).Execute();
            communicationHandler.SleepFor(communicationHandler.GetDelayAfterCommand());
            return sceneList;
        }

        /// <param name="withText">If true, each returned object also carries its text in <see cref="AltObject.text"/> (null for objects without text). Older SDKs ignore it: check <see cref="RowsCarryText(IEnumerable{AltObject})"/>.</param>
        public List<AltObject> FindObjects(By by, string value, By cameraBy = By.NAME, string cameraValue = "", bool enabled = true, bool withText = false)
        {
            var listOfObjects = new AltFindObjects(communicationHandler, by, value, cameraBy, cameraValue, enabled, withText).Execute();
            communicationHandler.SleepFor(communicationHandler.GetDelayAfterCommand());
            return listOfObjects;
        }

        /// <param name="withText">If true, each returned object also carries its text in <see cref="AltObject.text"/> (null for objects without text). Older SDKs ignore it: check <see cref="RowsCarryText(IEnumerable{AltObject})"/>.</param>
        public List<AltObject> FindObjectsWhichContain(By by, string value, By cameraBy = By.NAME, string cameraValue = "", bool enabled = true, bool withText = false)
        {
            var listOfObjects = new AltFindObjectsWhichContain(communicationHandler, by, value, cameraBy, cameraValue, enabled, withText).Execute();
            communicationHandler.SleepFor(communicationHandler.GetDelayAfterCommand());
            return listOfObjects;
        }

        public AltObject FindObject(By by, string value, By cameraBy = By.NAME, string cameraValue = "", bool enabled = true)
        {
            var findObject = new AltFindObject(communicationHandler, by, value, cameraBy, cameraValue, enabled).Execute();
            communicationHandler.SleepFor(communicationHandler.GetDelayAfterCommand());
            return findObject;
        }

        public AltObject FindObjectWhichContains(By by, string value, By cameraBy = By.NAME, string cameraValue = "", bool enabled = true)
        {
            var findObject = new AltFindObjectWhichContains(communicationHandler, by, value, cameraBy, cameraValue, enabled).Execute();
            communicationHandler.SleepFor(communicationHandler.GetDelayAfterCommand());
            return findObject;
        }

        public void SetTimeScale(float timeScale)
        {
            new AltSetTimeScale(communicationHandler, timeScale).Execute();
            communicationHandler.SleepFor(communicationHandler.GetDelayAfterCommand());
        }

        public float GetTimeScale()
        {
            var timeScale = new AltGetTimeScale(communicationHandler).Execute();
            communicationHandler.SleepFor(communicationHandler.GetDelayAfterCommand());
            return timeScale;
        }

        public T CallStaticMethod<T>(string typeName, string methodName, string assemblyName,
                    object[] parameters, string[] typeOfParameters = null)
        {
            var result = new AltCallStaticMethod<T>(communicationHandler, typeName, methodName, parameters, typeOfParameters, assemblyName).Execute();
            communicationHandler.SleepFor(communicationHandler.GetDelayAfterCommand());
            return result;
        }

        public T GetStaticProperty<T>(string componentName, string propertyName, string assemblyName, int maxDepth = 2)
        {
            var propertyValue = new AltGetStaticProperty<T>(communicationHandler, componentName, propertyName, assemblyName, maxDepth).Execute();
            communicationHandler.SleepFor(communicationHandler.GetDelayAfterCommand());
            return propertyValue;
        }

        public void SetStaticProperty(string componentName, string propertyName, string assemblyName, object updatedProperty)
        {
            new AltSetStaticProperty(communicationHandler, componentName, propertyName, assemblyName, updatedProperty).Execute();
            communicationHandler.SleepFor(communicationHandler.GetDelayAfterCommand());
        }

        public void DeletePlayerPref()
        {
            new AltDeletePlayerPref(communicationHandler).Execute();
            communicationHandler.SleepFor(communicationHandler.GetDelayAfterCommand());
        }

        public void DeleteKeyPlayerPref(string keyName)
        {
            new AltDeleteKeyPlayerPref(communicationHandler, keyName).Execute();
            communicationHandler.SleepFor(communicationHandler.GetDelayAfterCommand());
        }

        public void SetKeyPlayerPref(string keyName, int valueName)
        {
            new AltSetKeyPLayerPref(communicationHandler, keyName, valueName).Execute();
            communicationHandler.SleepFor(communicationHandler.GetDelayAfterCommand());
        }

        public void SetKeyPlayerPref(string keyName, float valueName)
        {
            new AltSetKeyPLayerPref(communicationHandler, keyName, valueName).Execute();
            communicationHandler.SleepFor(communicationHandler.GetDelayAfterCommand());
        }

        public void SetKeyPlayerPref(string keyName, string valueName)
        {
            new AltSetKeyPLayerPref(communicationHandler, keyName, valueName).Execute();
            communicationHandler.SleepFor(communicationHandler.GetDelayAfterCommand());
        }

        public int GetIntKeyPlayerPref(string keyName)
        {
            var keyValue = new AltGetIntKeyPlayerPref(communicationHandler, keyName).Execute();
            communicationHandler.SleepFor(communicationHandler.GetDelayAfterCommand());
            return keyValue;
        }

        public float GetFloatKeyPlayerPref(string keyName)
        {
            var keyValue = new AltGetFloatKeyPlayerPref(communicationHandler, keyName).Execute();
            communicationHandler.SleepFor(communicationHandler.GetDelayAfterCommand());
            return keyValue;
        }

        public string GetStringKeyPlayerPref(string keyName)
        {
            var keyValue = new AltGetStringKeyPlayerPref(communicationHandler, keyName).Execute();
            communicationHandler.SleepFor(communicationHandler.GetDelayAfterCommand());
            return keyValue;
        }

        public string GetCurrentScene()
        {
            var sceneName = new AltGetCurrentScene(communicationHandler).Execute();
            communicationHandler.SleepFor(communicationHandler.GetDelayAfterCommand());
            return sceneName;
        }

        /// <summary>
        /// Simulates a swipe action between two points.
        /// </summary>
        /// <param name="start">Coordinates of the screen where the swipe begins</param>
        /// <param name="end">Coordinates of the screen where the swipe ends</param>
        /// <param name="duration">The time measured in seconds to move the mouse from start to end location. Defaults to <c>0.1</c>.</param>
        /// <param name="wait">If set wait for command to finish. Defaults to <c>True</c>.</param>
        public void Swipe(AltVector2 start, AltVector2 end, float duration = 0.1f, bool wait = true)
        {
            new AltSwipe(communicationHandler, start, end, duration, wait).Execute();
            communicationHandler.SleepFor(communicationHandler.GetDelayAfterCommand());
        }

        /// <summary>
        /// Simulates a multipoint swipe action.
        /// </summary>
        /// <param name="positions">A list of positions on the screen where the swipe be made.</param>
        /// <param name="duration">The time measured in seconds to swipe from first position to the last position. Defaults to <code>0.1</code>.</param>
        /// <param name="wait">If set wait for command to finish. Defaults to <c>True</c>.</param>
        public void MultipointSwipe(AltVector2[] positions, float duration = 0.1f, bool wait = true)
        {
            new AltMultipointSwipe(communicationHandler, positions, duration, wait).Execute();
            communicationHandler.SleepFor(communicationHandler.GetDelayAfterCommand());
        }

        /// <summary>
        /// Simulates holding left click button down for a specified amount of time at given coordinates.
        /// </summary>
        /// <param name="coordinates">The coordinates where the button is held down.</param>
        /// <param name="duration">The time measured in seconds to keep the button down.</param>
        /// <param name="wait">If set wait for command to finish. Defaults to <c>True</c>.</param>
        public void HoldButton(AltVector2 coordinates, float duration, bool wait = true)
        {
            Swipe(coordinates, coordinates, duration, wait);
        }

        /// <summary>
        /// Simulates key press action in your app.
        /// </summary>
        /// <param name="keyCode">The key code of the key simulated to be pressed.</param>
        /// <param name="power" >A value between [-1,1] used for joysticks to indicate how hard the button was pressed. Defaults to <c>1</c>.</param>
        /// <param name="duration">The time measured in seconds from the key press to the key release. Defaults to <c>0.1</c></param>
        /// <param name="wait">If set wait for command to finish. Defaults to <c>True</c>.</param>
        public void PressKey(AltKeyCode keyCode, float power = 1, float duration = 0.1f, bool wait = true)
        {
            AltKeyCode[] keyCodes = { keyCode };
            PressKeys(keyCodes, power, duration, wait);
        }

        /// <summary>
        /// Simulates multiple keys pressed action in your app.
        /// </summary>
        /// <param name="keyCodes">The list of key codes of the keys simulated to be pressed.</param>
        /// <param name="power" >A value between [-1,1] used for joysticks to indicate how hard the button was pressed. Defaults to <c>1</c>.</param>
        /// <param name="duration">The time measured in seconds from the key press to the key release. Defaults to <c>0.1</c></param>
        /// <param name="wait">If set wait for command to finish. Defaults to <c>True</c>.</param>
        public void PressKeys(AltKeyCode[] keyCodes, float power = 1, float duration = 0.1f, bool wait = true)
        {
            new AltPressKeys(communicationHandler, keyCodes, power, duration, wait).Execute();
            communicationHandler.SleepFor(communicationHandler.GetDelayAfterCommand());
        }

        public void KeyDown(AltKeyCode keyCode, float power = 1)
        {
            AltKeyCode[] keyCodes = { keyCode };
            KeysDown(keyCodes, power);
        }

        /// <summary>
        /// Simulates multiple keys down action in your app.
        /// </summary>
        /// <param name="keyCodes">The key codes of the keys simulated to be down.</param>
        /// <param name="power" >A value between [-1,1] used for joysticks to indicate how hard the button was pressed. Defaults to <c>1</c>.</param>
        public void KeysDown(AltKeyCode[] keyCodes, float power = 1)
        {
            new AltKeysDown(communicationHandler, keyCodes, power).Execute();
            communicationHandler.SleepFor(communicationHandler.GetDelayAfterCommand());
        }

        public void KeyUp(AltKeyCode keyCode)
        {
            AltKeyCode[] keyCodes = { keyCode };
            KeysUp(keyCodes);
        }

        /// <summary>
        /// Simulates multiple keys up action in your app.
        /// </summary>
        /// <param name="keyCodes">The key codes of the keys simulated to be up.</param>
        public void KeysUp(AltKeyCode[] keyCodes)
        {
            new AltKeysUp(communicationHandler, keyCodes).Execute();
            communicationHandler.SleepFor(communicationHandler.GetDelayAfterCommand());
        }

        /// <summary>
        /// Simulate mouse movement in your app.
        /// </summary>
        /// <param name="coordinates">The screen coordinates</param>
        /// <param name="duration">The time measured in seconds to move the mouse from the current mouse position to the set coordinates. Defaults to <c>0.1f</c></param>
        /// <param name="wait">If set wait for command to finish. Defaults to <c>True</c>.</param>
        public void MoveMouse(AltVector2 coordinates, float duration = 0.1f, bool wait = true)
        {
            new AltMoveMouse(communicationHandler, coordinates, duration, wait).Execute();
            communicationHandler.SleepFor(communicationHandler.GetDelayAfterCommand());
        }

        /// <summary>
        /// Simulate scroll action in your app.
        /// </summary>
        /// <param name="speed">Set how fast to scroll. Positive values will scroll up and negative values will scroll down. Defaults to <code> 1 </code></param>
        /// <param name="duration">The duration of the scroll in seconds. Defaults to <code> 0.1 </code></param>
        /// <param name="wait">If set wait for command to finish. Defaults to <c>True</c>.</param>
        public void Scroll(float speed = 1, float duration = 0.1f, bool wait = true)
        {
            new AltScroll(communicationHandler, speed, 0, duration, wait).Execute();
            communicationHandler.SleepFor(communicationHandler.GetDelayAfterCommand());
        }

        /// <summary>
        /// Simulate scroll action in your app.
        /// </summary>
        /// <param name="scrollValue">Set how fast to scroll. X is horizontal and Y is vertical. Defaults to <code> 1 </code></param>
        /// <param name="duration">The duration of the scroll in seconds. Defaults to <code> 0.1 </code></param>
        /// <param name="wait">If set wait for command to finish. Defaults to <c>True</c>.</param>
        public void Scroll(AltVector2 scrollValue, float duration = 0.1f, bool wait = true)
        {
            new AltScroll(communicationHandler, scrollValue.y, scrollValue.x, duration, wait).Execute();
            communicationHandler.SleepFor(communicationHandler.GetDelayAfterCommand());
        }

        /// <summary>
        /// Tap at screen coordinates
        /// </summary>
        /// <param name="coordinates">The screen coordinates</param>
        /// <param name="count">Number of taps</param>
        /// <param name="interval">Interval between taps in seconds</param>
        /// <param name="wait">If set wait for command to finish. Defaults to <c>True</c>.</param>
        public void Tap(AltVector2 coordinates, int count = 1, float interval = 0.1f, bool wait = true)
        {
            new AltTapCoordinates(communicationHandler, coordinates, count, interval, wait).Execute();
            communicationHandler.SleepFor(communicationHandler.GetDelayAfterCommand());
        }

        /// <summary>
        /// Click at screen coordinates
        /// </summary>
        /// <param name="coordinates">The screen coordinates</param>
        /// <param name="count" >Number of clicks.</param>
        /// <param name="interval">Interval between clicks in seconds</param>
        /// <param name="wait">If set wait for command to finish. Defaults to <c>True</c>.</param>
        public void Click(AltVector2 coordinates, int count = 1, float interval = 0.1f, bool wait = true)
        {
            new AltClickCoordinates(communicationHandler, coordinates, count, interval, wait).Execute();
            communicationHandler.SleepFor(communicationHandler.GetDelayAfterCommand());
        }

        /// <summary>
        /// Simulates device rotation action in your app.
        /// </summary>
        /// <param name="acceleration">The linear acceleration of a device.</param>
        /// <param name="duration">How long the rotation will take in seconds. Defaults to <code>0.1<code>.</param>
        /// <param name="wait">If set wait for command to finish. Defaults to <c>True</c>.</param>
        public void Tilt(AltVector3 acceleration, float duration = 0.1f, bool wait = true)
        {
            new AltTilt(communicationHandler, acceleration, duration, wait).Execute();
            communicationHandler.SleepFor(communicationHandler.GetDelayAfterCommand());
        }

        /// <summary>
        /// Returns all objects in the loaded scenes, with their screen positions.
        /// </summary>
        /// <param name="cameraBy">Set what criteria to use in order to find the camera.</param>
        /// <param name="cameraValue">The value to which the camera's criteria must match.</param>
        /// <param name="enabled">If true, only active objects are returned. Defaults to <c>True</c>.</param>
        /// <param name="withText">If true, each object's <c>text</c> is filled with what GetText returns, or null when the object has no text. Defaults to <c>False</c>. Older SDKs ignore it and <c>text</c> stays null.</param>
        public List<AltObject> GetAllElements(By cameraBy = By.NAME, string cameraValue = "", bool enabled = true, bool withText = false)
        {
            var listOfObjects = new AltGetAllElements(communicationHandler, cameraBy, cameraValue, enabled, withText).Execute();
            communicationHandler.SleepFor(communicationHandler.GetDelayAfterCommand());
            return listOfObjects;
        }

        public List<AltObjectLight> GetAllElementsLight(By cameraBy = By.NAME, string cameraValue = "", bool enabled = true)
        {
            var listOfObjects = new AltGetAllElementsLight(communicationHandler, cameraBy, cameraValue, enabled).Execute();
            communicationHandler.SleepFor(communicationHandler.GetDelayAfterCommand());
            return listOfObjects;
        }

        public void WaitForCurrentSceneToBe(string sceneName, double timeout = 20, double interval = 1)
        {
            if (communicationHandler.GetImplicitTimeout() != -1 && timeout == 20)
                timeout = communicationHandler.GetImplicitTimeout();
            new AltWaitForCurrentSceneToBe(communicationHandler, sceneName, timeout, interval).Execute();
            communicationHandler.SleepFor(communicationHandler.GetDelayAfterCommand());
        }

        public AltObject WaitForObject(By by, string value, By cameraBy = By.NAME, string cameraValue = "", bool enabled = true, double timeout = 20, double interval = 0.5)
        {
            if (communicationHandler.GetImplicitTimeout() != -1 && timeout == 20)
                timeout = communicationHandler.GetImplicitTimeout();
            var objectFound = new AltWaitForObject(communicationHandler, by, value, cameraBy, cameraValue, enabled, timeout, interval).Execute();
            communicationHandler.SleepFor(communicationHandler.GetDelayAfterCommand());
            return objectFound;
        }

        public void WaitForObjectNotBePresent(By by, string value, By cameraBy = By.NAME, string cameraValue = "", bool enabled = true, double timeout = 20, double interval = 0.5)
        {
            if (communicationHandler.GetImplicitTimeout() != -1 && timeout == 20)
                timeout = communicationHandler.GetImplicitTimeout();
            new AltWaitForObjectNotBePresent(communicationHandler, by, value, cameraBy, cameraValue, enabled, timeout, interval).Execute();
            communicationHandler.SleepFor(communicationHandler.GetDelayAfterCommand());
        }

        public AltObject WaitForObjectWhichContains(By by, string value, By cameraBy = By.NAME, string cameraValue = "", bool enabled = true, double timeout = 20, double interval = 0.5)
        {
            if (communicationHandler.GetImplicitTimeout() != -1 && timeout == 20)
                timeout = communicationHandler.GetImplicitTimeout();
            var objectFound = new AltWaitForObjectWhichContains(communicationHandler, by, value, cameraBy, cameraValue, enabled, timeout, interval).Execute();
            communicationHandler.SleepFor(communicationHandler.GetDelayAfterCommand());
            return objectFound;
        }

        public List<string> GetAllScenes()
        {
            var listOfScenes = new AltGetAllScenes(communicationHandler).Execute();
            communicationHandler.SleepFor(communicationHandler.GetDelayAfterCommand());
            return listOfScenes;
        }

        public List<AltObject> GetAllCameras()
        {
            var listOfCameras = new AltGetAllCameras(communicationHandler).Execute();
            communicationHandler.SleepFor(communicationHandler.GetDelayAfterCommand());
            return listOfCameras;
        }

        public List<AltObject> GetAllActiveCameras()
        {
            var listOfCameras = new AltGetAllActiveCameras(communicationHandler).Execute();
            communicationHandler.SleepFor(communicationHandler.GetDelayAfterCommand());
            return listOfCameras;
        }

        public AltVector2 GetApplicationScreenSize()
        {
            var applicationScreenSize = new AltGetApplicationScreenSize(communicationHandler).Execute();
            return applicationScreenSize;
        }

        public AltTextureInformation GetScreenshot(AltVector2 size = default(AltVector2), int screenShotQuality = 100)
        {
            var textureInformation = new AltGetScreenshot(communicationHandler, size, screenShotQuality).Execute();
            communicationHandler.SleepFor(communicationHandler.GetDelayAfterCommand());
            return textureInformation;
        }

        public AltTextureInformation GetScreenshot(int id, AltColor color, float width, AltVector2 size = default(AltVector2), int screenShotQuality = 100)
        {
            var textureInformation = new AltGetHighlightObjectScreenshot(communicationHandler, id, color, width, size, screenShotQuality).Execute();
            communicationHandler.SleepFor(communicationHandler.GetDelayAfterCommand());
            return textureInformation;
        }

        public AltTextureInformation GetScreenshot(AltVector2 coordinates, AltColor color, float width, out AltObject selectedObject, AltVector2 size = default(AltVector2), int screenShotQuality = 100)
        {
            var textureInformation = new AltGetHighlightObjectFromCoordinatesScreenshot(communicationHandler, coordinates, color, width, size, screenShotQuality).Execute(out selectedObject);
            communicationHandler.SleepFor(communicationHandler.GetDelayAfterCommand());
            return textureInformation;
        }

        public void GetPNGScreenshot(string path)
        {
            new AltGetPNGScreenshot(communicationHandler, path).Execute();
            communicationHandler.SleepFor(communicationHandler.GetDelayAfterCommand());
        }

        /// <summary>
        /// Returns the loaded scenes and their objects, depth first: a row for each scene followed by its objects,
        /// then DontDestroyOnLoad and the UI Toolkit elements.
        /// </summary>
        /// <param name="enabled">If true, only active objects are returned. Defaults to <c>True</c>.</param>
        /// <param name="withText">If true, each row's <c>text</c> is filled with what GetText returns, or null for rows without text (scenes included). Defaults to <c>False</c>. Older SDKs ignore it and <c>text</c> stays null.</param>
        public List<AltObjectLight> GetAllLoadedScenesAndObjects(bool enabled = true, bool withText = false)
        {
            var listOfObjects = new AltGetAllLoadedScenesAndObjects(communicationHandler, enabled, withText).Execute();
            communicationHandler.SleepFor(communicationHandler.GetDelayAfterCommand());
            return listOfObjects;
        }

        /// <summary>
        /// True when the rows came from an SDK that honoured withText, that is, at least one row had a text key.
        /// False for an empty list and for SDKs older than the flag, which ignore it: then a null text means
        /// "unknown", and texts have to be read one by one with GetText.
        /// </summary>
        public static bool RowsCarryText(IEnumerable<AltObject> rows)
        {
            return rows != null && rows.Any(row => row.textSent);
        }

        /// <inheritdoc cref="RowsCarryText(IEnumerable{AltObject})"/>
        public static bool RowsCarryText(IEnumerable<AltObjectLight> rows)
        {
            return rows != null && rows.Any(row => row.textSent);
        }

        public void SetServerLogging(AltLogger logger, AltLogLevel logLevel)
        {
            new AltSetServerLogging(communicationHandler, logger, logLevel).Execute();
            communicationHandler.SleepFor(communicationHandler.GetDelayAfterCommand());
        }

        public int BeginTouch(AltVector2 screenPosition)
        {
            var touchId = new AltBeginTouch(communicationHandler, screenPosition).Execute();
            communicationHandler.SleepFor(communicationHandler.GetDelayAfterCommand());
            return touchId;
        }

        public void MoveTouch(int fingerId, AltVector2 screenPosition)
        {
            new AltMoveTouch(communicationHandler, fingerId, screenPosition).Execute();
            communicationHandler.SleepFor(communicationHandler.GetDelayAfterCommand());
        }

        public void EndTouch(int fingerId)
        {
            new AltEndTouch(communicationHandler, fingerId).Execute();
            communicationHandler.SleepFor(communicationHandler.GetDelayAfterCommand());
        }

        /// <summary>
        /// Retrieves the Unity object at given coordinates.
        /// Uses EventSystem.RaycastAll to find object. If no object is found then it uses UnityEngine.Physics.Raycast and UnityEngine.Physics2D.Raycast and returns the one closer to the camera.
        /// </summary>
        /// <param name="coordinates">The screen coordinates</param>
        /// <returns>The UI object hit by event system Raycast, null otherwise</returns>
        public AltObject FindObjectAtCoordinates(AltVector2 coordinates)
        {
            var objectFound = new AltFindObjectAtCoordinates(communicationHandler, coordinates).Execute();
            communicationHandler.SleepFor(communicationHandler.GetDelayAfterCommand());
            return objectFound;
        }

        public void AddNotificationListener<T>(NotificationType notificationType, Action<T> callback, bool overwrite)
        {
            new AddNotificationListener<T>(communicationHandler, notificationType, callback, overwrite).Execute();
        }

        public void RemoveNotificationListener(NotificationType notificationType)
        {
            new RemoveNotificationListener(communicationHandler, notificationType).Execute();
        }
    }
}
