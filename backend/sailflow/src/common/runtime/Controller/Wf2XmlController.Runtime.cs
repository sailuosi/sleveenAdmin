using System.Linq;
using SleveenAdmin.Foundation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using mooSQL.data;
using sailflow.biz.query;
using sailflow.data;
using sailflow.utils;
using sailflow.biz.Command;
using sailflow.result;
using sailflow.hub.Form;
using sailflow.xml;
using sailflow.hooks;
using SleveenAdmin.Sailflow.Assignee;
using SleveenAdmin.Sailflow.Dto;
using SleveenAdmin.Sailflow.Entity;
using SleveenAdmin.Sailflow.Hosting;
using SleveenAdmin.Sailflow.Hooks;
using SleveenAdmin.Sailflow.Operations;
using SleveenAdmin.Sailflow.Service;
using SleveenAdmin.Sailflow.Utility;

namespace SleveenAdmin.Sailflow.Controller;

/// <summary>任务 2 T2-4：运行态流转 + 设计器查询（契约对齐 sfdapi Wf2Xml 执行区）。</summary>
public partial class Wf2XmlController
{
    /// <summary>POST api/Wf2Xml/StartProcess</summary>
    [HttpPost]
    public async Task<ResponseResult> StartProcess([FromBody] SailFlowCommandRequest request)
    {
        try
        {
            var context = MapTaskRunner(request, ensureInstanceIds: false);
            var exec = await _workflowService.StartProcessAsync(context, HttpContext.RequestAborted);
            PersistContextConditions(context, exec);
            // 预选办理人：独立 api/WfPreselect，由发起页组件在 Start 成功后写入
            return FromExecuted(exec);
        }
        catch (Exception ex)
        {
            return ResponseResult.Error(ex.Message);
        }
    }

    /// <summary>POST api/Wf2Xml/RunProcess</summary>
    [HttpPost]
    public async Task<ResponseResult> RunProcess([FromBody] SailFlowCommandRequest request)
    {
        try
        {
            var context = MapTaskRunner(request);
            var exec = await _workflowService.RunProcessAsync(context, HttpContext.RequestAborted);
            PersistContextConditions(context, exec);
            return FromExecuted(exec);
        }
        catch (Exception ex)
        {
            return ResponseResult.Error(ex.Message);
        }
    }

    /// <summary>POST api/Wf2Xml/SignForwardProcess</summary>
    [HttpPost]
    public async Task<ResponseResult> SignForwardProcess([FromBody] SailFlowCommandRequest request)
    {
        try
        {
            var context = MapTaskRunner(request);
            return FromExecuted(await _workflowService.SignForwardProcessAsync(context, HttpContext.RequestAborted));
        }
        catch (Exception ex)
        {
            return ResponseResult.Error(ex.Message);
        }
    }

    /// <summary>POST api/Wf2Xml/TransferProcess · 转办（本节点交人，不流转）</summary>
    [HttpPost]
    public async Task<ResponseResult> TransferProcess([FromBody] SailFlowCommandRequest request)
    {
        try
        {
            var context = MapTaskRunner(request);
            return FromExecuted(await _workflowService.TransferProcessAsync(context, HttpContext.RequestAborted));
        }
        catch (Exception ex)
        {
            return ResponseResult.Error(ex.Message);
        }
    }

    /// <summary>POST api/Wf2Xml/DelegateProcess · 委派（办完自动回转原人）</summary>
    [HttpPost]
    public async Task<ResponseResult> DelegateProcess([FromBody] SailFlowCommandRequest request)
    {
        try
        {
            var context = MapTaskRunner(request);
            return FromExecuted(await _workflowService.DelegateProcessAsync(context, HttpContext.RequestAborted));
        }
        catch (Exception ex)
        {
            return ResponseResult.Error(ex.Message);
        }
    }

    /// <summary>POST api/Wf2Xml/RemoveAssigneeProcess · 减签</summary>
    [HttpPost]
    public async Task<ResponseResult> RemoveAssigneeProcess([FromBody] SailFlowCommandRequest request)
    {
        try
        {
            var context = MapTaskRunner(request);
            return FromExecuted(await _workflowService.RemoveAssigneeProcessAsync(context, HttpContext.RequestAborted));
        }
        catch (Exception ex)
        {
            return ResponseResult.Error(ex.Message);
        }
    }

    /// <summary>POST api/Wf2Xml/ChangeAssigneeProcess · 改派（新全集）</summary>
    [HttpPost]
    public async Task<ResponseResult> ChangeAssigneeProcess([FromBody] SailFlowCommandRequest request)
    {
        try
        {
            var context = MapTaskRunner(request);
            return FromExecuted(await _workflowService.ChangeAssigneeProcessAsync(context, HttpContext.RequestAborted));
        }
        catch (Exception ex)
        {
            return ResponseResult.Error(ex.Message);
        }
    }

    /// <summary>POST api/Wf2Xml/AddAssigneeProcess · 加人（扁节点增量）</summary>
    [HttpPost]
    public async Task<ResponseResult> AddAssigneeProcess([FromBody] SailFlowCommandRequest request)
    {
        try
        {
            var context = MapTaskRunner(request);
            return FromExecuted(await _workflowService.AddAssigneeProcessAsync(context, HttpContext.RequestAborted));
        }
        catch (Exception ex)
        {
            return ResponseResult.Error(ex.Message);
        }
    }

    /// <summary>POST api/Wf2Xml/AddAssistProcess · 协办（扁节点追加协办席）</summary>
    [HttpPost]
    public async Task<ResponseResult> AddAssistProcess([FromBody] SailFlowCommandRequest request)
    {
        try
        {
            var context = MapTaskRunner(request);
            return FromExecuted(await _workflowService.AddAssistProcessAsync(context, HttpContext.RequestAborted));
        }
        catch (Exception ex)
        {
            return ResponseResult.Error(ex.Message);
        }
    }

    /// <summary>POST api/Wf2Xml/AddInformProcess · 知会（扁节点追加知会席）</summary>
    [HttpPost]
    public async Task<ResponseResult> AddInformProcess([FromBody] SailFlowCommandRequest request)
    {
        try
        {
            var context = MapTaskRunner(request);
            return FromExecuted(await _workflowService.AddInformProcessAsync(context, HttpContext.RequestAborted));
        }
        catch (Exception ex)
        {
            return ResponseResult.Error(ex.Message);
        }
    }

    /// <summary>POST api/Wf2Xml/UrgeProcess · 催办</summary>
    [HttpPost]
    public async Task<ResponseResult> UrgeProcess([FromBody] SailFlowCommandRequest request)
    {
        try
        {
            var context = MapTaskRunner(request);
            return FromExecuted(await _workflowService.UrgeProcessAsync(context, HttpContext.RequestAborted));
        }
        catch (Exception ex)
        {
            return ResponseResult.Error(ex.Message);
        }
    }

    /// <summary>POST api/Wf2Xml/ButtonsOperation · 统一办理（码表 Id → Handler）</summary>
    [HttpPost]
    public async Task<ResponseResult> ButtonsOperation([FromBody] SailButtonsOperationRequest req)
    {
        try
        {
            if (req == null || string.IsNullOrWhiteSpace(req.ButtonId))
                return ResponseResult.Error("ButtonId is required.");
            if (req.Context == null)
                return ResponseResult.Error("context is required.");

            var context = MapTaskRunner(req.Context);
            var sendMentions = NormalizeMentions(req.Mentions);
            if (sendMentions.Count > 0)
            {
                context.Conditions ??= new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                context.Conditions[TrackContextKeys.Mentions] =
                    System.Text.Json.JsonSerializer.Serialize(sendMentions);
            }
            var result = await _operationDispatcher.ExecuteAsync(new SailOperationContext
            {
                ButtonId = req.ButtonId.Trim(),
                Context = context
            });
            PersistContextConditions(context, result);
            if (result.Status == WfExecutedStatus.Success)
            {
                var wallTrackId = TryBindSendOpinionAttaches(req, context);
                if (sendMentions.Count > 0)
                {
                    _opinionMention.Notify(
                        sendMentions,
                        context.UserId,
                        context.UserName,
                        context.ProcessInstanceId,
                        trackId: wallTrackId,
                        msgPreview: context.Conditions != null
                            && context.Conditions.TryGetValue(TrackContextKeys.Comment, out var cmt)
                            ? cmt
                            : null);
                }
            }
            return FromExecuted(result);
        }
        catch (Exception ex)
        {
            return ResponseResult.Error(ex.Message);
        }
    }

    /// <summary>GET api/Wf2Xml/ProbeOperationHandlers · 码表 Id × 是否已挂 Handler</summary>
    [HttpGet]
    public ResponseResult ProbeOperationHandlers()
    {
        try
        {
            var ids = SailButtonsCatalog.Defaults.Select(d => d.Id).ToList();
            var result = ResponseResult.Success("ok");
            result.ExtraData = _operationDispatcher.Probe(ids);
            return result;
        }
        catch (Exception ex)
        {
            return ResponseResult.Error(ex.Message);
        }
    }

    /// <summary>GET api/Wf2Xml/ProbeInstalledFeatures · SailClient Build 已装 UseXxx 能力名</summary>
    [HttpGet]
    public ResponseResult ProbeInstalledFeatures()
    {
        try
        {
            var result = ResponseResult.Success("ok");
            result.ExtraData = _sail.InstalledFeatures
                .Select(f => new
                {
                    f.Name,
                    Phase = f.Phase.ToString(),
                    f.Order,
                    DependsOn = f.DependsOn,
                })
                .ToList();
            return result;
        }
        catch (Exception ex)
        {
            return ResponseResult.Error(ex.Message);
        }
    }

