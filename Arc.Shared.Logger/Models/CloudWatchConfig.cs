namespace Arc.Shared.Log.Models
{
    /// <summary>
    /// AWS Configuration Model
    /// </summary>
    public class AwsConfig
    {
        /// <summary>
        /// AWS Logging Configuration
        /// </summary>
        public AwsLoggingConfig Logging { get; set; }

        /// <summary>
        /// AWS Profile Name (e.g., "default")
        /// </summary>
        public string Profile { get; set; }

        /// <summary>
        /// AWS Access Key ID (optional - uses default credentials chain if not provided)
        /// </summary>
        public string AccessKeyId { get; set; }

        /// <summary>
        /// AWS Secret Access Key (optional - uses default credentials chain if not provided)
        /// </summary>
        public string SecretAccessKey { get; set; }
    }

    /// <summary>
    /// AWS Logging Configuration Model
    /// </summary>
    public class AwsLoggingConfig
    {
        /// <summary>
        /// CloudWatch Log Group Name (e.g., "/aws/EventDetectionService/dev")
        /// </summary>
        public string LogGroup { get; set; }

        /// <summary>
        /// AWS Region (e.g., "us-east-1")
        /// </summary>
        public string Region { get; set; }

        /// <summary>
        /// Enable/Disable AWS CloudWatch logging
        /// </summary>
        public bool Enabled { get; set; } = true;
    }
}
