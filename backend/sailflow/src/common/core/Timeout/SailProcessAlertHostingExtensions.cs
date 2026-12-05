using Microsoft.Extensions.DependencyInjection;
using sailflow.biz.Hosting;
using sailflow.hosting;
using sailflow.hooks;
using SleveenAdmin.Sailflow.Hooks;

namespace SleveenAdmin.Sailflow.Timeout;

public static class SailProcessAlertHostingExtensions
{
    const string FeatureGlobalLimit = "sleveen.process.alert.global-limit";

    /// <summary>
    /// 全局时限 DueAt（创建 Hook）+ 办结/关闭完整通知（经 <see cref="SailProcessCompletionNotify"/>）。
    /// </summary>
    public static SailClientBuilder UseProcessAlertRuntime(
        this SailClientBuilder builder,
        IServiceProvider? services = null)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.Services.AddFeature(new SailFeatureDescriptor
        {
            Name = FeatureGlobalLimit,
            Phase = SailFeaturePhase.PostBuild,
            Order = 189,
            PostBuild = (client, _) =>
            {
                client.addProcessInstanceCreateHook(new SailProcessAlertGlobalLimitCreateHook(client));
            }
        });

        return builder.UseProcessCompletionNotify(client =>
            new SailProcessCompletionNotify(client, services));
    }
}
