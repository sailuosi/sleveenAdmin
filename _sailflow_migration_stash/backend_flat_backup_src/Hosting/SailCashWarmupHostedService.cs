using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using sailflow.hosting;

namespace SleveenAdmin.Sailflow.Hosting;

/// <summary>EagerBuild=true 时在启动阶段强制解析 SailClient，触发 SailCash 构建。</summary>
public sealed class SailCashWarmupHostedService(
    IServiceProvider services,
    ILogger<SailCashWarmupHostedService> logger) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken)
    {
        try
        {
            _ = services.GetRequiredService<SailClient>();
            logger.LogInformation("SailCash EagerBuild: SailClient ready.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "SailCash EagerBuild failed.");
            throw;
        }

        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