    /// <summary>POST api/Wf2Xml/JumpProcess</summary>
    [HttpPost]
    public async Task<ResponseResult> JumpProcess([FromBody] SailFlowCommandRequest request)
    {
        try
        {
            var context = MapTaskRunner(request);
            return FromExecuted(await _workflowService.JumpProcessAsync(context, cancellationToken: HttpContext.RequestAborted));
        }
        catch (Exception ex)
        {
            return ResponseResult.Error(ex.Message);
        }
    }

    /// <summary>POST api/Wf2Xml/ReviseProcess</summary>
    [HttpPost]
    public async Task<ResponseResult> ReviseProcess([FromBody] SailFlowCommandRequest request)
    {
        try
        {
            var context = MapTaskRunner(request);
            return FromExecuted(await _workflowService.ReviseProcessAsync(context, HttpContext.RequestAborted));
        }
        catch (Exception ex)
        {
            return ResponseResult.Error(ex.Message);
        }
    }

    /// <summary>POST api/Wf2Xml/SendBackProcess</summary>
    [HttpPost]
    public async Task<ResponseResult> SendBackProcess([FromBody] SailFlowCommandRequest request)
    {
        try
        {
            var context = MapTaskRunner(request);
            return FromExecuted(await _workflowService.SendBackProcessAsync(context, HttpContext.RequestAborted));
        }
        catch (Exception ex)
        {
            return ResponseResult.Error(ex.Message);
        }
    }

    /// <summary>POST api/Wf2Xml/WithdrawProcess</summary>
    [HttpPost]
    public async Task<ResponseResult> WithdrawProcess([FromBody] SailFlowCommandRequest request)
    {
        try
        {
            var context = MapTaskRunner(request);
            var gated = SailExtraOperationGate.TryReject("Withdraw", context, _workflowService, _processExtra);
            if (gated != null)
                return FromExecuted(gated);
            return FromExecuted(await _workflowService.WithdrawProcessAsync(context, HttpContext.RequestAborted));
        }
        catch (Exception ex)
        {
            return ResponseResult.Error(ex.Message);
        }
    }

    /// <summary>
    /// POST api/Wf2Xml/VerifyOpinionAuth · 批示身份验证（Host 可插拔因子，默认 Password）。
    /// </summary>
    [HttpPost]
    public async Task<ResponseResult> VerifyOpinionAuth([FromBody] VerifyOpinionAuthRequest? req)
    {
        try
        {
            var credential = req?.Credential ?? req?.Password;
            var (ok, error) = await _opinionAuth.VerifyAsync(
                User,
                req?.Factor,
                credential,
                HttpContext.RequestAborted);
            if (!ok)
                return ResponseResult.Error(error ?? "鉴权失败");

            var result = ResponseResult.Success("ok");
            result.ExtraData = new
            {
                AuthVerified = true,
                Factor = string.IsNullOrWhiteSpace(req?.Factor) ? "Password" : req!.Factor!.Trim(),
                Factors = _opinionAuth.ListFactors()
            };
            return result;
        }
        catch (UnauthorizedAccessException)
        {
            return ResponseResult.Error("未登录");
        }
        catch (Exception ex)
        {
            return ResponseResult.Error(ex.Message);
        }
    }

    /// <summary>GET api/Wf2Xml/ListOpinionAuthFactors · 批示鉴权因子清单。</summary>
    [HttpGet]
    public ResponseResult ListOpinionAuthFactors()
    {
        var result = ResponseResult.Success("ok");
        result.ExtraData = _opinionAuth.ListFactors();
        return result;
    }

    /// <summary>
    /// POST api/Wf2Xml/WriteOpinion · 直写纯批示（TrackKind=Opinion，不推进流程）。
    /// GroupKey 缺省取节点 opinionPolicy；须 ∈ 流程字典；须挂 ActivityInstanceId。
    /// </summary>
    [HttpPost]
    public ResponseResult WriteOpinion([FromBody] WriteOpinionRequest? req)
    {
        try
        {
            if (req == null)
                return ResponseResult.Error("请求体不能为空");

            SailAuthIdentity.BindCreator(User, out var userId, out var userName);
            var context = new FlowCommandContext { UserId = userId, UserName = userName };

            string? activityInstanceId = req.ActivityInstanceId?.Trim();
            string? processInstanceId = req.ProcessInstanceId?.Trim();
            string? taskId = req.TaskId?.Trim();

            if (!string.IsNullOrWhiteSpace(taskId))
            {
                var tv = _workflowService.GetTaskView(taskId);
                if (tv == null)
                    return ResponseResult.Error("任务不存在");
                if (!string.Equals(tv.SignId, context.UserId, StringComparison.OrdinalIgnoreCase)
                    && !string.Equals(tv.ProxySignId, context.UserId, StringComparison.OrdinalIgnoreCase)
                    && !string.Equals(tv.EndedUserId, context.UserId, StringComparison.OrdinalIgnoreCase))
                    return ResponseResult.Error("无权在该任务上写批示");
                activityInstanceId = string.IsNullOrWhiteSpace(activityInstanceId)
                    ? tv.ActivityInstanceId
                    : activityInstanceId;
                processInstanceId = string.IsNullOrWhiteSpace(processInstanceId)
                    ? tv.ProcessInstanceId
                    : processInstanceId;
                context.TaskId = taskId;
                context.ProcessId = tv.ProcessId;
                context.Version = string.IsNullOrWhiteSpace(tv.Version) ? "1" : tv.Version;
                context.BizChannel = tv.BizChannel;
                context.BizPK = tv.BizPK;
            }

            if (string.IsNullOrWhiteSpace(activityInstanceId))
                return ResponseResult.Error("ActivityInstanceId 必填");

            var ai = _workflowService.GetActivityInstance(activityInstanceId);
            if (ai == null)
                return ResponseResult.Error("活动实例不存在");
            processInstanceId = string.IsNullOrWhiteSpace(processInstanceId)
                ? ai.ProcessInstanceId
                : processInstanceId;
            if (string.IsNullOrWhiteSpace(processInstanceId)
                || !string.Equals(ai.ProcessInstanceId, processInstanceId, StringComparison.OrdinalIgnoreCase))
                return ResponseResult.Error("活动实例与流程实例不匹配");

            var pi = _workflowService.GetProcessInstance(processInstanceId);
            if (pi == null)
                return ResponseResult.Error("流程实例不存在");

            // 无 TaskId 时：须为发起人或该实例任一办理人
            if (string.IsNullOrWhiteSpace(taskId))
            {
                var uid = context.UserId ?? "";
                var isStarter = string.Equals(pi.CreatedUserId, uid, StringComparison.OrdinalIgnoreCase);
                var involved = false;
                if (!isStarter)
                {
                    try
                    {
                        var clip = _sail.UseRunSQL().useClip();
                        clip.from<TaskEntity>(out var t)
                            .where(() => t.ProcessInstanceId, processInstanceId)
                            .sinkOR()
                            .where(() => t.SignId, uid)
                            .where(() => t.EndedUserId, uid)
                            .rise()
                            .top(1);
                        var rows = clip.select(t).queryList();
                        involved = rows != null && rows.Any();
                    }
                    catch
                    {
                        involved = false;
                    }
                }
                if (!isStarter && !involved)
                    return ResponseResult.Error("无权在该实例上写批示");
            }

            context.ProcessId ??= pi.ProcessId;
            context.Version ??= string.IsNullOrWhiteSpace(pi.Version) ? "1" : pi.Version;
            context.BizChannel ??= pi.BizChannel;
            context.BizPK ??= pi.BizPK;
            context.ActivityInstanceId = ai.ActivityInstanceId;
            context.ProcessInstanceId = pi.ProcessInstanceId;
            context.Conditions ??= new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (!string.IsNullOrWhiteSpace(req.Msg))
                context.Conditions[TrackContextKeys.Comment] = req.Msg.Trim();
            if (!string.IsNullOrWhiteSpace(req.Attitude))
            {
                context.Conditions[TrackContextKeys.Attitude] = req.Attitude.Trim();
                context.Conditions[TrackContextKeys.OpinionAttitude] = req.Attitude.Trim();
            }
            if (!string.IsNullOrWhiteSpace(req.SignPicUrl))
                context.Conditions[TrackContextKeys.SignPicUrl] = req.SignPicUrl.Trim();
            context.Conditions[TrackContextKeys.TrackSource] = TrackSources.User;

            var version = string.IsNullOrWhiteSpace(pi.Version) ? "1" : pi.Version!;
            var file = _workflowService.GetProcessFile(pi.ProcessId, version);
            var xml = file?.XmlContent;
            if (string.IsNullOrWhiteSpace(xml))
                return ResponseResult.Error("流程定义不可用");

            var wall = OpinionWallXml.ParseWall(LoadXml(xml));
            if (wall == null || !wall.IsEffectivelyEnabled)
                return ResponseResult.Error("流程未启用批示区");

            var policy = SailOpinionWallBuilder.BuildPolicy(xml, ai.ActivityId);
            var groupKey = req.GroupKey?.Trim();
            if (string.IsNullOrWhiteSpace(groupKey))
                groupKey = policy?.GroupKey?.Trim();
            if (string.IsNullOrWhiteSpace(groupKey))
                return ResponseResult.Error("GroupKey 必填（节点未配置所属分组）");
            if (wall.Groups == null
                || !wall.Groups.Any(g =>
                    string.Equals(g.Key, groupKey, StringComparison.OrdinalIgnoreCase)))
                return ResponseResult.Error("GroupKey 不在流程批示分组字典中");

            var replyTo = req.ReplyToTrackId?.Trim();
            if (!string.IsNullOrWhiteSpace(replyTo))
            {
                if (policy != null && !policy.AllowReply)
                    return ResponseResult.Error("当前节点未开启批示回复");
                context.Conditions[TrackContextKeys.ReplyToTrackId] = replyTo!;
            }

            if (policy?.RequireAuth == true && req.AuthVerified != true)
                return ResponseResult.Error("本节点批示需完成身份验证");
            if (req.AuthVerified == true)
                context.Conditions[TrackContextKeys.AuthVerified] = "1";

            var mentionSnap = NormalizeMentions(req.Mentions);
            if (mentionSnap.Count > 0)
            {
                context.Conditions[TrackContextKeys.Mentions] =
                    System.Text.Json.JsonSerializer.Serialize(mentionSnap);
            }

            var attachSnap = SailTrackAttachStore.Normalize(req.Attachments);
            if (attachSnap.Count > 0 && policy != null && !policy.AllowAttachment)
                return ResponseResult.Error("当前节点未开启批示附件");

            var title = wall.Groups
                .FirstOrDefault(g =>
                    string.Equals(g.Key, groupKey, StringComparison.OrdinalIgnoreCase))
                ?.Title;

            using var kit = _sail.UseRunSQL();
            kit.beginTransaction();
            var trackId = _sail.ManagerFactory.Transitions.InsertOpinionTrack(
                kit,
                pi,
                ai,
                context,
                groupKey!,
                title);
            if (attachSnap.Count > 0)
            {
                SailTrackAttachStore.InsertRange(
                    kit,
                    trackId,
                    pi.ProcessInstanceId,
                    context.UserId,
                    context.UserName,
                    attachSnap);
            }
            kit.commit();

            // @触达：系统通知 + 可选门户日程 + 调试台
            if (mentionSnap.Count > 0)
            {
                _opinionMention.Notify(
                    mentionSnap,
                    context.UserId,
                    context.UserName,
                    pi.ProcessInstanceId,
                    trackId,
                    req.Msg,
                    pi.BizChannel);
                try
                {
                    var names = string.Join(",", mentionSnap.Select(m => m.UserName ?? m.UserId));
                    SailDevConsole.WriteNotify(
                        "批示@",
                        new TaskNotifyContext
                        {
                            Kind = TaskNotifyKind.Urged,
                            BizChannel = pi.BizChannel,
                            BizPK = pi.BizPK,
                            ProcessId = pi.ProcessId,
                            Version = version,
                            ProcessInstanceId = pi.ProcessInstanceId,
                            ActivityId = ai.ActivityId,
                            ActivityInstanceId = ai.ActivityInstanceId,
                            TaskId = taskId,
                            SignId = context.UserId,
                            SignName = context.UserName
                        },
                        $"提及 {names}；TrackId={trackId}");
                }
                catch
                {
                    /* 调试台失败忽略 */
                }
            }

            var ok = ResponseResult.Success(trackId, "ok");
            ok.ExtraData = new { TrackId = trackId, GroupKey = groupKey, Mentions = mentionSnap };
            return ok;
        }
        catch (Exception ex)
        {
            return ResponseResult.Error(ex.Message);
        }
    }

