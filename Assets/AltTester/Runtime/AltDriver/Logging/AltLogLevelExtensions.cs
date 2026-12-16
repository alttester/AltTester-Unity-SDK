/*
    Copyright(C) 2026 Altom Consulting
*/


namespace AltTester.AltTesterSDK.Driver.Logging
{
    using NLog;

    public static class AltLogLevelExtensions
    {
        public static LogLevel ToNLogLevel(this AltLogLevel logLevel)
        {
            return LogLevel.FromOrdinal((int)logLevel);
        }
    }
}
