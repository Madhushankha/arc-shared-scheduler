namespace Arc.Shared.Log.Enums
{
    /// <summary>
    /// Log Type
    /// </summary>
    public enum LoggerType
    {
        /// <summary>
        /// Serilog
        /// </summary>
        Serilog = 0,

        /// <summary>
        /// Azure App Insight Log
        /// </summary>
        AzureAppInsightLog = 1,

        /// <summary>
        /// Mongo Db Log
        /// </summary>
        MongoDbLog = 2,

        /// <summary>
        /// AWS CloudWatch Log
        /// </summary>
        CloudWatchLog = 3
    }

    /// <summary>
    /// Logger Model
    /// </summary>
    public class LoggerModel
    {
        /// <summary>
        /// Service Name
        /// </summary>
        public string ServiceName { get; set; }

        /// <summary>
        /// Logger Type
        /// </summary>
        public LoggerType LoggerType { get; set; }

        /// <summary>
        /// SeriLog Settings Json File Name
        /// </summary>
        public string SeriLogSettingsJsonFileName { get; set; }

        /// <summary>
        /// Azure App Insight Connection String
        /// </summary>
        public string AzureAppInsightConnectionString { get; set; }

        /// <summary>
        /// Mongo Db Settings Json File Name
        /// </summary>
        public string MongoDbSettingsJsonFileName { get; set; }

        /// <summary>
        /// Sampling Percentage
        /// </summary>
        public double SamplingPercentage { get; set; } = -1;
    }
}