    static System.Xml.XmlDocument LoadXml(string xmlContent)
    {
        var xml = new System.Xml.XmlDocument();
        xml.LoadXml(xmlContent);
        return xml;
    }

    /// <summary>POST api/Wf2Xml/ResendProcess</summary>
    [HttpPost]
    public async Task<ResponseResult> ResendProcess([FromBody] SailFlowCommandRequest request)
    {
        try
        {
            var context = MapTaskRunner(request);
            return FromExecuted(await _workflowService.ResendProcessAsync(context, HttpContext.RequestAborted));
        }
        catch (Exception ex)
        {
            return ResponseResult.Error(ex.Message);
        }
    }

    /// <summary>POST api/Wf2Xml/RejectProcess</summary>
    [HttpPost]
    public async Task<ResponseResult> RejectProcess([FromBody] SailFlowCommandRequest request)
    {
        try
        {
            var context = MapTaskRunner(request);
            return FromExecuted(await _workflowService.RejectProcessAsync(context, HttpContext.RequestAborted));
        }
        catch (Exception ex)
        {
            return ResponseResult.Error(ex.Message);
        }
    }

    /// <summary>POST api/Wf2Xml/CloseProcess</summary>
    [HttpPost]
    public async Task<ResponseResult> CloseProcess([FromBody] SailFlowCommandRequest request)
    {
        try
        {
            var context = MapTaskRunner(request);
            var gated = SailExtraOperationGate.TryReject("Close", context, _workflowService, _processExtra);
            if (gated != null)
                return FromExecuted(gated);
            return FromExecuted(await _workflowService.CloseProcessAsync(context, HttpContext.RequestAborted));
        }
        catch (Exception ex)
        {
            return ResponseResult.Error(ex.Message);
        }
    }

    /// <summary>POST api/Wf2Xml/TerminateProcess · §B 终止运行实例（运维门禁 + 审计）</summary>
    [HttpPost]
    public ResponseResult TerminateProcess([FromBody] SailFlowCommandRequest request)
    {
        string? account = null;
        string? display = null;
        FlowCommandContext? context = null;
        try
        {
            context = MapTaskRunner(request);
            SailAuthIdentity.BindCreator(User, out account, out display);
            _instanceOps.RequireSensitiveOp(User, context?.ProcessId, context?.Version);

            var exec = _workflowService.TerminateProcess(context);
            var ok = exec != null && exec.Status == WfExecutedStatus.Success;
            try
            {
                _adminOps.Write(
                    SailAdminOpTypes.ForceTerminate,
                    context?.ProcessInstanceId,
                    context?.ProcessId,
                    account ?? "",
                    display,
                    ok,
                    exec?.Message,
                    reason: "实例管理强制结束");
            }
            catch (Exception auditEx)
            {
                _logger.LogWarning(auditEx, "ForceTerminate audit write failed");
            }

            return FromExecuted(exec);
        }
        catch (SailUnitAccessException ex)
        {
            try
            {
                _adminOps.Write(
                    SailAdminOpTypes.ForceTerminate,
                    context?.ProcessInstanceId,
                    context?.ProcessId,
                    account ?? "",
                    display,
                    false,
                    ex.Message,
                    reason: "权限拒绝");
            }
            catch { /* ignore */ }
            return ResponseResult.Error(ex.Message);
        }
        catch (Exception ex)
        {
            return ResponseResult.Error(ex.Message);
        }
    }

    /// <summary>POST api/Wf2Xml/DiscardProcess · §B 作废实例</summary>
    [HttpPost]
    public ResponseResult DiscardProcess([FromBody] SailFlowCommandRequest request)
    {
        try
        {
            var context = MapTaskRunner(request);
            return FromExecuted(_workflowService.DiscardProcess(context));
        }
        catch (Exception ex)
        {
            return ResponseResult.Error(ex.Message);
        }
    }

    /// <summary>POST api/Wf2Xml/GetInstanceOpsPanel · 实例运维面板聚合</summary>
    [HttpPost]
    public ResponseResult<InstanceOpsPanelDto> GetInstanceOpsPanel([FromBody] InstanceOpsPanelQuery? query)
    {
        try
        {
            var piId = query?.ProcessInstanceId?.Trim();
            if (string.IsNullOrWhiteSpace(piId))
                return ResponseResult<InstanceOpsPanelDto>.Error("ProcessInstanceId required");

            var pi = _workflowService.GetProcessInstance(piId);
            if (pi == null)
                return ResponseResult<InstanceOpsPanelDto>.Error("流程实例不存在");

            _instanceOps.RequireSensitiveOp(User, pi.ProcessId, pi.Version);
            var dto = _instanceOpsPanel.Build(piId);
            return ResponseResult<InstanceOpsPanelDto>.Success(dto);
        }
        catch (SailUnitAccessException ex)
        {
            return ResponseResult<InstanceOpsPanelDto>.Error(ex.Message);
        }
        catch (Exception ex)
        {
            return ResponseResult<InstanceOpsPanelDto>.Error(ex.Message);
        }
    }

    /// <summary>POST api/Wf2Xml/AdminDiscardProcess · 运维作废</summary>
    [HttpPost]
    public ResponseResult AdminDiscardProcess([FromBody] SailFlowCommandRequest request)
        => RunAdminOp(SailAdminOpTypes.AdminDiscard, request, c => _workflowService.DiscardProcess(c));

    /// <summary>POST api/Wf2Xml/AdminJumpProcess · 运维跳转</summary>
    [HttpPost]
    public async Task<ResponseResult> AdminJumpProcess([FromBody] SailFlowCommandRequest request)
        => await RunAdminOpAsync(SailAdminOpTypes.AdminJump, request,
            c => _workflowService.JumpProcessAsync(c, cancellationToken: HttpContext.RequestAborted));

    /// <summary>POST api/Wf2Xml/AdminTransferProcess · 运维转办（AdminOps 跳过「仅本人待办」）</summary>
    [HttpPost]
    public async Task<ResponseResult> AdminTransferProcess([FromBody] SailFlowCommandRequest request)
        => await RunAdminOpAsync(SailAdminOpTypes.AdminTransfer, request,
            c => _workflowService.TransferProcessAsync(c, HttpContext.RequestAborted));

    /// <summary>POST api/Wf2Xml/AdminChangeAssigneeProcess · 运维改派</summary>
    [HttpPost]
    public async Task<ResponseResult> AdminChangeAssigneeProcess([FromBody] SailFlowCommandRequest request)
        => await RunAdminOpAsync(SailAdminOpTypes.AdminChangeAssignee, request,
            c => _workflowService.ChangeAssigneeProcessAsync(c, HttpContext.RequestAborted));

    /// <summary>POST api/Wf2Xml/AdminSendBackProcess · 运维退回</summary>
    [HttpPost]
    public async Task<ResponseResult> AdminSendBackProcess([FromBody] SailFlowCommandRequest request)
        => await RunAdminOpAsync(SailAdminOpTypes.AdminSendBack, request,
            c => _workflowService.SendBackProcessAsync(c, HttpContext.RequestAborted));

