using Microsoft.ApplicationInsights.AspNetCore.Extensions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Arc.Shared.Log.Models;

namespace Arc.Shared.Log.Extensions
{
    /// <summary>
    /// Arc Logger Dependency
    /// </summary>
    public static class LoggerDependency
    {
        /// <summary>
        /// Add Arc logger dependency
        /// </summary>
        /// <param name="services"></param>
        public static void AddArcLogger(this IServiceCollection services)
        {
            services.AddScoped<Log.ILogger, Log.Logger>();
        }

        /// <summary>
        /// Add Arc application telemetry
        /// </summary>
        /// <param name="services"></param>
        /// <param name="configuration"></param>
        /// <exception cref="Exception"></exception>
        public static void AddArcApplicationTelemetry(this IServiceCollection services, IConfiguration configuration)
        {
            var appInsightConfiguration =
                configuration.GetSection("ApplicationInsights").Get<ApplicationTelemetryConfig>() ??
                throw new Exception("ApplicationInsights Configuration not define in appsettings.json");

            var aiOptions = new ApplicationInsightsServiceOptions();

            // Enable/Disables adaptive sampling.
            //if (appInsightConfiguration.AdaptiveSampling is not null)
            //{
            //    aiOptions.EnableAdaptiveSampling = appInsightConfiguration.AdaptiveSampling.Enable;
            //}

            // Disables QuickPulse (Live Metrics stream).
            aiOptions.EnableQuickPulseMetricStream = appInsightConfiguration.EnableQuickPulseMetricStream;

            services.AddApplicationInsightsTelemetry(aiOptions);
        }
    }
}
