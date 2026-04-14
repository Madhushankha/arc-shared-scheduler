namespace Arc.Shared.Log.Models
{
    /// <summary>
    /// Application Telemetry Config Model
    /// </summary>
    public class ApplicationTelemetryConfig
    {
        /// <summary>
        /// Connection String
        /// </summary>
        public string ConnectionString { get; set; }

        /// <summary>
        /// Enable Quick Pulse Metric Stream
        /// </summary>
        public bool EnableQuickPulseMetricStream { get; set; }

        /// <summary>
        /// Adaptive Sampling
        /// </summary>
        public AdaptiveSampling AdaptiveSampling { get; set; }
    }

    /// <summary>
    /// Adaptive Sampling Model
    /// </summary>
    public class AdaptiveSampling
    {
        /// <summary>
        /// Enable
        /// </summary>
        public bool Enable { get; set; }

        /// <summary>
        /// Sampling Percentage
        /// </summary>
        public double SamplingPercentage { get; set; }
    }
}