    /// <summary>POST api/Wf2Xml/AdminWithdrawProcess · 运维撤回</summary>
    [HttpPost]
    public async Task<ResponseResult> AdminWithdrawProcess([FromBody] SailFlowCommandRequest request)
        => await RunAdminOpAsync(SailAdminOpTypes.AdminWithdraw, request,
            c => _workflowService.WithdrawProcessAsync(c, HttpContext.RequestAborted));

    /// <summary>POST api/Wf2Xml/ReverseProcess · 反转（与退回语义不同）</summary>
    [HttpPost]
    public async Task<ResponseResult> ReverseProcess([FromBody] SailFlowCommandRequest request)
    {
        try
        {
            var context = MapTaskRunner(request);
            return FromExecuted(await _workflowService.ReverseProcessAsync(context, HttpContext.RequestAborted));
        }
        catch (Exception ex)
        {
            return ResponseResult.Error(ex.Message);
        }
    }

    /// <summary>POST api/Wf2Xml/DeleteInstance</summary>
    [HttpPost]
    public ResponseResult DeleteInstance([FromBody] ProcessQuery query)
    {
        try
        {
            var ok = _workflowService.DeleteProcessInstances(query.ProcessId, query.Version);
            return ok
                ? ResponseResult.Success("DeleteInstance ok")
                : ResponseResult.Error("DeleteInstance failed");
        }
        catch (Exception ex)
        {
            return ResponseResult.Error(ex.Message);
        }
    }

    /// <summary>POST api/Wf2Xml/QueryReadyActivityInstance</summary>
    [HttpPost]
    public ResponseResult<List<ActivityInstanceEntity>> QueryReadyActivityInstance([FromBody] TaskQuery query)
    {
        try
        {
            var list = _queryService.GetRunningActivityInstance(query).ToList();
            return ResponseResult<List<ActivityInstanceEntity>>.Success(list);
        }
        catch (Exception ex)
        {
            return ResponseResult<List<ActivityInstanceEntity>>.Error(ex.Message);
        }
    }

    /// <summary>POST api/Wf2Xml/QueryCompletedTransitionInstance</summary>
    [HttpPost]
    public ResponseResult<List<TransitionImage>> QueryCompletedTransitionInstance(
        [FromBody] TransitionInstanceQuery query)
    {
        try
        {
            var list = _queryService.GetTransitionInstanceList(query).ToList();
            return ResponseResult<List<TransitionImage>>.Success(list);
        }
        catch (Exception ex)
        {
            return ResponseResult<List<TransitionImage>>.Error(ex.Message);
        }
    }

    /// <summary>POST api/Wf2Xml/QueryCompletedTasks</summary>
    [HttpPost]
    public ResponseResult<List<TaskViewEntity>> QueryCompletedTasks([FromBody] TaskQuery query)
    {
        try
        {
            query ??= new TaskQuery();
            SailAuthIdentity.BindTaskQueryMine(User, query);
            var (items, total) = _queryService.QueryCompletedTasksPaged(query);
            var result = ResponseResult<List<TaskViewEntity>>.Success(items.ToList());
            result.TotalRowsCount = total;
            return result;
        }
        catch (Exception ex)
        {
            return ResponseResult<List<TaskViewEntity>>.Error(ex.Message);
        }
    }

    /// <summary>POST api/Wf2Xml/QueryReadyTasks · 分页待办（UserId 过滤）</summary>
    [HttpPost]
    public ResponseResult<List<TaskViewEntity>> QueryReadyTasks([FromBody] TaskQuery query)
    {
        try
        {
            query ??= new TaskQuery();
            SailAuthIdentity.BindTaskQueryMine(User, query);
            var (items, total) = _queryService.QueryReadyTasksPaged(query);
            var result = ResponseResult<List<TaskViewEntity>>.Success(items.ToList());
            result.TotalRowsCount = total;
            return result;
        }
        catch (Exception ex)
        {
            return ResponseResult<List<TaskViewEntity>>.Error(ex.Message);
        }
    }

    /// <summary>GET api/Wf2Xml/GetTaskView/{id}</summary>
    [HttpGet]
    public ResponseResult<TaskViewEntity> GetTaskView(string id)
    {
        try
        {
            var entity = _workflowService.GetTaskView(id);
            return entity == null
                ? ResponseResult<TaskViewEntity>.Error("task not found")
                : ResponseResult<TaskViewEntity>.Success(entity);
        }
        catch (Exception ex)
        {
            return ResponseResult<TaskViewEntity>.Error(ex.Message);
        }
    }

    /// <summary>POST api/Wf2Xml/GetNextActivityRoleUserTree</summary>
    [HttpPost]
    public ResponseResult<List<NextActivityNodeDto>> GetNextActivityRoleUserTree([FromBody] SailFlowCommandRequest request)
    {
        try
        {
            var context = MapTaskRunner(request);
            var list = _workflowService.GetNextActivityRoleUserTree(context, context?.Conditions)?.ToList()
                       ?? new List<NodeView>();
            // R3：对齐 Account；Users≤100；空名单 → anyselect（不再全表回填）
            var dtoList = list
                .Select(n => SleveenUserIdentity.EnrichNextActivityNode(NextActivityNodeDto.FromNodeView(n)))
                .ToList();
            ApplyCandidateSelectorsFromProcess(context?.ProcessId, context?.Version, dtoList);
            return ResponseResult<List<NextActivityNodeDto>>.Success(dtoList);
        }
        catch (Exception ex)
        {
            return ResponseResult<List<NextActivityNodeDto>>.Error(ex.Message);
        }
    }

    /// <summary>
    /// POST api/Wf2Xml/LoadOpinionConditions · 懒加载：合并态度到条件袋，可选求下一节点（不推进流程）。
    /// </summary>
    [HttpPost]
    public ResponseResult LoadOpinionConditions([FromBody] LoadOpinionConditionsRequest? req)
    {
        try
        {
            req ??= new LoadOpinionConditionsRequest();
            var context = MapTaskRunner(req.Context);
            context.Conditions ??= new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            var attitude = req.Attitude?.Trim();
            if (!string.IsNullOrWhiteSpace(attitude))
            {
                var varKey = string.IsNullOrWhiteSpace(req.AttitudeVarKey)
                    ? TrackContextKeys.OpinionAttitude
                    : req.AttitudeVarKey.Trim();
                context.Conditions[TrackContextKeys.Attitude] = attitude;
                context.Conditions[varKey] = attitude;
                if (!string.Equals(varKey, TrackContextKeys.OpinionAttitude, StringComparison.OrdinalIgnoreCase))
                    context.Conditions[TrackContextKeys.OpinionAttitude] = attitude;
            }
            else if (context.Conditions.TryGetValue(TrackContextKeys.Attitude, out var att)
                     && !string.IsNullOrWhiteSpace(att)
                     && (!context.Conditions.TryGetValue(TrackContextKeys.OpinionAttitude, out var oa)
                         || string.IsNullOrWhiteSpace(oa)))
            {
                context.Conditions[TrackContextKeys.OpinionAttitude] = att;
            }

            object? nextNodes = null;
            if (req.IncludeNextNodes)
            {
                var list = _workflowService.GetNextActivityRoleUserTree(context, context.Conditions)?.ToList()
                           ?? new List<NodeView>();
                var dtoList = list
                    .Select(n => SleveenUserIdentity.EnrichNextActivityNode(NextActivityNodeDto.FromNodeView(n)))
                    .ToList();
                ApplyCandidateSelectorsFromProcess(context.ProcessId, context.Version, dtoList);
                nextNodes = dtoList;
            }

            var ok = ResponseResult.Success("ok");
            ok.ExtraData = new
            {
                Conditions = context.Conditions,
                NextNodes = nextNodes
            };
            return ok;
        }
        catch (Exception ex)
        {
            return ResponseResult.Error(ex.Message);
        }
    }

    /// <summary>POST api/Wf2Xml/QueryNextActivityCandidates · 选人分页（与下一节点树拆分）</summary>
    [HttpPost]
    public ResponseResult<QueryNextActivityCandidatesResult> QueryNextActivityCandidates(
        [FromBody] QueryNextActivityCandidatesRequest req)
    {
        try
        {
            req ??= new QueryNextActivityCandidatesRequest();
            var page = req.Page < 1 ? 1 : req.Page;
            var pageSize = req.PageSize < 1 ? 100 : Math.Min(req.PageSize, SleveenUserIdentity.MaxInlineCandidateUsers);
            var mode = (req.CandidateMode ?? "").Trim().ToLowerInvariant();
            var selector = (req.CandidateSelectorType ?? "").Trim();
            var roleIds = req.RoleIds ?? Array.Empty<string>();

            List<sailflow.hub.Resource.User> users;
            int total;
            var useRole = string.Equals(selector, "RoleUserSearch", StringComparison.OrdinalIgnoreCase)
                          || mode == "search"
                          || (mode == "bound" && roleIds.Length > 0 && string.Equals(selector, "RoleUserSearch", StringComparison.OrdinalIgnoreCase));
            if (useRole && roleIds.Length > 0)
                (users, total) = SleveenUserIdentity.QueryRoleUsers(roleIds, req.Keyword, page, pageSize);
            else
                (users, total) = SleveenUserIdentity.QueryHostUsers(req.Keyword, page, pageSize);

            return ResponseResult<QueryNextActivityCandidatesResult>.Success(new QueryNextActivityCandidatesResult
            {
                Users = users,
                Total = total,
                Page = page,
                PageSize = pageSize
            });
        }
        catch (Exception ex)
        {
            return ResponseResult<QueryNextActivityCandidatesResult>.Error(ex.Message);
        }
    }

