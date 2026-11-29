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
using SleveenAdmin.Sailflow.BizMirror;
using SleveenAdmin.Sailflow.ConditionVars;
using SleveenAdmin.Sailflow.FormBiz;
using SleveenAdmin.Sailflow.Hooks;
using SleveenAdmin.Sailflow.Integration.UnifiedReport;
using SleveenAdmin.Sailflow.Operations;
using SleveenAdmin.Sailflow.Resource;
using SleveenAdmin.Sailflow.SideEffects;
using SleveenAdmin.Sailflow.Timeout;
using mooSQL.data;

namespace SleveenAdmin.Sailflow.Hosting;

public static class SailflowHostSetup
{
    public static IServiceCollection AddSailflowHost(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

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

        // DBCash 经 AddMooSql 绑定；建表由宿主 PostBuild（SailHostSchemaInitializer），不在 sailflow 包内。
        services.AddSingleton(sp =>
        {
            _ = sp.GetRequiredService<DBInsCash>();
            var client = SailConfigBizExtensions.CreateBuilder(configuration)
                .UseBizJson()
                .UseBizRules()
                .UseBizAction()
                .UseBizAssignees()
                .UseBizData() // sailflow.data：Table 日志 Sink + 归档扩展
                .UseDataLifecycleFromConfig(configuration) // Sail:DataLifecycle → 保留窗/冷库/日志分表
                // 运行时诊断：Trace + Sleveen DevConsole 带标题块（继承 ConsoleSailLog）
                .UseSleveenConsoleSailLog(
                    log => log.MinimumLevel = SailLogLevel.Trace,
                    console => console.UseColors = true)
                .UseDebugConsoleHook() // 开发核验：流程 Hook + 待办 Notifier → TP 风格控制台
                .UseEndTextLocalize() // Host：按 EndType 写 tk_end_text（同事务 Sync）
                .UseFlowEventFileLog() // BestEffort：流程事件 Channel → 串行写文件（可丢）
                .UseApprovalBusinessForHostFormBiz() // §H：Finish/Aborted + Completing（请假/Dynamic）
                .UseBizMirrorHook() // stub: console-only; real port later
                .UseNodePolicyTimeoutStamp() // §A：NodePolicy 超时 → DueAt
                .UseNodePolicyAutoApproveHook() // 发送成功 → 同人/空人/approveType 入队 AutoApprove
                .UseProcessExtraRuntime(sp) // ExtraJson：Title/编码/摘要/去重/HTTP
                // 立刻归档默认不挂：需要时 .UseImmediateProcessArchiveHook()（sailflow.data）
                // 旧 UseLeaveStatusHook 已由 FormBiz 生命周期 Hook 替代
                .UsePortalScheduleTaskNotifier(sp) // Reliable：UnifiedReport:Enabled 时 Outbox Drain + 待办推送
                .UseSleveenOrgResource() // 组织人员：具化 IDeptService/IResourceService → Locator
                .UseInstanceLockCleaner(o =>
                {
                    // 本机 AppInstance 执行锁空闲销户（Timer）；未 Use 则字典只增不减
                    o.Period = TimeSpan.FromMinutes(5);
                    o.IdleTtl = TimeSpan.FromMinutes(15);
                })
                .ConfigureServices(s =>
                {
                    s.UseDatabase(
                        _ => DBCash.GetDBInstance(SailflowDefaults.DbPosition),
                        SailflowDefaults.DbPosition);
                    s.UseBizLocalize();
                    // 不用引擎 UseResource（无组织人员表）；由 UseSleveenOrgResource 注入契约实现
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

            // Sync 软超时：按 FlowHookBase.TimeoutMs（默认 30s）；勿再靠放大全局掩盖锁等待

            // R3：UnitMap→Org/User；RoleGroup→VisitorBag/Duty；JobRelative→maps|访客袋；Account 身份键
            client.UseSleveenOrgLookups(configuration);
            // §A：NodePolicy 空人/同人（同人=3 → assignStartResolveType 走管道，如 deptBoss）
            client.UseSleveenNodePolicyAssignee(configuration);
            // 实例预选：IPreselectAssigneeStorage + Type=Preselect Mode Store（sf_preselect_assignee）
            client.UseSleveenPreselectAssignees();
            // Pick 自选落库：IPickedAssigneeStorage（sf_picked_assignee；须节点 persistPick=true）
            client.UseSleveenPickedAssignees();

            // 业务表单 → 网关 Conditions（原生 NextStepPrepare）
            client.UseSailBizConditionPrepares();

            // LogSinkKind=HostLogger 时转发 ILogger；Table/File 由 UseBizData PostBuild 处理
            if (client.DataLifecycleOptions?.LogSinkKind == EngineLogSinkKind.HostLogger)
                client.useHostLoggerLogSink(sp.GetRequiredService<ILoggerFactory>());

            return client;
        });

        // 引擎 / biz 跨程序集：生成器扫不到，且 I*Service 接口需手工挂
        services.AddScoped<IWorkflowService, WorkflowService>();
        services.AddScoped<WorkflowQueryService>();
        services.AddScoped<IAiModelDataService, AiModelDataService>();
        // 本程序集 [Scoped] → GeneratedDiRegistration
        services.AddSleveenAdminSailflowServices();

        services.AddSailFormBiz();
        services.AddSailOperationHandlers();
        services.AddSailNodePolicyJobs(); // §A：策略跳过代办 + 超时扫描

        var aiOpts = AiAppConfigProviderOptions.Load(configuration);
        ApiKeyCryptoHelper.Configure(aiOpts);

        return services;
    }
}
