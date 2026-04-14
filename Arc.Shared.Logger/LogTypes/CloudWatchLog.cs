using Amazon.CloudWatchLogs;
using Amazon.CloudWatchLogs.Model;
using Newtonsoft.Json;

namespace Arc.Shared.Log.LogTypes
{
    /// <summary>
    /// CloudWatch Log Class
    /// </summary>
    public class CloudWatchLog
    {
        private static readonly object _lock = new();
        private static readonly List<InputLogEvent> _logEventBuffer = new();
        private static string _sequenceToken;

        internal static IAmazonCloudWatchLogs CloudWatchClient { get; set; }
        internal static string LogGroupName { get; set; }
        internal static string LogStreamName { get; set; }
        internal static string ServiceName { get; set; }

        /// <summary>
        /// CloudWatch Log Info
        /// </summary>
        /// <param name="message"></param>
        /// <param name="customProperties"></param>
        public static void LogInfo(string message, Dictionary<string, string> customProperties = null)
        {
            WriteLog("INFO", message, customProperties);
        }

        /// <summary>
        /// CloudWatch Log Debug
        /// </summary>
        /// <param name="message"></param>
        /// <param name="customProperties"></param>
        public static void LogDebug(string message, Dictionary<string, string> customProperties = null)
        {
            WriteLog("DEBUG", message, customProperties);
        }

        /// <summary>
        /// CloudWatch Log Warning
        /// </summary>
        /// <param name="message"></param>
        /// <param name="customProperties"></param>
        public static void LogWarning(string message, Dictionary<string, string> customProperties = null)
        {
            WriteLog("WARNING", message, customProperties);
        }

        /// <summary>
        /// CloudWatch Log Fatal
        /// </summary>
        /// <param name="message"></param>
        public static void LogFatal(string message)
        {
            WriteLog("FATAL", message, null, null);
        }

        /// <summary>
        /// CloudWatch Log Fatal
        /// </summary>
        /// <param name="exception"></param>
        /// <param name="message"></param>
        public static void LogFatal(Exception exception, string message)
        {
            WriteLog("FATAL", message, null, exception);
        }

        /// <summary>
        /// CloudWatch Log Error
        /// </summary>
        /// <param name="message"></param>
        public static void LogError(string message)
        {
            WriteLog("ERROR", message, null, null);
        }

        /// <summary>
        /// CloudWatch Log Error
        /// </summary>
        /// <param name="exception"></param>
        /// <param name="message"></param>
        public static void LogError(Exception exception, string message)
        {
            WriteLog("ERROR", message, null, exception);
        }

        /// <summary>
        /// Flush all buffered log events to CloudWatch
        /// </summary>
        public static void Flush()
        {
            FlushAsync().GetAwaiter().GetResult();
        }

        /// <summary>
        /// Flush all buffered log events to CloudWatch asynchronously
        /// </summary>
        public static async Task FlushAsync()
        {
            List<InputLogEvent> eventsToSend;

            lock (_lock)
            {
                if (_logEventBuffer.Count == 0)
                    return;

                eventsToSend = new List<InputLogEvent>(_logEventBuffer);
                _logEventBuffer.Clear();
            }

            if (CloudWatchClient == null || eventsToSend.Count == 0)
                return;

            try
            {
                var request = new PutLogEventsRequest
                {
                    LogGroupName = LogGroupName,
                    LogStreamName = LogStreamName,
                    LogEvents = eventsToSend.OrderBy(e => e.Timestamp).ToList()
                };

                if (!string.IsNullOrEmpty(_sequenceToken))
                {
                    request.SequenceToken = _sequenceToken;
                }

                var response = await CloudWatchClient.PutLogEventsAsync(request);
                _sequenceToken = response.NextSequenceToken;
            }
            catch (InvalidSequenceTokenException ex)
            {
                _sequenceToken = ex.ExpectedSequenceToken;
                await RetryFlushAsync(eventsToSend);
            }
            catch (DataAlreadyAcceptedException ex)
            {
                _sequenceToken = ex.ExpectedSequenceToken;
            }
            catch (Exception)
            {
                lock (_lock)
                {
                    _logEventBuffer.InsertRange(0, eventsToSend);
                }
            }
        }

        #region Private Methods

        private static void WriteLog(string level, string message, Dictionary<string, string> customProperties, Exception exception = null)
        {
            var logEntry = new Dictionary<string, object>
            {
                ["timestamp"] = DateTime.UtcNow.ToString("O"),
                ["level"] = level,
                ["service"] = ServiceName ?? "Unknown",
                ["message"] = message
            };

            if (customProperties != null && customProperties.Count > 0)
            {
                logEntry["properties"] = customProperties;
            }

            if (exception != null)
            {
                logEntry["exception"] = new
                {
                    type = exception.GetType().FullName,
                    message = exception.Message,
                    stackTrace = exception.StackTrace,
                    innerException = exception.InnerException?.Message
                };
            }

            var logEvent = new InputLogEvent
            {
                Timestamp = DateTime.UtcNow,
                Message = JsonConvert.SerializeObject(logEntry)
            };

            lock (_lock)
            {
                _logEventBuffer.Add(logEvent);
            }

            Flush();
        }

        private static async Task RetryFlushAsync(List<InputLogEvent> events)
        {
            try
            {
                var request = new PutLogEventsRequest
                {
                    LogGroupName = LogGroupName,
                    LogStreamName = LogStreamName,
                    LogEvents = events.OrderBy(e => e.Timestamp).ToList(),
                    SequenceToken = _sequenceToken
                };

                var response = await CloudWatchClient.PutLogEventsAsync(request);
                _sequenceToken = response.NextSequenceToken;
            }
            catch (Exception)
            {
                lock (_lock)
                {
                    _logEventBuffer.InsertRange(0, events);
                }
            }
        }

        #endregion
    }
}
