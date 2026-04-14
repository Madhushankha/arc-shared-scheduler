using Microsoft.AspNetCore.Http;

namespace Arc.Shared.Scheduler.IntegrationTests;

public class NullLogger : Arc.Shared.Log.ILogger
{
    public Task LogRequestInfo(HttpRequest httpRequest) => Task.CompletedTask;
    public void LogInfo(string message, Dictionary<string, string> customProperties = null!) { }
    public void LogDebug(string message, Dictionary<string, string> customProperties = null!) { }
    public void LogWarning(string message, Dictionary<string, string> customProperties = null!) { }
    public void LogError(string message) { }
    public void LogError(Exception exception, string message) { }
    public void LogFatal(string message) { }
    public void LogFatal(Exception exception, string message) { }
}