    /// <summary>POST api/Wf2Xml/GetPreviousActivityTree · 退回候选节点</summary>
    [HttpPost]
    public ResponseResult<List<NodeView>> GetPreviousActivityTree([FromBody] SailFlowCommandRequest request)
    {
        try
        {
            var context = MapTaskRunner(request);
            var list = _workflowService.GetPreviousActivityTree(context)?.ToList() ?? new List<NodeView>();
            return ResponseResult<List<NodeView>>.Success(list);
        }
        catch (Exception ex)
        {
            return ResponseResult<List<NodeView>>.Error(ex.Message);
        }
    }

    /// <summary>POST api/Wf2Xml/GetTaskActivityList · 跳转候选人工任务节点</summary>
    [HttpPost]
    public ResponseResult<object> GetTaskActivityList([FromBody] ProcessQuery query)
    {
        try
        {
            if (query == null || string.IsNullOrWhiteSpace(query.ProcessId))
                return ResponseResult<object>.Error("ProcessId required");
            var version = string.IsNullOrWhiteSpace(query.Version) ? "1" : query.Version;
            var list = _workflowService.GetTaskActivityList(query.ProcessId, version)
                ?.Select(a => new
                {
                    ActivityId = a.ActivityId,
                    ActivityName = a.ActivityName,
                    ActivityCode = a.ActivityCode,
                    ActivityType = a.ActivityType
                })
                .ToList() ?? [];
            return ResponseResult<object>.Success(list);
        }
        catch (Exception ex)
        {
            return ResponseResult<object>.Error(ex.Message);
        }
    }

    /// <summary>POST api/Wf2Xml/GetApprovalWorkbench · 办理详情聚合</summary>
    [HttpPost]
    public ResponseResult<ApprovalWorkbenchDto> GetApprovalWorkbench([FromBody] ApprovalWorkbenchQuery query)
    {
        try
        {
            query ??= new ApprovalWorkbenchQuery();
            var dto = new ApprovalWorkbenchDto();

            TaskViewEntity? task = null;
            if (!string.IsNullOrWhiteSpace(query.TaskId))
                task = _workflowService.GetTaskView(query.TaskId);
            dto.Task = task;

            var processInstanceId = !string.IsNullOrWhiteSpace(query.ProcessInstanceId)
                ? query.ProcessInstanceId.Trim()
                : task?.ProcessInstanceId;
            if (!string.IsNullOrWhiteSpace(processInstanceId))
            {
                dto.ProcessInstance = _workflowService.GetProcessInstance(processInstanceId);
                dto.ActivityInstances = _workflowService.GetActivityInstanceList(processInstanceId)?.ToList()
                                        ?? new List<ActivityInstanceEntity>();
            }

            if (task != null)
            {
                try
                {
                    dto.IsLastTask = _queryService.IsLastTask(task.TaskId);
                }
                catch
                {
                    dto.IsLastTask = true;
                }

                var context = new FlowCommandContext
                {
                    TaskId = task.TaskId,
                    BizPK = task.BizPK,
                    ProcessId = task.ProcessId,
                    Version = task.Version,
                    UserId = task.SignId,
                    UserName = task.SignName,
                    BizChannel = task.BizChannel,
                    Conditions = query.Conditions ?? new Dictionary<string, string>()
                };
                try
                {
                    var rawNext = _workflowService.GetNextActivityRoleUserTree(context, context.Conditions)?.ToList()
                                  ?? new List<NodeView>();
                    dto.NextNodes = rawNext
                        .Select(n => SleveenUserIdentity.EnrichNextActivityNode(NextActivityNodeDto.FromNodeView(n)))
                        .ToList();
                    ApplyCandidateSelectorsFromProcess(task.ProcessId, task.Version, dto.NextNodes);
                }
                catch
                {
                    dto.NextNodes = new List<NextActivityNodeDto>();
                }

                try
                {
                    dto.PreviousNodes = _workflowService.GetPreviousActivityTree(context)?.ToList()
                                        ?? new List<NodeView>();
                }
                catch
                {
                    dto.PreviousNodes = new List<NodeView>();
                }

                dto.ReadyActivities = _queryService.GetRunningActivityInstance(new TaskQuery
                {
                    BizPK = task.BizPK,
                    ProcessId = task.ProcessId,
                    Version = task.Version
                })?.ToList() ?? new List<ActivityInstanceEntity>();

                // §G：退回源 — 被退回待办可「返送退回人」
                try
                {
                    ActivityInstanceEntity? ai = null;
                    if (!string.IsNullOrWhiteSpace(task.ActivityInstanceId))
                    {
                        ai = dto.ActivityInstances.FirstOrDefault(a => a.ActivityInstanceId == task.ActivityInstanceId)
                             ?? _workflowService.GetActivityInstance(task.ActivityInstanceId);
                    }
                    if (!string.IsNullOrWhiteSpace(ai?.BackSrcActInstanceId))
                    {
                        dto.HasBackSrc = true;
                        dto.BackSrcActInstanceId = ai.BackSrcActInstanceId;
                        // 退回人：BackSrc 活动办结人（EndedUser*），禁止用 CreatedUser*
                        var backSrc = dto.ActivityInstances.FirstOrDefault(a =>
                                          a.ActivityInstanceId == ai.BackSrcActInstanceId)
                                      ?? _workflowService.GetActivityInstance(ai.BackSrcActInstanceId);
                        if (backSrc != null)
                        {
                            dto.BackSrcUserId = string.IsNullOrWhiteSpace(backSrc.EndedUserId)
                                ? null
                                : backSrc.EndedUserId;
                            dto.BackSrcUserName = string.IsNullOrWhiteSpace(backSrc.EndedUserName)
                                ? null
                                : backSrc.EndedUserName;
                        }
                    }
                }
                catch
                {
                    /* 退回源探测失败不阻断办理 */
                }

                // 减签/改派/催办候选人：同 ActivityInstance 未办结 Waiting
                try
                {
                    var open = BuildOpenAssignees(task);
                    dto.CurrentAssignees = open;
                    dto.RemovableAssignees = open
                        .Where(a => !string.Equals(a.UserId, task.SignId, StringComparison.OrdinalIgnoreCase))
                        .ToList();
                }
                catch
                {
                    dto.CurrentAssignees = new List<RemovableAssigneeDto>();
                    dto.RemovableAssignees = new List<RemovableAssigneeDto>();
                }

                // 节点办理按钮 + NodePolicy（§J 两维）+ 批示策略
                string? processXml = null;
                try
                {
                    var file = _workflowService.GetProcessFile(task.ProcessId, task.Version);
                    processXml = file?.XmlContent;
                    dto.ButtonsSetting = SailButtonsCatalog.ParseForActivity(
                        processXml,
                        task.ActivityId);
                    var policy = SailNodePolicyCatalog.ParseForActivity(
                        processXml,
                        task.ActivityId);
                    dto.NodePolicy = policy;
                    dto.SendBackTarget = policy.SendBackTarget;
                    dto.ResubmitMode = policy.ResubmitMode;
                    dto.PreviousNodes = SailNodePolicyCatalog.FilterPreviousBySendBackTarget(
                        dto.PreviousNodes,
                        policy.SendBackTarget);
                    dto.OpinionPolicy = SailOpinionWallBuilder.BuildPolicy(processXml, task.ActivityId);
                }
                catch
                {
                    dto.ButtonsSetting = SailButtonsCatalog.Merge(null);
                    var fallback = SailNodePolicyCatalog.Merge(null);
                    dto.NodePolicy = fallback;
                    dto.SendBackTarget = fallback.SendBackTarget;
                    dto.ResubmitMode = fallback.ResubmitMode;
                }

                ApplyConsultWorkbenchState(dto, task);
                ApplyTakeOnWorkbenchState(dto, task);

                // 批示墙：仅有效开启时 Enabled=true（空组也保留）
                try
                {
                    if (string.IsNullOrWhiteSpace(processXml))
                        processXml = _workflowService.GetProcessFile(task.ProcessId, task.Version)?.XmlContent;
                    var tracks = _sail.ManagerFactory.Transitions.GetOpinionWallTracks(
                        task.BizPK ?? "",
                        task.ProcessId ?? "",
                        processInstanceId ?? task.ProcessInstanceId ?? "");
                    dto.OpinionWall = SailOpinionWallBuilder.Build(processXml, tracks);
                    BindOpinionWallAttaches(dto.OpinionWall);
                }
                catch (Exception wallEx)
                {
                    _logger.LogWarning(wallEx, "OpinionWall build failed task={TaskId}", task.TaskId);
                }
            }

            // ExtraJson 运行时：闸控 / 打印 / 摘要；可覆盖退回两维
            ApplyExtraWorkbenchState(dto, task);

            // 流程说明（办理页页签）+ 调试态
            try
            {
                var pid = task?.ProcessId ?? dto.ProcessInstance?.ProcessId;
                var ver = task?.Version ?? dto.ProcessInstance?.Version ?? "1";
                if (!string.IsNullOrWhiteSpace(pid))
                {
                    dto.InstructionHtml = _processMeta.GetMeta(pid, ver)?.InstructionHtml;
                    dto.IsDebug = _sail.IsProcessDebug(pid, ver);
                }
            }
            catch
            {
                /* 说明缺失不阻断 */
            }

            // 表单：显式 FormId → 实例 BizCode（发起写入的 formId，Guid/数字均可）
            // → 流程 meta.FormId 回落。fm_form.ff_id 已是 Guid，禁止再用 int.TryParse 拦截。
            var formId = ResolveWorkbenchFormId(query.FormId, dto, task);

            IList<FieldActivityEdit>? formEdits = null;
            if (!string.IsNullOrWhiteSpace(formId))
            {
                try
                {
                    var formSvc = FormServiceFactory.Create(_sail);
                    var form = formSvc.GetForm(formId);
                    if (form != null)
                    {
                        dto.FormConf = new
                        {
                            formId = form.FormId,
                            formName = form.FormName,
                            conf = form.Conf,
                            fieldsJson = form.FieldsJson
                        };
                        if (task != null)
                        {
                            try
                            {
                                formEdits = formSvc.GetFieldActivityEditByForm(
                                    formId,
                                    new FieldQuery
                                    {
                                        FormId = formId,
                                        ProcessId = task.ProcessId,
                                        ProcessVersion = task.Version,
                                        ActivityId = task.ActivityId
                                    });
                            }
                            catch
                            {
                                /* 权限表缺失不阻断 */
                            }
                        }
                    }
                }
                catch
                {
                    /* 表单缺失不阻断办理 */
                }
            }

            // §C：NodePolicy.fieldsPermission 优先，否则 Form 活动权限表
            var modeItems = SailFieldModes.Resolve(
                dto.NodePolicy?.FieldsPermission,
                formEdits);
            dto.FieldPermissions = modeItems;
            dto.FieldModes = SailFieldModes.ToMap(modeItems);

            // 回填发起/办理写入的流程变量 → 动态表单值
            if (!string.IsNullOrWhiteSpace(processInstanceId))
            {
                dto.FormValues = SailProcessVariableHelper.LoadFormValues(
                    _workflowService, processInstanceId, _logger);
                dto.ActivityOpinions = SailProcessVariableHelper.LoadActivityOpinions(dto.FormValues);
                SailProcessVariableHelper.AttachGlobalOpinionFallback(
                    dto.ActivityOpinions, dto.FormValues, dto.ActivityInstances);
                if (dto.FormValues.TryGetValue(SailProcessExtraTemplate.SummaryVar, out var summary)
                    && !string.IsNullOrWhiteSpace(summary))
                    dto.Summary = summary;

                // 无当前待办（只读详情）时仍可拼批示墙
                if (dto.OpinionWall == null && dto.ProcessInstance != null)
                {
                    try
                    {
                        var pi = dto.ProcessInstance;
                        var xml = _workflowService.GetProcessFile(pi.ProcessId, pi.Version)?.XmlContent;
                        var tracks = _sail.ManagerFactory.Transitions.GetOpinionWallTracks(
                            pi.BizPK ?? "",
                            pi.ProcessId ?? "",
                            processInstanceId);
                        dto.OpinionWall = SailOpinionWallBuilder.Build(xml, tracks);
                        BindOpinionWallAttaches(dto.OpinionWall);
                    }
                    catch (Exception wallEx)
                    {
                        _logger.LogWarning(wallEx, "OpinionWall build (readonly) failed pi={Pi}", processInstanceId);
                    }
                }
            }

            return ResponseResult<ApprovalWorkbenchDto>.Success(dto);
        }
        catch (Exception ex)
        {
            return ResponseResult<ApprovalWorkbenchDto>.Error(ex.Message);
        }
    }

