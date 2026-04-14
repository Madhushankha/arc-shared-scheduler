using System.Runtime.Serialization;

namespace Arc.Shared.Log.Enums
{
    /// <summary>
    /// Application Insights Log Level
    /// </summary>
    public enum AppInsightsLogLevel
    {
        /// <summary>
        /// Debug Log Level
        /// </summary>
        [EnumMember(Value = "Debug")]
        Debug = 0,

        /// <summary>
        /// Information Log Level
        /// </summary>
        [EnumMember(Value = "Information")]
        Information = 1,

        /// <summary>
        /// Warning Log Level
        /// </summary>
        [EnumMember(Value = "Warning")]
        Warning = 2,

        /// <summary>
        /// Error Log Level
        /// </summary>
        [EnumMember(Value = "Error")]
        Error = 3,

        /// <summary>
        /// Fatal Log Level
        /// </summary>
        [EnumMember(Value = "Fatal")]
        Fatal = 4
    }
}
