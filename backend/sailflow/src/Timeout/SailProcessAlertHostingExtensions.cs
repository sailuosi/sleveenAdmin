using Microsoft.Extensions.DependencyInjection;
using sailflow.biz.Hosting;
using sailflow.hosting;

namespace SleveenAdmin.Sailflow.Timeout;

public static class SailProcessAlertHostingExtensions
{
    /// <summary>
    /// 办结/关闭 → 读 <c>sf:processAlert</c> 完整办结通知（发起人/办理人/自定义 + 通道/模版），
    /// 经 <see cref="SailProcessCompletionNotify"/> 推门户。
    /// </summary>
    public static SailClientBuilder UseProcessAlertRuntime(
        this SailClientBuilder builder,
        IServiceProvider? services = null)
    {
        ArgumentNullException.ThrowIfNull(builder);
        return builder.UseProcessCompletionNotify(client =>
            new SailProcessCompletionNotify(client, services));
    }
}