    /// <summary>POST api/Wf2Xml/QueryProcessInstances · 我的/管理流程实例</summary>
    [HttpPost]
    public ResponseResult<List<ProcessInstanceEntity>> QueryProcessInstances([FromBody] ProcessInstanceQuery query)
    {
        try
        {
            query ??= new ProcessInstanceQuery();
            SailAuthIdentity.BindProcessInstanceMine(User, query);
            var (items, total) = _queryService.QueryProcessInstancesPaged(query);
            var result = ResponseResult<List<ProcessInstanceEntity>>.Success(items.ToList());
            result.TotalRowsCount = total;
            return result;
        }
        catch (Exception ex)
        {
            return ResponseResult<List<ProcessInstanceEntity>>.Error(ex.Message);
        }
    }

    /// <summary>GET api/Wf2Xml/GetProcessInstance/{id}</summary>
    [HttpGet]
    public ResponseResult<ProcessInstanceEntity> GetProcessInstance(string id)
    {
        try
        {
            var entity = _workflowService.GetProcessInstance(id);
            return entity == null
                ? ResponseResult<ProcessInstanceEntity>.Error("process instance not found")
                : ResponseResult<ProcessInstanceEntity>.Success(entity);
        }
        catch (Exception ex)
        {
            return ResponseResult<ProcessInstanceEntity>.Error(ex.Message);
        }
    }

    /// <summary>GET api/Wf2Xml/GetTaskToDoListTop</summary>
    [HttpGet]
    public ResponseResult<List<TaskViewEntity>> GetTaskToDoListTop()
    {
        try
        {
            var list = _queryService.GetTaskToDoListTop();
            return ResponseResult<List<TaskViewEntity>>.Success(list);
        }
        catch (Exception ex)
        {
            return ResponseResult<List<TaskViewEntity>>.Error(ex.Message);
        }
    }

    /// <summary>GET api/Wf2Xml/GetTaskDoneListTop</summary>
    [HttpGet]
    public ResponseResult<List<TaskViewEntity>> GetTaskDoneListTop()
    {
        try
        {
            var list = _queryService.GetTaskDoneListTop();
            return ResponseResult<List<TaskViewEntity>>.Success(list);
        }
        catch (Exception ex)
        {
            return ResponseResult<List<TaskViewEntity>>.Error(ex.Message);
        }
    }

    /// <summary>
    /// 办理表单 Id：query → BizCode（Guid/旧数字）→ sf_process_meta.FormId。
    /// </summary>
    private string? ResolveWorkbenchFormId(
        string? queryFormId,
        ApprovalWorkbenchDto dto,
        TaskViewEntity? task)
    {
        if (!string.IsNullOrWhiteSpace(queryFormId))
            return queryFormId.Trim();

        var code = dto.ProcessInstance?.BizCode?.Trim();
        if (!string.IsNullOrWhiteSpace(code))
            return code;

        var processId = task?.ProcessId
                        ?? dto.ProcessInstance?.ProcessId;
        var version = task?.Version
                      ?? dto.ProcessInstance?.Version
                      ?? "1";
        if (string.IsNullOrWhiteSpace(processId))
            return null;

        try
        {
            var metaFormId = SailId.Format(_processMeta.GetMeta(processId, version)?.FormId);
            return string.IsNullOrWhiteSpace(metaFormId) ? null : metaFormId;
        }
        catch
        {
            return null;
        }
    }

    static List<OpinionMentionDto> NormalizeMentions(IEnumerable<OpinionMentionDto>? raw)
    {
        if (raw == null)
            return new List<OpinionMentionDto>();
        return raw
            .Where(m => m != null && !string.IsNullOrWhiteSpace(m.UserId))
            .Select(m => new OpinionMentionDto
            {
                UserId = m!.UserId!.Trim(),
                UserName = string.IsNullOrWhiteSpace(m.UserName) ? m.UserId!.Trim() : m.UserName!.Trim()
            })
            .GroupBy(m => m.UserId!, StringComparer.OrdinalIgnoreCase)
            .Select(g => g.First())
            .Take(20)
            .ToList();
    }

