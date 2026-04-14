using Arc.Shared.Log.LogTypes;

namespace Arc.Shared.Log
{
    /// <summary>
    /// ArcLog Class - Static convenience methods for logging
    /// </summary>
    public static class ArcLog
    {
        /// <summary>
        /// ArcLog Log Info
        /// </summary>
        /// <param name="message"></param>
        /// <param name="customProperties"></param>
        public static void LogInfo(string message, Dictionary<string, string> customProperties = null)
        {
            if (InitializeLogger.LoggerType == Enums.LoggerType.Serilog)
                SeriLog.LogInfo(message, customProperties);
            else if (InitializeLogger.LoggerType == Enums.LoggerType.AzureAppInsightLog)
                AzureAppInsightLog.LogInfo(message, customProperties);
            else if (InitializeLogger.LoggerType == Enums.LoggerType.MongoDbLog)
                MongoDbLog.LogInfo(message);
            else if (InitializeLogger.LoggerType == Enums.LoggerType.CloudWatchLog)
                CloudWatchLog.LogInfo(message, customProperties);
        }

        /// <summary>
        /// ArcLog Log Debug
        /// </summary>
        /// <param name="message"></param>
        /// <param name="customProperties"></param>
        public static void LogDebug(string message, Dictionary<string, string> customProperties = null)
        {
            if (InitializeLogger.LoggerType == Enums.LoggerType.Serilog)
                SeriLog.LogDebug(message, customProperties);
            else if (InitializeLogger.LoggerType == Enums.LoggerType.AzureAppInsightLog)
                AzureAppInsightLog.LogDebug(message, customProperties);
            else if (InitializeLogger.LoggerType == Enums.LoggerType.MongoDbLog)
                MongoDbLog.LogDebug(message);
            else if (InitializeLogger.LoggerType == Enums.LoggerType.CloudWatchLog)
                CloudWatchLog.LogDebug(message, customProperties);
        }

        /// <summary>
        /// ArcLog Log Warning
        /// </summary>
        /// <param name="message"></param>
        /// <param name="customProperties"></param>
        public static void LogWarning(string message, Dictionary<string, string> customProperties = null)
        {
            if (InitializeLogger.LoggerType == Enums.LoggerType.Serilog)
                SeriLog.LogWarning(message, customProperties);
            else if (InitializeLogger.LoggerType == Enums.LoggerType.AzureAppInsightLog)
                AzureAppInsightLog.LogWarning(message, customProperties);
            else if (InitializeLogger.LoggerType == Enums.LoggerType.MongoDbLog)
                MongoDbLog.LogWarning(message);
            else if (InitializeLogger.LoggerType == Enums.LoggerType.CloudWatchLog)
                CloudWatchLog.LogWarning(message, customProperties);
        }

        /// <summary>
        /// ArcLog Log Error
        /// </summary>
        /// <param name="message"></param>
        public static void LogError(string message)
        {
            if (InitializeLogger.LoggerType == Enums.LoggerType.Serilog)
                SeriLog.LogError(message);
            else if (InitializeLogger.LoggerType == Enums.LoggerType.AzureAppInsightLog)
                AzureAppInsightLog.LogError(message);
            else if (InitializeLogger.LoggerType == Enums.LoggerType.MongoDbLog)
                MongoDbLog.LogError(message);
            else if (InitializeLogger.LoggerType == Enums.LoggerType.CloudWatchLog)
                CloudWatchLog.LogError(message);
        }

        /// <summary>
        /// ArcLog Log Error
        /// </summary>
        /// <param name="exception"></param>
        /// <param name="message"></param>
        public static void LogError(Exception exception, string message)
        {
            if (InitializeLogger.LoggerType == Enums.LoggerType.Serilog)
                SeriLog.LogError(exception, message);
            else if (InitializeLogger.LoggerType == Enums.LoggerType.AzureAppInsightLog)
                AzureAppInsightLog.LogError(exception, message);
            else if (InitializeLogger.LoggerType == Enums.LoggerType.MongoDbLog)
                MongoDbLog.LogError(exception, message);
            else if (InitializeLogger.LoggerType == Enums.LoggerType.CloudWatchLog)
                CloudWatchLog.LogError(exception, message);
        }

        /// <summary>
        /// ArcLog Log Fatal
        /// </summary>
        /// <param name="message"></param>
        public static void LogFatal(string message)
        {
            if (InitializeLogger.LoggerType == Enums.LoggerType.Serilog)
                SeriLog.LogFatal(message);
            else if (InitializeLogger.LoggerType == Enums.LoggerType.AzureAppInsightLog)
                AzureAppInsightLog.LogFatal(message);
            else if (InitializeLogger.LoggerType == Enums.LoggerType.MongoDbLog)
                MongoDbLog.LogFatal(message);
            else if (InitializeLogger.LoggerType == Enums.LoggerType.CloudWatchLog)
                CloudWatchLog.LogFatal(message);
        }

        /// <summary>
        /// ArcLog Log Fatal
        /// </summary>
        /// <param name="exception"></param>
        /// <param name="message"></param>
        public static void LogFatal(Exception exception, string message)
        {
            if (InitializeLogger.LoggerType == Enums.LoggerType.Serilog)
                SeriLog.LogFatal(exception, message);
            else if (InitializeLogger.LoggerType == Enums.LoggerType.AzureAppInsightLog)
                AzureAppInsightLog.LogFatal(exception, message);
            else if (InitializeLogger.LoggerType == Enums.LoggerType.MongoDbLog)
                MongoDbLog.LogFatal(exception, message);
            else if (InitializeLogger.LoggerType == Enums.LoggerType.CloudWatchLog)
                CloudWatchLog.LogFatal(exception, message);
        }

        /// <summary>
        /// ArcLog Flush And Close
        /// </summary>
        public static void FlushAndClose()
        {
            if (InitializeLogger.LoggerType == Enums.LoggerType.Serilog)
                Serilog.Log.CloseAndFlush();
            else if (InitializeLogger.LoggerType == Enums.LoggerType.AzureAppInsightLog)
                AzureAppInsightLog.TelemetryClient?.Flush();
            else if (InitializeLogger.LoggerType == Enums.LoggerType.CloudWatchLog)
                CloudWatchLog.Flush();
        }

        /// <summary>
        /// ArcLog Flush And Close (Deprecated - use FlushAndClose instead)
        /// </summary>
        [Obsolete("Use FlushAndClose() instead. This method will be removed in a future version.")]
        public static void FushAndClose()
        {
            FlushAndClose();
        }
    }
}
