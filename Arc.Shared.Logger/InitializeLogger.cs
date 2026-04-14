using Amazon;
using Amazon.CloudWatchLogs;
using Amazon.CloudWatchLogs.Model;
using Amazon.Runtime;
using Microsoft.ApplicationInsights;
using Microsoft.ApplicationInsights.AspNetCore.Extensions;
using Microsoft.ApplicationInsights.Extensibility;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Azure.Functions.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Arc.Shared.Log.Enums;
using Arc.Shared.Log.LogTypes;
using Arc.Shared.Log.Models;
using Serilog;
using System.Text;

namespace Arc.Shared.Log
{
    /// <summary>
    /// Initialize Logger
    /// </summary>
    public static class InitializeLogger
    {
        private static LoggerType _loggerType;
        private static AppInsightsLogLevel _logLevel = AppInsightsLogLevel.Information;

        /// <summary>
        /// Logger Type
        /// </summary>
        public static LoggerType LoggerType
        {
            get
            {
                return _loggerType;
            }
        }

        /// <summary>
        /// Log Level
        /// </summary>
        public static AppInsightsLogLevel LogLevel
        {
            get
            {
                return _logLevel;
            }
        }


        /// <summary>
        /// Init Method
        /// </summary>
        public static void Init(LoggerModel loggerModel, IConfiguration configuration = null)
        {
            loggerModel ??= new LoggerModel
            {
                LoggerType = LoggerType.Serilog
            };
            _loggerType = loggerModel.LoggerType;

            if (loggerModel.LoggerType == LoggerType.Serilog)
            {
                //Read Configuration from appSettings
                var config = new ConfigurationBuilder()
                    .AddJsonFile(loggerModel.SeriLogSettingsJsonFileName)
                    .Build();

                //Initialize Logger
                Serilog.Log.Logger = new LoggerConfiguration()
                        .ReadFrom.Configuration(config)
                        .CreateLogger();

                ArcLog.LogInfo("Logging started");
            }
            else if (loggerModel.LoggerType == LoggerType.AzureAppInsightLog)
            {
                //Read Configuration from appSettings
                configuration ??= new ConfigurationBuilder()
                        .AddJsonFile("appsettings.json", optional: true, reloadOnChange: true)
                        .AddEnvironmentVariables()
                        .Build();

                var connectionString = loggerModel.AzureAppInsightConnectionString ??
                    configuration.GetValue<string>("ApplicationInsights:ConnectionString");

                var logLevelConfig = configuration.GetValue<string>("ApplicationInsights:LogLevel");
                _logLevel = Enum.TryParse(logLevelConfig, out AppInsightsLogLevel logLevel) ?
                    logLevel : AppInsightsLogLevel.Information;

                AddApplicationInsightsTelemetry(loggerModel, connectionString);
            }
            else if (loggerModel.LoggerType == LoggerType.MongoDbLog)
            {
            }
            else if (loggerModel.LoggerType == LoggerType.CloudWatchLog)
            {
                //Read Configuration from appSettings
                configuration ??= new ConfigurationBuilder()
                        .AddJsonFile("appsettings.json", optional: true, reloadOnChange: true)
                        .AddEnvironmentVariables()
                        .Build();

                var awsConfig = configuration.GetSection("AWS").Get<AwsConfig>();

                // Check if AWS logging is enabled
                if (awsConfig?.Logging?.Enabled != true)
                {
                    return; // Skip CloudWatch if disabled
                }

                var logGroupName = awsConfig.Logging.LogGroup;
                var region = awsConfig.Logging.Region;
                var accessKeyId = awsConfig.AccessKeyId;
                var secretAccessKey = awsConfig.SecretAccessKey;

                // Auto-generate log stream name from ServiceName + timestamp
                var logStreamName = $"{loggerModel.ServiceName}-{DateTime.UtcNow:yyyy-MM-dd}";

                // Read log level from Logging section
                var logLevelConfig = configuration.GetValue<string>("Logging:LogLevel:Default");
                _logLevel = Enum.TryParse(logLevelConfig, out AppInsightsLogLevel logLevel) ?
                    logLevel : AppInsightsLogLevel.Information;

                AddCloudWatchTelemetry(loggerModel.ServiceName, logGroupName, logStreamName, region, accessKeyId, secretAccessKey);
            }
        }

        /// <summary>
        /// Init Function Method
        /// </summary>
        public static void InitFunction(this IFunctionsHostBuilder funBuilder, LoggerModel loggerModel, IConfiguration configuration = null)
        {
            loggerModel ??= new LoggerModel
            {
                LoggerType = LoggerType.Serilog
            };

            _loggerType = loggerModel.LoggerType;

            if (loggerModel.LoggerType == LoggerType.AzureAppInsightLog)
            {
                //Read Configuration from appSettings
                configuration ??= new ConfigurationBuilder()
                        .AddJsonFile("appsettings.json", optional: true, reloadOnChange: true)
                        .AddEnvironmentVariables()
                        .Build();

                string connectionString = loggerModel.AzureAppInsightConnectionString ??
                    configuration.GetValue<string>("ApplicationInsights:ConnectionString");

                var logLevelConfig = configuration.GetValue<string>("ApplicationInsights:LogLevel");
                _logLevel = Enum.TryParse(logLevelConfig, out AppInsightsLogLevel logLevel) ?
                    logLevel : AppInsightsLogLevel.Information;


                AddApplicationInsightsTelemetry(loggerModel, connectionString);
                funBuilder.Services.AddApplicationInsightsTelemetry();
            }
            else if (loggerModel.LoggerType == LoggerType.CloudWatchLog)
            {
                //Read Configuration from appSettings
                configuration ??= new ConfigurationBuilder()
                        .AddJsonFile("appsettings.json", optional: true, reloadOnChange: true)
                        .AddEnvironmentVariables()
                        .Build();

                var awsConfig = configuration.GetSection("AWS").Get<AwsConfig>();

                // Check if AWS logging is enabled
                if (awsConfig?.Logging?.Enabled != true)
                {
                    return; // Skip CloudWatch if disabled
                }

                var logGroupName = awsConfig.Logging.LogGroup;
                var region = awsConfig.Logging.Region;
                var accessKeyId = awsConfig.AccessKeyId;
                var secretAccessKey = awsConfig.SecretAccessKey;

                // Auto-generate log stream name from ServiceName + timestamp
                var logStreamName = $"{loggerModel.ServiceName}-{DateTime.UtcNow:yyyy-MM-dd}";

                // Read log level from Logging section
                var logLevelConfig = configuration.GetValue<string>("Logging:LogLevel:Default");
                _logLevel = Enum.TryParse(logLevelConfig, out AppInsightsLogLevel logLevel) ?
                    logLevel : AppInsightsLogLevel.Information;

                AddCloudWatchTelemetry(loggerModel.ServiceName, logGroupName, logStreamName, region, accessKeyId, secretAccessKey);
            }
        }

