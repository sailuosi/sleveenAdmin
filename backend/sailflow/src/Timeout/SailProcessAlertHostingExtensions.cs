using Microsoft.Extensions.DependencyInjection;
using sailflow.events;
using sailflow.hosting;
using sailflow.hooks;
using sailflow.msg.SideEffect;
using SleveenAdmin.Sailflow.Hooks;

namespace SleveenAdmin.Sailflow.Timeout;

public static class SailProcessAlertHostingExtensions
{
    const string FeatureEndNotify = "sleveen.process.alert.end-notify";

    /// <summary>办结/关闭 → 通知发起人（读 sf:processAlert）。</summary>
    public static SailClientBuilder UseProcessAlertRuntime(
        this SailClientBuilder builder,
        IServiceProvider? services = null)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.Services.AddFeature(new SailFeatureDescriptor
        {
            Name = FeatureEndNotify,
            Phase = SailFeaturePhase.PostBuild,
            Order = 199,
            PostBuild = (client, _) =>
            {
                client.addHook(
                    new SailProcessAlertEndNotifyHook(client, services),
                    BestEffortHookRegistration.Configure(
                        HookMatch.All,
                        order: 199,
                        EventFireTypeEnum.OnProcessCompleted,
                        EventFireTypeEnum.OnProcessClosed));
            }
        });
        return builder;
    }
}
