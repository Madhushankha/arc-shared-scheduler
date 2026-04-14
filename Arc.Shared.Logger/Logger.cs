using Microsoft.ApplicationInsights.AspNetCore.Extensions;
using Microsoft.AspNetCore.Http;
using Arc.Shared.Log.Enums;
using Arc.Shared.Log.LogTypes;
using System.Text;

namespace Arc.Shared.Log
{
    /// <summary>
    /// Logger Class
    /// </summary>
    public class Logger : ILogger
    {
        /// <summary>
        /// Log Request Info
        /// </summary>
        /// <param name="httpRequest"></param>
        public async Task LogRequestInfo(HttpRequest httpRequest)
        {
            var headerString = new StringBuilder();
            foreach (var header in httpRequest.Headers)
            {
                headerString.AppendLine($"{header.Key} : {header.Value}");
            }

            httpRequest.EnableBuffering();
            string requestBody;
            using (var reader = new StreamReader(httpRequest.Body, encoding: Encoding.UTF8, detectEncodingFromByteOrderMarks: false,
                bufferSize: 1024, leaveOpen: true))
            {
                requestBody = await reader.ReadToEndAsync();
                httpRequest.Body.Position = 0;
            }

            var logDic = new Dictionary<string, string>
            {
                { "url", httpRequest.GetUri().ToString() },
                { "headers", headerString.ToString() },
                { "body", requestBody }
            };
            LogDebug($"Request info : {httpRequest.GetUri()}", logDic);
        }

        /// <summary>
        /// Log Info
        /// </summary>
        /// <param name="message"></param>
        /// <param name="customProperties"></param>
        public void LogInfo(string message, Dictionary<string, string> customProperties = null)
        {
            if (InitializeLogger.LoggerType == LoggerType.Serilog)
                SeriLog.LogInfo(message, customProperties);
            else if (InitializeLogger.LoggerType == LoggerType.AzureAppInsightLog && IsInformationLogLevel(InitializeLogger.LogLevel))
                AzureAppInsightLog.LogInfo(message, customProperties);
            else if (InitializeLogger.LoggerType == LoggerType.MongoDbLog)
                MongoDbLog.LogInfo(message);
            else if (InitializeLogger.LoggerType == LoggerType.CloudWatchLog && IsInformationLogLevel(InitializeLogger.LogLevel))
                CloudWatchLog.LogInfo(message, customProperties);
        }

        /// <summary>
        /// Log Debug
        /// </summary>
        /// <param name="message"></param>
        /// <param name="customProperties"></param>
        public void LogDebug(string message, Dictionary<string, string> customProperties = null)
        {
            if (InitializeLogger.LoggerType == LoggerType.Serilog)
                SeriLog.LogDebug(message, customProperties);
            else if (InitializeLogger.LoggerType == LoggerType.AzureAppInsightLog && IsDebugLogLevel(InitializeLogger.LogLevel))
                AzureAppInsightLog.LogDebug(message, customProperties);
            else if (InitializeLogger.LoggerType == LoggerType.MongoDbLog)
                MongoDbLog.LogDebug(message);
            else if (InitializeLogger.LoggerType == LoggerType.CloudWatchLog && IsDebugLogLevel(InitializeLogger.LogLevel))
                CloudWatchLog.LogDebug(message, customProperties);
        }

        /// <summary>
        /// Log Warning
        /// </summary>
        /// <param name="message"></param>
        /// <param name="customProperties"></param>
        public void LogWarning(string message, Dictionary<string, string> customProperties = null)
        {
            if (InitializeLogger.LoggerType == LoggerType.Serilog)
                SeriLog.LogWarning(message, customProperties);
            else if (InitializeLogger.LoggerType == LoggerType.AzureAppInsightLog && IsWarningLogLevel(InitializeLogger.LogLevel))
                AzureAppInsightLog.LogWarning(message, customProperties);
            else if (InitializeLogger.LoggerType == LoggerType.MongoDbLog)
                MongoDbLog.LogWarning(message);
            else if (InitializeLogger.LoggerType == LoggerType.CloudWatchLog && IsWarningLogLevel(InitializeLogger.LogLevel))
                CloudWatchLog.LogWarning(message, customProperties);
        }

