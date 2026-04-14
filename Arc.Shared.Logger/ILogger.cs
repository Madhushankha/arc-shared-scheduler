using Microsoft.AspNetCore.Http;

namespace Arc.Shared.Log
{
    /// <summary>
    /// ILogger Interface
    /// </summary>
    public interface ILogger
    {
        /// <summary>
        /// Log Request Info
        /// </summary>
        /// <param name="httpRequest"></param>
        Task LogRequestInfo(HttpRequest httpRequest);

        /// <summary>
        /// Log Info
        /// </summary>
        /// <param name="message"></param>
        /// <param name="customProperties"></param>
        void LogInfo(string message, Dictionary<string, string> customProperties = null);

        /// <summary>
        /// Log Debug
        /// </summary>
        /// <param name="message"></param>
        /// <param name="customProperties"></param>
        void LogDebug(string message, Dictionary<string, string> customProperties = null);

        /// <summary>
        /// Log Warning
        /// </summary>
        /// <param name="message"></param>
        /// <param name="customProperties"></param>
        void LogWarning(string message, Dictionary<string, string> customProperties = null);

        /// <summary>
        /// Log Fatal
        /// </summary>
        /// <param name="message"></param>
        void LogFatal(string message);

        /// <summary>
        /// Log Fatal
        /// </summary>
        /// <param name="exception"></param>
        /// <param name="message"></param>
        void LogFatal(Exception exception, string message);

        /// <summary>
        /// Log Error
        /// </summary>
        /// <param name="message"></param>
        void LogError(string message);

        /// <summary>
        /// Log Error
        /// </summary>
        /// <param name="exception"></param>
        /// <param name="message"></param>
        void LogError(Exception exception, string message);
    }
}