        /// <summary>
        /// Use Log Request Info Method
        /// </summary>
        public static void UseLogRequestInfo(this IApplicationBuilder app, ILogger logger)
        {
            app.Use(async (context, next) =>
            {
                var headerString = new StringBuilder();
                foreach (var header in context.Request.Headers)
                {
                    headerString.AppendLine($"{header.Key} : {header.Value}");
                }

                context.Request.EnableBuffering();
                string requestBody;
                using (var reader = new StreamReader(context.Request.Body, encoding: Encoding.UTF8, detectEncodingFromByteOrderMarks: false,
                    bufferSize: 1024, leaveOpen: true))
                {
                    requestBody = await reader.ReadToEndAsync();
                    context.Request.Body.Position = 0;
                }

                var logDic = new Dictionary<string, string>
                {
                    { "url", context.Request.GetUri().ToString() },
                    { "headers", headerString.ToString() },
                    { "body", requestBody }
                };
                logger.LogDebug($"Request info : {context.Request.GetUri()}", logDic);

                await next.Invoke();
            });
        }

        #region Private Methods

        private static void AddApplicationInsightsTelemetry(LoggerModel loggerModel, string connectionString)
        {
            var telemetryConfiguration = TelemetryConfiguration.CreateDefault();
            if (!string.IsNullOrWhiteSpace(connectionString))
            {
                telemetryConfiguration.ConnectionString = connectionString;
            }

            if (loggerModel.SamplingPercentage != -1)
            {
                var builder = telemetryConfiguration.DefaultTelemetrySink.TelemetryProcessorChainBuilder;
                builder.UseSampling(loggerModel.SamplingPercentage);
                builder.Build();
            }

            AzureAppInsightLog.TelemetryClient = new TelemetryClient(telemetryConfiguration);
            AzureAppInsightLog.ServiceName = loggerModel.ServiceName;

            ArcLog.LogInfo("Logging started");
            ArcLog.FlushAndClose();
        }

        private static void AddCloudWatchTelemetry(
            string serviceName,
            string logGroupName,
            string logStreamName,
            string region,
            string accessKeyId,
            string secretAccessKey)
        {
            IAmazonCloudWatchLogs cloudWatchClient;

            // Create CloudWatch client with explicit credentials or default credentials chain
            if (!string.IsNullOrWhiteSpace(accessKeyId) &&
                !string.IsNullOrWhiteSpace(secretAccessKey))
            {
                var credentials = new BasicAWSCredentials(accessKeyId, secretAccessKey);

                var regionEndpoint = !string.IsNullOrWhiteSpace(region)
                    ? RegionEndpoint.GetBySystemName(region)
                    : RegionEndpoint.USEast1;

                cloudWatchClient = new AmazonCloudWatchLogsClient(credentials, regionEndpoint);
            }
            else
            {
                var regionEndpoint = !string.IsNullOrWhiteSpace(region)
                    ? RegionEndpoint.GetBySystemName(region)
                    : RegionEndpoint.USEast1;

                cloudWatchClient = new AmazonCloudWatchLogsClient(regionEndpoint);
            }

            // Ensure log group exists
            EnsureLogGroupExistsAsync(cloudWatchClient, logGroupName).GetAwaiter().GetResult();

            // Ensure log stream exists
            EnsureLogStreamExistsAsync(cloudWatchClient, logGroupName, logStreamName).GetAwaiter().GetResult();

            // Set static properties
            CloudWatchLog.CloudWatchClient = cloudWatchClient;
            CloudWatchLog.LogGroupName = logGroupName;
            CloudWatchLog.LogStreamName = logStreamName;
            CloudWatchLog.ServiceName = serviceName;

            ArcLog.LogInfo("Logging started");
            ArcLog.FlushAndClose();
        }

        private static async Task EnsureLogGroupExistsAsync(IAmazonCloudWatchLogs client, string logGroupName)
        {
            try
            {
                await client.CreateLogGroupAsync(new CreateLogGroupRequest
                {
                    LogGroupName = logGroupName
                });
            }
            catch (ResourceAlreadyExistsException)
            {
                // Log group already exists, which is fine
            }
        }

        private static async Task EnsureLogStreamExistsAsync(IAmazonCloudWatchLogs client, string logGroupName, string logStreamName)
        {
            try
            {
                await client.CreateLogStreamAsync(new CreateLogStreamRequest
                {
                    LogGroupName = logGroupName,
                    LogStreamName = logStreamName
                });
            }
            catch (ResourceAlreadyExistsException)
            {
                // Log stream already exists, which is fine
            }
        }

        #endregion
    }
}