        /// <summary>
        /// Log Fatal
        /// </summary>
        /// <param name="message"></param>
        public void LogFatal(string message)
        {
            if (InitializeLogger.LoggerType == LoggerType.Serilog)
                SeriLog.LogFatal(message);
            else if (InitializeLogger.LoggerType == LoggerType.AzureAppInsightLog)
                AzureAppInsightLog.LogFatal(message);
            else if (InitializeLogger.LoggerType == LoggerType.MongoDbLog)
                MongoDbLog.LogFatal(message);
            else if (InitializeLogger.LoggerType == LoggerType.CloudWatchLog)
                CloudWatchLog.LogFatal(message);
        }

        /// <summary>
        /// Log Fatal
        /// </summary>
        /// <param name="exception"></param>
        /// <param name="message"></param>
        public void LogFatal(Exception exception, string message)
        {
            if (InitializeLogger.LoggerType == LoggerType.Serilog)
                SeriLog.LogFatal(exception, message);
            else if (InitializeLogger.LoggerType == LoggerType.AzureAppInsightLog)
                AzureAppInsightLog.LogFatal(exception, message);
            else if (InitializeLogger.LoggerType == LoggerType.MongoDbLog)
                MongoDbLog.LogFatal(exception, message);
            else if (InitializeLogger.LoggerType == LoggerType.CloudWatchLog)
                CloudWatchLog.LogFatal(exception, message);
        }

        /// <summary>
        /// Log Error
        /// </summary>
        /// <param name="message"></param>
        public void LogError(string message)
        {
            if (InitializeLogger.LoggerType == LoggerType.Serilog)
                SeriLog.LogError(message);
            else if (InitializeLogger.LoggerType == LoggerType.AzureAppInsightLog && IsErrorLogLevel(InitializeLogger.LogLevel))
                AzureAppInsightLog.LogError(message);
            else if (InitializeLogger.LoggerType == LoggerType.MongoDbLog)
                MongoDbLog.LogError(message);
            else if (InitializeLogger.LoggerType == LoggerType.CloudWatchLog && IsErrorLogLevel(InitializeLogger.LogLevel))
                CloudWatchLog.LogError(message);
        }

        /// <summary>
        /// Log Error
        /// </summary>
        /// <param name="exception"></param>
        /// <param name="message"></param>
        public void LogError(Exception exception, string message)
        {
            if (InitializeLogger.LoggerType == LoggerType.Serilog)
                SeriLog.LogError(exception, message);
            else if (InitializeLogger.LoggerType == LoggerType.AzureAppInsightLog && IsErrorLogLevel(InitializeLogger.LogLevel))
                AzureAppInsightLog.LogError(exception, message);
            else if (InitializeLogger.LoggerType == LoggerType.MongoDbLog)
                MongoDbLog.LogError(exception, message);
            else if (InitializeLogger.LoggerType == LoggerType.CloudWatchLog && IsErrorLogLevel(InitializeLogger.LogLevel))
                CloudWatchLog.LogError(exception, message);
        }

        #region Private Methods

        private static bool IsDebugLogLevel(AppInsightsLogLevel logLevel)
        {
            return logLevel is AppInsightsLogLevel.Debug;
        }

        private static bool IsInformationLogLevel(AppInsightsLogLevel logLevel)
        {
            return logLevel is AppInsightsLogLevel.Debug or
                   AppInsightsLogLevel.Information;
        }

        private static bool IsWarningLogLevel(AppInsightsLogLevel logLevel)
        {
            return logLevel is AppInsightsLogLevel.Debug or
                   AppInsightsLogLevel.Information or
                   AppInsightsLogLevel.Warning;
        }

        private static bool IsErrorLogLevel(AppInsightsLogLevel logLevel)
        {
            return logLevel != AppInsightsLogLevel.Fatal;
        }

        #endregion
    }
}
