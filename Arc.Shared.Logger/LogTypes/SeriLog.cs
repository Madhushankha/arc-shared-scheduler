using Serilog.Context;

namespace Arc.Shared.Log.LogTypes
{
    /// <summary>
    /// SeriLog Class
    /// </summary>
    public class SeriLog
    {
        /// <summary>
        /// SeriLog Log Info
        /// </summary>
        /// <param name="message"></param>
        /// <param name="customProperties"></param>
        public static void LogInfo(string message, Dictionary<string, string> customProperties = null)
        {
            using (PushProperties(customProperties))
            {
                Serilog.Log.Information(message);
            }
        }

        /// <summary>
        /// SeriLog Log Debug
        /// </summary>
        /// <param name="message"></param>
        /// <param name="customProperties"></param>
        public static void LogDebug(string message, Dictionary<string, string> customProperties = null)
        {
            using (PushProperties(customProperties))
            {
                Serilog.Log.Debug(message);
            }
        }

        /// <summary>
        /// SeriLog Log Warning
        /// </summary>
        /// <param name="message"></param>
        /// <param name="customProperties"></param>
        public static void LogWarning(string message, Dictionary<string, string> customProperties = null)
        {
            using (PushProperties(customProperties))
            {
                Serilog.Log.Warning(message);
            }
        }

        /// <summary>
        /// SeriLog Log Fatal
        /// </summary>
        /// <param name="message"></param>
        public static void LogFatal(string message)
        {
            Serilog.Log.Fatal(message);
        }

        /// <summary>
        /// SeriLog Log Fatal
        /// </summary>
        /// <param name="exception"></param>
        /// <param name="message"></param>
        public static void LogFatal(Exception exception, string message)
        {
            Serilog.Log.Fatal(exception, message);
        }

        /// <summary>
        /// SeriLog Log Error
        /// </summary>
        /// <param name="message"></param>
        public static void LogError(string message)
        {
            Serilog.Log.Error(message);
        }

        /// <summary>
        /// SeriLog Log Error
        /// </summary>
        /// <param name="exception"></param>
        /// <param name="message"></param>
        public static void LogError(Exception exception, string message)
        {
            Serilog.Log.Error(exception, message);
        }

        #region Private Methods

        private static IDisposable PushProperties(Dictionary<string, string> customProperties)
        {
            if (customProperties == null || customProperties.Count == 0)
            {
                return new EmptyDisposable();
            }

            var disposables = new List<IDisposable>();
            foreach (var property in customProperties)
            {
                disposables.Add(LogContext.PushProperty(property.Key, property.Value));
            }

            return new CompositeDisposable(disposables);
        }

        private class EmptyDisposable : IDisposable
        {
            public void Dispose() { }
        }

        private class CompositeDisposable : IDisposable
        {
            private readonly List<IDisposable> _disposables;

            public CompositeDisposable(List<IDisposable> disposables)
            {
                _disposables = disposables;
            }

            public void Dispose()
            {
                foreach (var disposable in _disposables)
                {
                    disposable.Dispose();
                }
            }
        }

        #endregion
    }
}
