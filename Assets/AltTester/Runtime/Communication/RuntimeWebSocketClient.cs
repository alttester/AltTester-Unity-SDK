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
using System.Diagnostics;
using System.Text;
using System.Threading;
using AltTester.AltTesterSDK.Driver.Communication;
using AltTester.AltTesterSDK.Driver.Proxy;
using AltTester.AltTesterUnitySDK.Logging;
using AltWebSocketSharp;

namespace AltTester.AltTesterUnitySDK.Communication
{
    public class RuntimeWebSocketClient : IRuntimeWebSocketClient
    {
        private static readonly NLog.Logger logger = AltTesterLogManager.Instance.GetCurrentClassLogger();

        private ClientWebSocket wsClient;

        private readonly string host;
        private readonly int port;
        private readonly string appName;
        private readonly string platform;
        private readonly string platformVersion;
        private readonly string deviceInstanceId;
        private readonly string appId;
        private readonly bool secureMode;
        public const string StartErrorMessage = "An error occurred while starting the AltTester(R) client.";
        // Each Connect() and Close() starts a new generation. A queued connect only goes ahead
        // if no Close() or newer Connect() happened during its proxy lookup.
        private readonly object connectLock = new object();
        private int connectGeneration;
        // The proxy the current connection attempt goes through, null once it opened or when there is none.
        private volatile string unconfirmedProxyUri;
        private ProxyFinder proxyFinder;
        private ProxyFinder ProxyLookup
        {
            get
            {
                if (proxyFinder == null)
                {
                    proxyFinder = new ProxyFinder();
                }
                return proxyFinder;
            }
        }

        public CommunicationHandler OnConnect { get; set; }
        public CommunicationDisconnectHandler OnDisconnect { get; set; }
        public CommunicationErrorHandler OnError { get; set; }
        public CommunicationMessageHandler OnMessage { get; set; }

        public bool IsConnected { get { return this.wsClient != null && this.wsClient.IsAlive; } }

        public WebSocketState ReadyState { get { return this.wsClient.ReadyState; } }

        private string ProxyTarget { get { return string.Format("http://{0}:{1}", host, port); } }

        public RuntimeWebSocketClient(string host, int port, string path, string appName, string platform, string platformVersion, string deviceInstanceId, string appId = null, bool secureMode = false)
        {
            this.host = host;
            this.port = port;
            this.appName = appName;
            this.platform = platform;
            this.platformVersion = platformVersion;
            this.deviceInstanceId = deviceInstanceId;
            this.appId = appId;
            this.secureMode = secureMode;

            Uri uri = Utils.CreateURI(host, port, path, appName, platform, platformVersion, deviceInstanceId, appId, secureMode: secureMode);
            wsClient = new ClientWebSocket(uri.ToString());
            if (secureMode)
            {
                wsClient.SslConfiguration.EnabledSslProtocols = System.Security.Authentication.SslProtocols.Tls12;
            }

            // To see websocket logs just uncomment the following lines
            // wsClient.Log.Level = LogLevel.Trace;
            // wsClient.Log.Output = (logData, output) =>
            // {
            //    UnityEngine.Debug.Log($"[{logData.Level}] {logData.Date.ToString("yyyy-MM-dd HH:mm:ss.ffff")} - {logData.Message}");
            // };

            // The proxy lookup runs in Connect(), on a background thread. On iOS it can
            // download a PAC file, and this constructor runs on the Unity main thread.

            wsClient.OnOpen += (sender, message) =>
            {
                unconfirmedProxyUri = null;
                if (this.OnConnect != null) this.OnConnect();
            };

            wsClient.OnClose += (sender, args) =>
            {
                // Closed before it opened: the proxy may be gone, so look it up again on the next connect.
                ProxyFinder.ForgetProxy(ProxyTarget, unconfirmedProxyUri);
                if (this.OnDisconnect != null) this.OnDisconnect(args.Code, args.Reason);
            };

            wsClient.OnError += (sender, args) =>
            {
                if (this.OnError != null) this.OnError.Invoke(args.Message, args.Exception);
            };

            wsClient.OnMessage += (sender, args) =>
            {
                if (this.OnMessage != null) this.OnMessage.Invoke(args.Data);
            };
        }

