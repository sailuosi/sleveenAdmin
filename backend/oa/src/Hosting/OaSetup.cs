using Microsoft.Extensions.DependencyInjection;
using SleveenAdmin.Oa;

namespace SleveenAdmin.Oa.Hosting;

public static class OaSetup
{
    /// <summary>注册 OA 邮件域（源生成 DI）。</summary>
    public static IServiceCollection AddSleveenAdminOa(this IServiceCollection services)
    {
        services.AddSleveenAdminOaServices();
        return services;
    }
}