    void BindOpinionWallAttaches(OpinionWallDto? wall)
    {
        if (wall?.Groups == null || wall.Groups.Count == 0)
            return;
        var trackIds = wall.Groups
            .SelectMany(g => g.Items ?? new List<OpinionWallItemDto>())
            .Select(i => i.TrackId)
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (trackIds.Count == 0)
            return;
        try
        {
            using var kit = _sail.UseRunSQL();
            var map = SailTrackAttachStore.ListByTrackIds(kit, trackIds);
            SailTrackAttachStore.BindToWall(wall, map);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "OpinionWall attach bind failed");
        }
    }

    /// <summary>
    /// 发送成功后：把办理 Dialog 附件挂到墙上那条轨（发送带组轨优先，其次同节点纯批示 Opinion）。
    /// 不限动词 Id（bindVerb 可能改到 SendBack 等）；无墙轨则跳过。
    /// </summary>
    /// <returns>解析到的墙轨 Id（无附件或未找到时仍尽量返回，供 @ Notify）。</returns>
    string? TryBindSendOpinionAttaches(SailButtonsOperationRequest req, FlowCommandContext context)
    {
        if (context == null)
            return null;

        var attaches = SailTrackAttachStore.Normalize(req.Attachments);
        string? wallTrackId = null;

        try
        {
            var target = ResolveSendWallTrack(context);
            wallTrackId = target?.TrackId;

            if (attaches.Count == 0 || target == null || string.IsNullOrWhiteSpace(target.TrackId))
                return wallTrackId;

            var activityInstanceId = context.ActivityInstanceId?.Trim();
            var processInstanceId = context.ProcessInstanceId?.Trim()
                                    ?? target.ProcessInstanceId?.Trim();
            if (string.IsNullOrWhiteSpace(activityInstanceId) || string.IsNullOrWhiteSpace(processInstanceId))
                return wallTrackId;

            var ai = _workflowService.GetActivityInstance(activityInstanceId);
            if (ai == null)
                return wallTrackId;

            var pi = _workflowService.GetProcessInstance(processInstanceId);
            if (pi == null)
                return wallTrackId;

            var version = string.IsNullOrWhiteSpace(pi.Version) ? "1" : pi.Version!;
            var xml = _workflowService.GetProcessFile(pi.ProcessId, version)?.XmlContent;
            var policy = SailOpinionWallBuilder.BuildPolicy(xml, ai.ActivityId);
            if (policy == null || !policy.AllowAttachment)
            {
                _logger.LogWarning(
                    "Skip send attaches: allowAttachment off ai={Ai}",
                    activityInstanceId);
                return wallTrackId;
            }

            using var kit = _sail.UseRunSQL();
            kit.beginTransaction();
            SailTrackAttachStore.InsertRange(
                kit,
                target.TrackId!,
                processInstanceId,
                context.UserId,
                context.UserName,
                attaches);
            kit.commit();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Bind send opinion attaches failed");
        }

        return wallTrackId;
    }

    /// <summary>
    /// 本节点本用户最新墙上轨：优先 Opinion，否则带 GroupKey 的发送轨。
    /// </summary>
    TrackEntity? ResolveSendWallTrack(FlowCommandContext context)
    {
        var activityInstanceId = context.ActivityInstanceId?.Trim();
        var processInstanceId = context.ProcessInstanceId?.Trim();
        if (string.IsNullOrWhiteSpace(activityInstanceId))
            return null;

        try
        {
            var ai = _workflowService.GetActivityInstance(activityInstanceId);
            if (ai == null)
                return null;
            processInstanceId = string.IsNullOrWhiteSpace(processInstanceId)
                ? ai.ProcessInstanceId
                : processInstanceId;
            if (string.IsNullOrWhiteSpace(processInstanceId))
                return null;

            var pi = _workflowService.GetProcessInstance(processInstanceId);
            if (pi == null)
                return null;

            var tracks = _sail.ManagerFactory.Transitions.GetOpinionWallTracks(
                    pi.BizPK ?? "",
                    pi.ProcessId ?? "",
                    processInstanceId)
                ?.Where(t => t != null
                    && !string.IsNullOrWhiteSpace(t.GroupKey)
                    && (string.Equals(t.FromActInstanceId, activityInstanceId, StringComparison.OrdinalIgnoreCase)
                        || string.Equals(t.ToActInstanceId, activityInstanceId, StringComparison.OrdinalIgnoreCase)))
                .OrderByDescending(t => t.CreatedDateTime ?? DateTime.MinValue)
                .ToList()
                ?? new List<TrackEntity>();

            var uid = context.UserId ?? "";
            return tracks.FirstOrDefault(t =>
                    string.Equals(t.TrackKind, TrackKinds.Opinion, StringComparison.OrdinalIgnoreCase)
                    && (string.IsNullOrWhiteSpace(uid)
                        || string.Equals(t.CreatedUserId, uid, StringComparison.OrdinalIgnoreCase)))
                ?? tracks.FirstOrDefault(t =>
                    string.IsNullOrWhiteSpace(uid)
                    || string.Equals(t.CreatedUserId, uid, StringComparison.OrdinalIgnoreCase))
                ?? tracks.FirstOrDefault();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Resolve send wall track failed");
            return null;
        }
    }

    /// <summary>从流程 BPMN 读取 sf:CandidateSelector，覆盖节点选人器元数据。</summary>
    private void ApplyCandidateSelectorsFromProcess(
        string? processId,
        string? version,
        List<NextActivityNodeDto> nodes)
    {
        if (nodes == null || nodes.Count == 0 || string.IsNullOrWhiteSpace(processId))
            return;
        try
        {
            var ver = string.IsNullOrWhiteSpace(version) ? "1" : version;
            var file = _workflowService.GetProcessFile(processId, ver);
            var xml = file?.XmlContent;
            if (string.IsNullOrWhiteSpace(xml)) return;
            foreach (var n in nodes)
            {
                if (string.IsNullOrWhiteSpace(n.ActivityId)) continue;
                var (type, parms) = SailCandidateSelectorCatalog.ReadFromXml(xml, n.ActivityId);
                if (type != null || parms != null)
                    SleveenUserIdentity.ApplyCandidateSelectorOverride(n, type, parms);
            }
        }
        catch
        {
            /* 无文件或解析失败时保留推断默认 */
        }
    }

    /// <summary>Start/Run/办理成功后：把 Conditions 落成流程变量（表单回填依赖）。</summary>
    private void PersistContextConditions(FlowCommandContext? context, WfExecutedResult? exec)
    {
        if (exec == null || exec.Status != WfExecutedStatus.Success)
            return;
        EnsureContextActivityInstanceId(context);
        var piId = SailProcessVariableHelper.ResolveProcessInstanceId(
            _workflowService,
            context,
            exec.ProcessInstanceIdStarted);
        SailProcessVariableHelper.PersistConditions(_workflowService, context, piId, _logger);
    }

    FlowCommandContext MapTaskRunner(SailFlowCommandRequest? request, bool ensureInstanceIds = true)
    {
        SailAuthIdentity.BindCreator(User, out var userId, out var userName);
        var context = (request ?? new SailFlowCommandRequest()).ToTaskContext(userId, userName);
        if (ensureInstanceIds)
        {
            EnsureContextActivityInstanceId(context);
            EnsureContextProcessInstanceId(context);
        }
        return context;
    }

    FlowCommandContext MapManageRunner(SailFlowCommandRequest? request)
    {
        SailAuthIdentity.BindCreator(User, out var userId, out var userName);
        var context = (request ?? new SailFlowCommandRequest()).ToManageContext(userId, userName);
        EnsureContextActivityInstanceId(context);
        EnsureContextProcessInstanceId(context);
        return context;
    }

    /// <summary>办理补齐 ProcessInstanceId（优先 context，否则 TaskView）。</summary>
    void EnsureContextProcessInstanceId(FlowCommandContext? context)
    {
        if (context == null || !string.IsNullOrWhiteSpace(context.ProcessInstanceId))
            return;
        if (string.IsNullOrWhiteSpace(context.TaskId))
            return;
        try
        {
            var pi = _workflowService.GetTaskView(context.TaskId)?.ProcessInstanceId;
            if (!string.IsNullOrWhiteSpace(pi))
                context.ProcessInstanceId = pi.Trim();
        }
        catch
        {
            /* ignore */
        }
    }

    /// <summary>写意见 act 键前补齐 ActivityInstanceId（优先 context，否则办结前 TaskView）。</summary>
    void EnsureContextActivityInstanceId(FlowCommandContext? context)
    {
        if (context == null || !string.IsNullOrWhiteSpace(context.ActivityInstanceId))
            return;
        if (string.IsNullOrWhiteSpace(context.TaskId))
            return;
        try
        {
            var actId = _workflowService.GetTaskView(context.TaskId)?.ActivityInstanceId;
            if (!string.IsNullOrWhiteSpace(actId))
                context.ActivityInstanceId = actId.Trim();
        }
        catch
        {
            /* ignore */
        }
    }

    List<RemovableAssigneeDto> BuildOpenAssignees(TaskViewEntity task)
    {
        var list = new List<RemovableAssigneeDto>();
        if (string.IsNullOrWhiteSpace(task.ActivityInstanceId) || string.IsNullOrWhiteSpace(task.ProcessInstanceId))
            return list;

        var clip = _sail.UseRunSQL().useClip();
        clip.from<TaskEntity>(out var t)
            .where(() => t.ProcessInstanceId, task.ProcessInstanceId)
            .where(() => t.ActivityInstanceId, task.ActivityInstanceId)
            .where(() => t.TaskState, (short)TaskStateEnum.Waiting);
        var waiting = clip.select(t).queryList() ?? new List<TaskEntity>();
        foreach (var row in waiting)
        {
            if (string.IsNullOrWhiteSpace(row.TaskId) || string.IsNullOrWhiteSpace(row.SignId))
                continue;
            list.Add(new RemovableAssigneeDto
            {
                TaskId = row.TaskId,
                UserId = row.SignId,
                UserName = row.SignName ?? row.SignId
            });
        }
        return list;
    }

    void ApplyExtraWorkbenchState(ApprovalWorkbenchDto dto, TaskViewEntity? task)
    {
        try
        {
            var processId = task?.ProcessId
                            ?? dto.ProcessInstance?.ProcessId;
            var version = task?.Version
                          ?? dto.ProcessInstance?.Version
                          ?? "1";
            if (string.IsNullOrWhiteSpace(processId))
                return;

            var extra = _processExtra.Get(processId, version);
            dto.Extra = new SailProcessExtraRuntimeDto
            {
                AllowCancelRunningProcess = extra.AllowCancelRunningProcess,
                AllowWithdrawTask = extra.AllowWithdrawTask,
                AutoApprovalType = extra.AutoApprovalType,
                PrintTemplateEnable = extra.PrintTemplateSetting.Enable,
                PrintTemplate = extra.PrintTemplateSetting.Enable
                    ? extra.PrintTemplateSetting.Template
                    : null,
                SendBackTarget = string.IsNullOrWhiteSpace(extra.SendBackTarget)
                    ? null
                    : SailNodePolicyCatalog.NormalizeTarget(extra.SendBackTarget),
                ResubmitMode = string.IsNullOrWhiteSpace(extra.ResubmitMode)
                    ? null
                    : SailNodePolicyCatalog.NormalizeResubmit(extra.ResubmitMode)
            };

            if (!extra.AllowWithdrawTask && dto.ButtonsSetting != null)
            {
                foreach (var b in dto.ButtonsSetting)
                {
                    if (string.Equals(b.Id, "Withdraw", StringComparison.OrdinalIgnoreCase))
                        b.Enable = false;
                }
            }

            // 流程级退回默认：Extra 非空覆盖节点；再按最终维①收窄 PreviousNodes
            var resolved = SailSendBackPolicy.Resolve(
                dto.SendBackTarget,
                dto.ResubmitMode,
                extra.SendBackTarget,
                extra.ResubmitMode);
            dto.SendBackTarget = resolved.SendBackTarget;
            dto.ResubmitMode = resolved.ResubmitMode;
            dto.PreviousNodes = SailNodePolicyCatalog.FilterPreviousBySendBackTarget(
                dto.PreviousNodes,
                dto.SendBackTarget);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "ApplyExtraWorkbenchState failed");
        }
    }

    /// <summary>
    /// 下发 AssigneeRole；按 <c>sf:button@roles</c> 裁剪工具栏；
    /// 主办且沟通待反馈时叠加 ConsultPending 锁定推进类。
    /// </summary>
    void ApplyConsultWorkbenchState(ApprovalWorkbenchDto dto, TaskViewEntity task)
    {
        dto.AssigneeRole = task.AssigneeRole;
        var role = task.AssigneeRole ?? 0;

        dto.ButtonsSetting = SailButtonsCatalog.FilterByAssigneeRole(
            dto.ButtonsSetting ?? SailButtonsCatalog.Merge(null),
            role);

        // 协办/知会：确保阅办可用；不跑沟通锁定
        if (role == (int)AssigneeRoleEnum.Assist || role == (int)AssigneeRoleEnum.Inform
            || role == (int)AssigneeRoleEnum.Participant)
        {
            dto.ConsultPending = false;
            dto.OpenParticipantCount = 0;
            foreach (var b in dto.ButtonsSetting)
            {
                if (string.Equals(b.Id, "Acknowledge", StringComparison.OrdinalIgnoreCase))
                    b.Enable = true;
            }
            if (!dto.ButtonsSetting.Any(b =>
                    string.Equals(b.Id, "Acknowledge", StringComparison.OrdinalIgnoreCase)))
            {
                dto.ButtonsSetting.Insert(
                    0,
                    new SailButtonSettingDto
                    {
                        Id = "Acknowledge",
                        DisplayName = "阅办",
                        Enable = true,
                        Engine = "AcknowledgeProcess",
                        Priority = 1,
                        Sort = 10,
                        Theme = "primary",
                        Roles = "1,2"
                    });
            }
            return;
        }

        try
        {
            using var kit = _sail.UseRunSQL();
            var open = _sail.ManagerFactory.Tasks.GetOpenParticipantsBySrc(kit, task.TaskId);
            dto.OpenParticipantCount = open?.Count ?? 0;
            dto.ConsultPending = dto.OpenParticipantCount > 0;
        }
        catch
        {
            dto.ConsultPending = false;
            dto.OpenParticipantCount = 0;
        }

        if (!dto.ConsultPending)
            return;

        var keep = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Consult", "RecallConsult", "Copyto"
        };
        foreach (var b in dto.ButtonsSetting ?? [])
        {
            if (keep.Contains(b.Id))
            {
                b.Enable = true;
                continue;
            }
            if (IsConsultLockedButton(b.Id))
                b.Enable = false;
        }
    }

    /// <summary>
    /// 与引擎 <c>ConsultPendingGuard.LockedOperations</c> 对齐的办理条裁剪。
    /// VoteSubmit≡Run；不含 Urge/Consult/Acknowledge/RecallConsult。
    /// </summary>
    static bool IsConsultLockedButton(string? id) =>
        id is "Approve" or "VoteSubmit" or "Reject" or "SendBack" or "SignForward"
            or "RemoveAssignee" or "ChangeAssignee" or "AddAssignee" or "AddAssist" or "AddInform"
            or "TakeOn" or "Transfer" or "Delegate"
            or "Revise" or "Resend" or "Jump" or "Close";

    /// <summary>认领：仅 Leave=Race/GroupRace 且存在同伴打开待办时启用 TakeOn。</summary>
    void ApplyTakeOnWorkbenchState(ApprovalWorkbenchDto dto, TaskViewEntity task)
    {
        try
        {
            using var kit = _sail.UseRunSQL();
            var peers = _sail.ManagerFactory.Tasks.ListTakeOnPeersToClose(
                kit,
                task.TaskId,
                out var leaveType);
            dto.LeaveJudgeType = leaveType;
            dto.TakeOnPeerCount = peers?.Count ?? 0;

            var allow = TakeOnPeerHelper.IsTakeOnLeaveAllowed(leaveType)
                        && dto.TakeOnPeerCount > 0
                        && !AssigneeRoleHelper.IsParticipant(task.AssigneeRole);

            foreach (var b in dto.ButtonsSetting ?? [])
            {
                if (!string.Equals(b.Id, "TakeOn", StringComparison.OrdinalIgnoreCase))
                    continue;
                b.Enable = allow && b.Enable;
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "ApplyTakeOnWorkbenchState failed");
            foreach (var b in dto.ButtonsSetting ?? [])
            {
                if (string.Equals(b.Id, "TakeOn", StringComparison.OrdinalIgnoreCase))
                    b.Enable = false;
            }
        }
    }

    private static ResponseResult FromExecuted(WfExecutedResult wfResult)
    {
        if (wfResult.Status != WfExecutedStatus.Success)
        {
            var fail = ResponseResult.Error(wfResult.Message ?? "workflow execution failed");
            fail.ExtraData = new
            {
                reasonCode = wfResult.ReasonCode,
                exceptionType = wfResult.ExceptionType,
                validationCode = wfResult.ValidationCode,
                aiResponse = wfResult.AiResponse
            };
            return fail;
        }

        var result = ResponseResult.Success(wfResult.Message);
        if (!string.IsNullOrWhiteSpace(wfResult.ProcessInstanceIdStarted))
            result.NewId = wfResult.ProcessInstanceIdStarted;
        result.ExtraData = new
        {
            processInstanceId = wfResult.ProcessInstanceIdStarted,
            aiResponse = wfResult.AiResponse,
            validationCode = wfResult.ValidationCode,
            reasonCode = wfResult.ReasonCode
        };
        return result;
    }

    ResponseResult RunAdminOp(
        string opType,
        SailFlowCommandRequest? request,
        Func<FlowCommandContext, WfExecutedResult> exec)
    {
        string? account = null;
        string? display = null;
        FlowCommandContext? context = null;
        try
        {
            SailAuthIdentity.BindCreator(User, out account, out display);
            context = MapManageRunner(request);
            EnrichAdminRunner(context);
            _instanceOps.RequireSensitiveOp(User, context.ProcessId, context.Version);

            var wf = exec(context);
            var ok = wf != null && wf.Status == WfExecutedStatus.Success;
            TryWriteAdminAudit(opType, context, account, display, ok, wf?.Message);
            return FromExecuted(wf);
        }
        catch (SailUnitAccessException ex)
        {
            TryWriteAdminAudit(opType, context, account, display, false, ex.Message, "权限拒绝");
            return ResponseResult.Error(ex.Message);
        }
        catch (Exception ex)
        {
            TryWriteAdminAudit(opType, context, account, display, false, ex.Message);
            return ResponseResult.Error(ex.Message);
        }
    }

    async Task<ResponseResult> RunAdminOpAsync(
        string opType,
        SailFlowCommandRequest? request,
        Func<FlowCommandContext, Task<WfExecutedResult>> exec)
    {
        string? account = null;
        string? display = null;
        FlowCommandContext? context = null;
        try
        {
            SailAuthIdentity.BindCreator(User, out account, out display);
            context = MapManageRunner(request);
            EnrichAdminRunner(context);
            _instanceOps.RequireSensitiveOp(User, context.ProcessId, context.Version);

            var wf = await exec(context);
            var ok = wf != null && wf.Status == WfExecutedStatus.Success;
            TryWriteAdminAudit(opType, context, account, display, ok, wf?.Message);
            return FromExecuted(wf);
        }
        catch (SailUnitAccessException ex)
        {
            TryWriteAdminAudit(opType, context, account, display, false, ex.Message, "权限拒绝");
            return ResponseResult.Error(ex.Message);
        }
        catch (Exception ex)
        {
            TryWriteAdminAudit(opType, context, account, display, false, ex.Message);
            return ResponseResult.Error(ex.Message);
        }
    }

    void EnrichAdminRunner(FlowCommandContext context)
    {
        // 运维通道：引擎 Transfer 等跳过「仅本人待办」门禁（需 sailflow ≥ 0.2.12）
        context.AdminOps = true;

        if (!string.IsNullOrWhiteSpace(context.TaskId))
        {
            try
            {
                var tv = _workflowService.GetTaskView(context.TaskId);
                if (tv != null)
                {
                    if (string.IsNullOrWhiteSpace(context.ProcessInstanceId))
                        context.ProcessInstanceId = tv.ProcessInstanceId;
                    if (string.IsNullOrWhiteSpace(context.ProcessId))
                        context.ProcessId = tv.ProcessId;
                    if (string.IsNullOrWhiteSpace(context.Version))
                        context.Version = tv.Version;
                    if (string.IsNullOrWhiteSpace(context.BizPK))
                        context.BizPK = tv.BizPK;
                    if (string.IsNullOrWhiteSpace(context.BizChannel))
                        context.BizChannel = tv.BizChannel;
                    if (string.IsNullOrWhiteSpace(context.ActivityInstanceId))
                        context.ActivityInstanceId = tv.ActivityInstanceId;
                }
            }
            catch
            {
                /* ignore */
            }
        }

        if (string.IsNullOrWhiteSpace(context.ProcessId)
            && !string.IsNullOrWhiteSpace(context.ProcessInstanceId))
        {
            try
            {
                var pi = _workflowService.GetProcessInstance(context.ProcessInstanceId);
                if (pi != null)
                {
                    context.ProcessId = pi.ProcessId;
                    context.Version = string.IsNullOrWhiteSpace(context.Version) ? pi.Version : context.Version;
                    if (string.IsNullOrWhiteSpace(context.BizPK))
                        context.BizPK = pi.BizPK;
                    if (string.IsNullOrWhiteSpace(context.BizChannel))
                        context.BizChannel = pi.BizChannel;
                }
            }
            catch
            {
                /* ignore */
            }
        }
    }

    void TryWriteAdminAudit(
        string opType,
        FlowCommandContext? context,
        string? account,
        string? display,
        bool ok,
        string? result,
        string? reason = null)
    {
        try
        {
            _adminOps.Write(
                opType,
                context?.ProcessInstanceId,
                context?.ProcessId,
                account ?? "",
                display,
                ok,
                result,
                reason: reason ?? "实例运维弹窗");
        }
        catch (Exception auditEx)
        {
            _logger.LogWarning(auditEx, "Admin op audit write failed type={Type}", opType);
        }
    }
}