        public void Connect()
        {
            int generation;
            lock (connectLock)
            {
                generation = ++connectGeneration;
            }
            string proxyTarget = ProxyTarget;

            // Android looks up the proxy through Java (ProxySelector) and must do it on this thread:
            // on a thread-pool thread Unity can't load the app's Java classes, the call silently
            // returns no proxy, and behind a proxy (e.g. BrowserStack Local) the app can't connect.
            // The lookup only reads the system settings, so it doesn't block.
            // Checked at runtime, not with #if UNITY_ANDROID: the packaged SDK ships one precompiled
            // module for Android, iOS and desktop, built without the UNITY_ANDROID symbol.
            bool lookUpOnThisThread = UnityEngine.Application.platform == UnityEngine.RuntimePlatform.Android;
            string proxyFoundOnThisThread = lookUpOnThisThread ? ProxyLookup.GetProxy(proxyTarget, host) : null;

            // Connect on a background thread. On iOS the proxy lookup happens there too, because
            // it can download a PAC file and must never block the Unity main thread.
            ThreadPool.QueueUserWorkItem(_ =>
            {
                try
                {
                    string proxyUri = lookUpOnThisThread ? proxyFoundOnThisThread : ProxyLookup.GetProxy(proxyTarget, host);
                    // The check, SetProxy and ConnectAsync run under the same lock as Close(),
                    // so a Close() can't slip in between. ConnectAsync() returns immediately.
                    lock (connectLock)
                    {
                        if (generation != connectGeneration)
                        {
                            logger.Debug("The client was closed during the proxy lookup; not connecting.");
                            return;
                        }

                        if (proxyUri != null)
                        {
                            try
                            {
                                wsClient.SetProxy(proxyUri, null, null);
                                unconfirmedProxyUri = proxyUri;
                            }
                            catch (ArgumentException ex)
                            {
                                logger.Warn("Ignoring proxy " + proxyUri + ": " + ex.Message);
                            }
                        }

                        this.wsClient.ConnectAsync();
                    }
                }
                catch (Exception ex)
                {
                    // Connect() has already returned, so the error can't be thrown to the caller;
                    // AltDialog.onError recognises this message and restarts the client.
                    logger.Error(ex, StartErrorMessage);
                    if (this.OnError != null) this.OnError.Invoke(StartErrorMessage, ex);
                }
            });
        }

        public void Close()
        {
            lock (connectLock)
            {
                connectGeneration++;
            }
            wsClient.CloseAsync();
        }

        public void Send(string message)
        {
            send(() => this.wsClient.Send(message));
        }

        public void Send(byte[] message)
        {
            send(() => this.wsClient.Send(message));
        }

        private void send(Action sendMessage)
        {
            if (this.wsClient.ReadyState != WebSocketState.Open)
            {
                logger.Debug("Message not sent, the connection is not open.");
                return;
            }

            try
            {
                sendMessage();
            }
            catch (InvalidOperationException ex)
            {
                logger.Debug(ex.Message);
            }
        }
    }
#if UNITY_WEBGL && !UNITY_EDITOR
    public class WebGLRuntimeWebSocketClient : IRuntimeWebSocketClient
    {
        private static readonly NLog.Logger logger = AltTesterLogManager.Instance.GetCurrentClassLogger();

        private WebGLWebSocket wsClient;

        private readonly string host;
        private readonly int port;
        private readonly string appName;
        private readonly bool secureMode;

        public CommunicationHandler OnConnect { get; set; }
        public CommunicationDisconnectHandler OnDisconnect { get; set; }
        public CommunicationErrorHandler OnError { get; set; }
        public CommunicationMessageHandler OnMessage { get; set; }

        public bool IsConnected { get { return this.wsClient != null && this.wsClient.State == WebSocketState.Open; } }

        public WebSocketState ReadyState
        {
            get
            {
                return this.wsClient.State;
            }
        }

        public WebGLRuntimeWebSocketClient(string host, int port, string path, string appName, string platform, string platformVersion, string deviceInstanceId, string appId, bool secureMode = false)
        {
            this.host = host;
            this.port = port;
            this.appName = appName;
            this.secureMode = secureMode;

            Uri uri = Utils.CreateURI(host, port, path, appName, platform, platformVersion, deviceInstanceId, appId, "SDK", secureMode: secureMode);
            wsClient = new WebGLWebSocket(uri.ToString());

            wsClient.OnOpen += () =>
            {
                if (this.OnConnect != null)
                {
                    this.OnConnect.Invoke();
                }
            };

            wsClient.OnError += (string errorMsg) =>
            {
                if (this.OnError != null)
                {
                    this.OnError.Invoke(errorMsg, null);
                }
            };

            wsClient.OnClose += (int closeCode, string reason) =>
            {
                if (this.OnDisconnect != null)
                {
                    this.OnDisconnect.Invoke(closeCode, reason);
                }
            };

            wsClient.OnMessage += (byte[] message) =>
            {
                if (this.OnMessage != null)
                {
                    this.OnMessage.Invoke(Encoding.UTF8.GetString(message));
                }
            };
        }

        public void Connect()
        {
            try
            {
                this.wsClient.Connect().GetAwaiter().GetResult();
            }
            catch (Exception ex)
            {
                throw new RuntimeWebSocketClientException("An error occurred while starting the AltTester(R) client.", ex);
            }
        }

        public void Close()
        {
            try
            {
                this.wsClient.Close().GetAwaiter().GetResult();
            }
            catch (WebSocketException ex)
            {
                logger.Debug(ex.Message);
            }
        }

        public void Send(string message)
        {
            send(() => this.wsClient.SendText(message).ConfigureAwait(false).GetAwaiter().GetResult());
        }

        public void Send(byte[] message)
        {
            send(() => this.wsClient.Send(message).ConfigureAwait(false).GetAwaiter().GetResult());
        }

        private void send(Action sendMessage)
        {
            if (this.wsClient.State != WebSocketState.Open)
            {
                logger.Debug("Message not sent, the connection is not open.");
                return;
            }

            try
            {
                sendMessage();
            }
            catch (WebSocketException ex)
            {
                logger.Debug(ex.Message);
            }
        }
    }
#endif
}
