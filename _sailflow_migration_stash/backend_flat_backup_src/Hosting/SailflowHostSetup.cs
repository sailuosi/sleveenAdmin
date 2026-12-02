using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using sailflow.AI.Configuration;
using sailflow.AI.Hosting;
using sailflow.AI.Service;
using sailflow.biz.Hosting;
using sailflow.biz.query;
using sailflow.data.Hosting;
using sailflow.hosting;
using sailflow.log;
using sailflow.service;
using sailflow.hub.Hosting;
using SleveenAdmin.Foundation.Data;
using SleveenAdmin.Sailflow.Assignee;
using SleveenAdmin.Sailflow.Auth;
using SleveenAdmin.Sailflow.BizMirror;
using SleveenAdmin.Sailflow.ConditionVars;
using SleveenAdmin.Sailflow.FormBiz;
using SleveenAdmin.Sailflow.Hooks;
using SleveenAdmin.Sailflow.Integration.UnifiedReport;
using SleveenAdmin.Sailflow.Operations;
using SleveenAdmin.Sailflow.Resource;
using SleveenAdmin.Sailflow.SideEffects;
using SleveenAdmin.Sailflow.Timeout;
using SleveenAdmin.Sailflow.Utility;
using mooSQL.data;

namespace SleveenAdmin.Sailflow.Hosting;

public static class SailflowHostSetup
{
    public static IServiceCollection AddSailflowHost(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.Configure<SailHostOptions>(configuration.GetSection(SailHostOptions.SectionName));
        var hostOpts = configuration.GetSection(SailHostOptions.SectionName).Get<SailHostOptions>()
                       ?? new SailHostOptions();
        if (!hostOpts.Enabled)
            return services;

        // DbPosition：Sail:Host:DbPosition 仅作覆盖读取；SailflowDefaults.DbPosition 为常量回落
        services.Configure<UnifiedReportOptions>(configuration.GetSection(UnifiedReportOptions.SectionName));
        services.AddHttpClient(nameof(UnifiedReportClient), (sp, http) =>
        {
            var opts = sp.GetRequiredService<IOptions<UnifiedReportOptions>>().Value;
            var timeoutMs = Math.Max(opts.ReadTimeoutMs, opts.ConnectTimeoutMs);
            http.Timeout = TimeSpan.FromMilliseconds(Math.Max(timeoutMs, 1000));
        });
        services.AddHttpClient(SailProcessExtraHttpTriggerHook.HttpClientName, http =>
        {
            http.Timeout = TimeSpan.FromSeconds(15);
        });
        services.AddSingleton<UnifiedReportClient>();

        // DBCash 经 AddMooSql 绑定；建表由宿主 PostBuild（SailHostSchemaInitializer）。
        services.AddSingleton(sp =>
        {
            _ = sp.GetRequiredService<DBInsCash>();
            var opts = sp.GetRequiredService<IOptions<SailHostOptions>>().Value;
            var dbPos = opts.RequireDbPosition();

            var client = SailConfigBizExtensions.CreateBuilder(configuration)
                .UseBizJson()
                .UseBizRules()
                .UseBizAction()
                .UseBizAssignees()
                .UseBizData()
                .UseDataLifecycleFromConfig(configuration)
                .UseSleveenConsoleSailLog(
                    log => log.MinimumLevel = SailLogLevel.Trace,
                    console => console.UseColors = true)
                .UseDebugConsoleHook()
                .UseEndTextLocalize()
                .UseFlowEventFileLog()
                .UseApprovalBusinessForHostFormBiz()
                .UseBizMirrorHook()
                .UseNodePolicyTimeoutStamp()
                .UseNodePolicyAutoApproveHook()
                .UseProcessExtraRuntime(sp)
                .UseProcessAlertRuntime(sp)
                .UsePortalScheduleTaskNotifier(sp)
                .UseSleveenOrgResource()
                .UseInstanceLockCleaner(o =>
                {
                    o.Period = TimeSpan.FromMinutes(5);
                    o.IdleTtl = TimeSpan.FromMinutes(15);
                })
                .ConfigureServices(s =>
                {
                    s.UseDatabase(
                        _ => DBCash.GetDBInstance(dbPos),
                        dbPos);
                    s.UseBizLocalize();
                    s.UseForm();
                    s.UseBizAI(o =>
                    {
                        o.RegisterExecutor = true;
                        o.EnsureTables = false;
                    });
                    s.AddFeature(new SailFeatureDescriptor
                    {
                        Name = "Sleveen.Sailflow.Schema",
                        Phase = SailFeaturePhase.PostBuild,
                        Order = 900,
                        DependsOn = new[] { SailFeatureNames.Database },
                        PostBuild = (c, _) => SailHostSchemaInitializer.InitDb(
                            c, seed: true, includeAi: true, registerAiExecutor: false)
                    });
                })
                .Build();

            client.UseSleveenOrgLookups(configuration);
            client.UseSleveenNodePolicyAssignee(configuration);
            client.UseSleveenPreselectAssignees(new SleveenPreselectAssigneeStore(client));
            client.UseSleveenPickedAssignees();
            client.UseSailBizConditionPrepares();

            if (client.DataLifecycleOptions?.LogSinkKind == EngineLogSinkKind.HostLogger)
                client.useHostLoggerLogSink(sp.GetRequiredService<ILoggerFactory>());

            client.useConfig(c => c.DualWriteTaskMsg = opts.DualWriteTaskMsg);

            return client;
        });

        services.AddScoped<IWorkflowService, WorkflowService>();
        services.AddScoped<WorkflowQueryService>();
        services.AddScoped<IAiModelDataService, AiModelDataService>();
        services.AddSleveenAdminSailflowServices();

        services.AddSailFormBiz();
        services.AddSailOperationHandlers();

        services.AddScoped<SailOpinionMentionNotify>();
        services.AddScoped<ISailOpinionAuthFactor, SailPasswordOpinionAuthFactor>();
        services.AddScoped<ISailOpinionAuthFactor, SailCaOpinionAuthFactor>();
        services.AddScoped<SailOpinionAuthService>();

        services.AddSingleton<SailProcessAlertNotify>();
        if (hostOpts.EnableJobs)
        {
            services.AddSailNodePolicyJobs();
            services.AddHostedService<SailProcessAlertJobWorker>();
        }

        if (hostOpts.EagerBuild)
            services.AddHostedService<SailCashWarmupHostedService>();

        var aiOpts = AiAppConfigProviderOptions.Load(configuration);
        ApiKeyCryptoHelper.Configure(aiOpts);

        return services;
    }
}
