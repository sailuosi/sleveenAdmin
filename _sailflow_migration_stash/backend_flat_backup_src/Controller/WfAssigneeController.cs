using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using sailflow.assignee;
using sailflow.hosting;
using sailflow.utils;
using SleveenAdmin.Sailflow.Dto;

namespace SleveenAdmin.Sailflow.Controller;

/// <summary>
/// 办理人范围预览（选人器）。路由：api/WfAssignee/{Action}
/// </summary>
[Authorize]
[Route("api/[controller]/[action]/{id?}")]
[ApiController]
public class WfAssigneeController : ControllerBase
{
    readonly SailClient _sail;

    public WfAssigneeController(SailClient sail) =>
        _sail = sail ?? throw new ArgumentNullException(nameof(sail));

    /// <summary>
    /// POST api/WfAssignee/LoadScopeCandidates
    /// 转调引擎 <see cref="IAssigneePipeline.TryLoadScopeCandidates"/>；空/AnyMan → Unconstrained。
    /// </summary>
    [HttpPost]
    public ResponseResult<LoadScopeCandidatesResultDto> LoadScopeCandidates(
        [FromBody] LoadScopeCandidatesRequest? body)
    {
        try
        {
            body ??= new LoadScopeCandidatesRequest();
            var pipeline = _sail.GetAssigneePipelineRequired();
            var scopeType = (body.ScopeType ?? "").Trim();
            var paramBag = ParseParamsObject(body.Params);
            var req = new AssigneeInvokeRequest
            {
                ProcessId = body.ProcessId ?? "",
                Version = string.IsNullOrWhiteSpace(body.Version) ? "1" : body.Version.Trim(),
                ProcessInstanceId = body.ProcessInstanceId ?? "",
                ActivityId = string.IsNullOrWhiteSpace(body.ActivityId)
                    ? "_scope_preview_"
                    : body.ActivityId.Trim()
            };

            var ok = pipeline.TryLoadScopeCandidates(
                scopeType,
                paramBag,
                req,
                out var performers,
                out var meta);

            var dto = new LoadScopeCandidatesResultDto
            {
                Ok = ok,
                Unconstrained = meta?.Unconstrained == true,
                UnregisteredType = meta?.UnregisteredType == true,
                ReasonCode = meta?.ReasonCode,
                ScopeType = meta?.ScopeType ?? scopeType,
                Candidates = []
            };

            if (performers != null)
            {
                foreach (var p in performers)
                {
                    var id = (p.UserId ?? "").Trim();
                    if (string.IsNullOrEmpty(id))
                        continue;
                    dto.Candidates.Add(new ScopeCandidateUserDto
                    {
                        UserId = id,
                        UserName = string.IsNullOrWhiteSpace(p.UserName) ? id : p.UserName.Trim()
                    });
                }
            }

            if (!ok && dto.UnregisteredType)
                return ResponseResult<LoadScopeCandidatesResultDto>.Error(
                    $"Scope type '{dto.ScopeType}' is not registered. ReasonCode={dto.ReasonCode}");

            return ResponseResult<LoadScopeCandidatesResultDto>.Success(dto);
        }
        catch (Exception ex)
        {
            return ResponseResult<LoadScopeCandidatesResultDto>.Error(ex.Message);
        }
    }

    static Dictionary<string, object> ParseParamsObject(string? json)
    {
        var dict = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(json))
            return dict;
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Object)
                return dict;
            foreach (var prop in doc.RootElement.EnumerateObject())
            {
                var v = ToClr(prop.Value);
                if (v != null)
                    dict[prop.Name] = v;
            }
        }
        catch (JsonException)
        {
            // ignore illegal json
        }
        return dict;
    }

    static object? ToClr(JsonElement el) =>
        el.ValueKind switch
        {
            JsonValueKind.String => el.GetString(),
            JsonValueKind.Number => el.TryGetInt64(out var l) ? l : el.GetDouble(),
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            JsonValueKind.Array => el.EnumerateArray().Select(ToClr).Where(x => x != null).Cast<object>().ToArray(),
            JsonValueKind.Object => el.EnumerateObject()
                .ToDictionary(p => p.Name, p => ToClr(p.Value)!, StringComparer.OrdinalIgnoreCase),
            _ => null
        };
}
