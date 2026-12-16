/*
    Copyright(C) 2026 Altom Consulting
*/

using System;
using System.Collections.Generic;
#if UNITY_IOS || UNITY_ANDROID
using UnityEngine;
#endif

namespace AltTester.AltTesterSDK.Driver.Proxy
{
    public class ProxyFinder : IProxyFinder
    {
        // A found proxy is reused for a while, so reconnects and the second client
        // (communication + live update) don't repeat the lookup. It is forgotten when a
        // connection through it fails to open, see ForgetProxy. "No proxy" also covers
        // a failed or timed-out lookup, so it is kept only briefly and retried soon.
        private static readonly TimeSpan ProxyFoundCacheDuration = TimeSpan.FromMinutes(5);
        private static readonly TimeSpan NoProxyCacheDuration = TimeSpan.FromSeconds(30);

        private class CacheEntry
        {
            public string ProxyUri;
            public DateTime ExpiresAt;
        }

        // One lookup at a time: when two clients start together, the second one waits
        // and then reads the cached result. On iOS the lookup can be slow, so don't call it
        // from the Unity main thread there; on Android it is fast and must run on the main thread.
        private static readonly object lookupLock = new object();
        private static readonly Dictionary<string, CacheEntry> cache = new Dictionary<string, CacheEntry>();

        internal static void ClearCache()
        {
            lock (lookupLock)
            {
                cache.Clear();
            }
        }

        /// <summary>
        /// Forgets <paramref name="failedProxyUri"/> as the proxy for <paramref name="uri"/>, so the next GetProxy looks
        /// it up again. Call it when a connection through the proxy failed to open: the proxy may have been turned off
        /// or have changed since it was found. A different proxy found in the meantime is kept.
        /// </summary>
        public static void ForgetProxy(string uri, string failedProxyUri)
        {
            lock (lookupLock)
            {
                CacheEntry entry;
                if (failedProxyUri != null && cache.TryGetValue(uri, out entry) && entry.ProxyUri == failedProxyUri)
                {
                    cache.Remove(uri);
                }
            }
        }

        public string GetProxy(string uri, string host)
        {
            lock (lookupLock)
            {
                CacheEntry entry;
                if (cache.TryGetValue(uri, out entry) && entry.ExpiresAt > DateTime.UtcNow)
                {
                    return entry.ProxyUri;
                }

                string proxyUri = FindProxy(uri, host);
                cache[uri] = new CacheEntry
                {
                    ProxyUri = proxyUri,
                    ExpiresAt = DateTime.UtcNow + (proxyUri != null ? ProxyFoundCacheDuration : NoProxyCacheDuration)
                };
                return proxyUri;
            }
        }

        private string FindProxy(string uri, string host)
        {
#if !UNITY_EDITOR && UNITY_WEBGL
            // On WebGL Proxies are detected and managed by the browser.
            return null;
#endif

            IProxyFinder Finder = null;
            string ProxyUri = null;

#if !UNITY_EDITOR && UNITY_ANDROID
            try
            {
                Debug.Log("[AltTester][ProxyFinder] Trying AndroidProxyFinder");
                Finder = new AndroidProxyFinder();
                ProxyUri = Finder.GetProxy(uri, host);
                Debug.Log("[AltTester][ProxyFinder] AndroidProxyFinder result: " + (ProxyUri != null ? "proxy found" : "no proxy"));
            }
            catch (Exception e)
            {
                Debug.LogError("[AltTester][ProxyFinder] AndroidProxyFinder threw: " + e);
            }
#endif

#if !UNITY_EDITOR && UNITY_IOS
            try
            {
                Debug.Log("[AltTester][ProxyFinder] Trying IOSProxyFinder");
                Finder = new IOSProxyFinder();
                ProxyUri = Finder.GetProxy(uri, host);
                Debug.Log("[AltTester][ProxyFinder] IOSProxyFinder result: " + (ProxyUri != null ? "proxy found" : "no proxy"));
            }
            catch (Exception e)
            {
                Debug.LogError("[AltTester][ProxyFinder] IOSProxyFinder threw: " + e);
            }
#endif

            if (ProxyUri == null)
            {
                try
                {
                    Finder = new EnvironmentProxyFinder();
                    ProxyUri = Finder.GetProxy(uri, host);
                }
                catch (Exception)
                {
                }
            }

            if (ProxyUri == null)
            {
                try
                {
                    Finder = new DotnetProxyFinder();
                    ProxyUri = Finder.GetProxy(uri, host);
                }
                catch (Exception)
                {
                }
            }

            return ProxyUri;
        }
    }
}
