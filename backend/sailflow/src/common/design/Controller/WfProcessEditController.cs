using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using sailflow.hosting;
using sailflow.utils;
using SleveenAdmin.Sailflow.Dto;
using SleveenAdmin.Sailflow.Service;
using SleveenAdmin.Sailflow.UnitScope;

namespace SleveenAdmin.Sailflow.Controller;

/// <summary>流程编辑壳：基本信息 / 表单设计 / 更多设置（元数据）+ 定义行。</summary>
[Authorize]
[Route("api/[controller]/[action]/{id?}")]
[ApiController]
public class WfProcessEditController : ControllerBase
{
    private readonly SailProcessMetaService _meta;
    private readonly SailReleaseService _release;
    private readonly SailClient _sail;

    public WfProcessEditController(
        SailProcessMetaService meta,
        SailReleaseService release,
        SailClient sail)
    {
        _meta = meta;
        _release = release;
        _sail = sail;
    }

    public class GetRequest
    {
        public string? ProcessId { get; set; }
        public string? Version { get; set; }
    }

    /// <summary>POST api/WfProcessEdit/Get · { ProcessId, Version }</summary>
    [HttpPost]
    public ResponseResult<ProcessEditBundle> Get([FromBody] GetRequest? body)
    {
        try
        {
            if (body == null || string.IsNullOrWhiteSpace(body.ProcessId))
                return ResponseResult<ProcessEditBundle>.Error("ProcessId required");
            return ResponseResult<ProcessEditBundle>.Success(
                _meta.GetBundle(body.ProcessId!, body.Version ?? "1", User));
        }
        catch (SailUnitAccessException ex)
        {
            return ResponseResult<ProcessEditBundle>.Error(ex.Message);
        }
        catch (Exception ex)
        {
            return ResponseResult<ProcessEditBundle>.Error(ex.Message);
        }
    }

    /// <summary>POST api/WfProcessEdit/Save · ProcessEditSaveRequest</summary>
    [HttpPost]
    public ResponseResult<ProcessEditBundle> Save([FromBody] ProcessEditSaveRequest? body)
    {
        try
        {
            if (body == null) return ResponseResult<ProcessEditBundle>.Error("body required");

            SailProcessAuthBag? beforeAuth = null;
            var ver = string.IsNullOrWhiteSpace(body.Version) ? "1" : body.Version!.Trim();
            if (!string.IsNullOrWhiteSpace(body.ProcessId))
                beforeAuth = SailProcessAuthStore.Read(_sail, body.ProcessId!, ver);

            var bundle = _meta.Save(body, User);

            if (!string.IsNullOrWhiteSpace(bundle.Process?.ProcessId))
            {
                var afterVer = bundle.Process.Version ?? ver;
                var after = SailProcessAuthStore.Read(_sail, bundle.Process.ProcessId, afterVer);
                _release.OnOwnershipChanged(bundle.Process.ProcessId, afterVer, beforeAuth, after);
            }

            return ResponseResult<ProcessEditBundle>.Success(bundle, "saved");
        }
        catch (SailUnitAccessException ex)
        {
            return ResponseResult<ProcessEditBundle>.Error(ex.Message);
        }
        catch (Exception ex)
        {
            return ResponseResult<ProcessEditBundle>.Error(ex.Message);
        }
    }

    public class SetDebugModeRequest
    {
        public string? ProcessId { get; set; }
        public string? Version { get; set; }
        /// <summary>true/1 = 调试；false/0 = 正常</summary>
        public bool DebugMode { get; set; }
    }

    /// <summary>POST api/WfProcessEdit/SetDebugMode · 流程定义调试开关（宿主 meta，非 BPMN）</summary>
    [HttpPost]
    public ResponseResult<object> SetDebugMode([FromBody] SetDebugModeRequest? body)
    {
        try
        {
            if (body == null || string.IsNullOrWhiteSpace(body.ProcessId))
                return ResponseResult<object>.Error("ProcessId required");
            var meta = _meta.SetDebugMode(body.ProcessId!, body.Version, body.DebugMode, User);
            return ResponseResult<object>.Success(new
            {
                meta.ProcessId,
                meta.Version,
                DebugMode = meta.DebugMode
            }, body.DebugMode ? "已开启调试模式" : "已恢复正常模式");
        }
        catch (SailUnitAccessException ex)
        {
            return ResponseResult<object>.Error(ex.Message);
        }
        catch (Exception ex)
        {
            return ResponseResult<object>.Error(ex.Message);
        }
    }
}
