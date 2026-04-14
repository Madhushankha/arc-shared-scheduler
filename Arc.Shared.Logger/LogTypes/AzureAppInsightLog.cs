using Microsoft.ApplicationInsights;
using Microsoft.ApplicationInsights.DataContracts;

namespace Arc.Shared.Log.LogTypes
{
    /// <summary>
    /// AzureAppInsightLog Class
    /// </summary>
    public class AzureAppInsightLog
    {
        internal static string ServiceName { get; set; }
        internal static TelemetryClient TelemetryClient { get; set; }

        /// <summary>
        /// AzureAppInsightLog Log Info
        /// </summary>
        /// <param name="message"></param>
        /// <param name="customProperties"></param>
        public static void LogInfo(string message, Dictionary<string, string> customProperties = null)
        {
            AzureAppInsightLog.TelemetryClient.TrackEvent($"{ServiceName} - Log Info : " + message, customProperties);
            AzureAppInsightLog.TelemetryClient.Flush();
        }

        /// <summary>
        /// AzureAppInsightLog Log Debug
        /// </summary>
        /// <param name="message"></param>
        /// <param name="customProperties"></param>
        public static void LogDebug(string message, Dictionary<string, string> customProperties = null)
        {
            AzureAppInsightLog.TelemetryClient.TrackEvent($"{ServiceName} - Log Debug: " + message, customProperties);
            AzureAppInsightLog.TelemetryClient.Flush();
        }

        /// <summary>
        /// AzureAppInsightLog Log Warning
        /// </summary>
        /// <param name="message"></param>
        /// <param name="customProperties"></param>
        public static void LogWarning(string message, Dictionary<string, string> customProperties = null)
        {
            AzureAppInsightLog.TelemetryClient.TrackTrace($"{ServiceName} - Log Warning: " + message, customProperties);
            AzureAppInsightLog.TelemetryClient.Flush();
        }

        /// <summary>
        /// AzureAppInsightLog Log Fatal
        /// </summary>
        /// <param name="message"></param>
        public static void LogFatal(string message)
        {
            AzureAppInsightLog.TelemetryClient.TrackException(
                AzureAppInsightLog.GetExceptionTelemetry(new Exception("Log Fatal: " + message), " - Log Fatal: " + message));
            AzureAppInsightLog.TelemetryClient.Flush();
        }

        /// <summary>
        /// AzureAppInsightLog Log Fatal
        /// </summary>
        /// <param name="exception"></param>
        /// <param name="message"></param>
        public static void LogFatal(Exception exception, string message)
        {
            AzureAppInsightLog.TelemetryClient.TrackException(
                AzureAppInsightLog.GetExceptionTelemetry(exception, " - Log Fatal: " + message));
            AzureAppInsightLog.TelemetryClient.Flush();
        }

        /// <summary>
        /// AzureAppInsightLog Log Error
        /// </summary>
        /// <param name="message"></param>
        public static void LogError(string message)
        {
            AzureAppInsightLog.TelemetryClient.TrackException(
                AzureAppInsightLog.GetExceptionTelemetry(new Exception("Log Error: " + message), " - Log Error: " + message));
            AzureAppInsightLog.TelemetryClient.Flush();
        }

        /// <summary>
        /// AzureAppInsightLog Log Error
        /// </summary>
        /// <param name="exception"></param>
        /// <param name="message"></param>
        public static void LogError(Exception exception, string message)
        {
            AzureAppInsightLog.TelemetryClient.TrackException(
                AzureAppInsightLog.GetExceptionTelemetry(exception, " - Log Error: " + message));
            AzureAppInsightLog.TelemetryClient.Flush();
        }

        private static ExceptionTelemetry GetExceptionTelemetry(Exception exception, string message)
        {
            return new ExceptionTelemetry(exception)
            {
                Message = $"{ServiceName}" + message
            };
        }
    }
}
