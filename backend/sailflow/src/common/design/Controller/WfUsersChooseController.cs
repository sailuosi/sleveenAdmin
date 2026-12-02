using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using sailflow.utils;
using SleveenAdmin.Sailflow.Entity;
using SleveenAdmin.Sailflow.Service;
using SleveenAdmin.Sailflow.Utility;

namespace SleveenAdmin.Sailflow.Controller;

/// <summary>常用选人 · sf_users_choose（Sail Host 库位）。</summary>
[Authorize]
[Route("api/[controller]/[action]/{id?}")]
[ApiController]
public class WfUsersChooseController : ControllerBase
{
    readonly SailUsersChooseService _svc;

    public WfUsersChooseController(SailUsersChooseService svc) =>
        _svc = svc ?? throw new ArgumentNullException(nameof(svc));

    public class RecordRequest
    {
        public List<RecordItem>? Users { get; set; }
    }

    public class RecordItem
    {
        public string? UserId { get; set; }
        public string? UserName { get; set; }
    }

    /// <summary>GET api/WfUsersChoose/Frequent?top=20</summary>
    [HttpGet]
    public ResponseResult<List<SailUsersChooseEntity>> Frequent([FromQuery] int top = 20)
    {
        try
        {
            var owner = SailAuthIdentity.RequireAccount(User);
            return ResponseResult<List<SailUsersChooseEntity>>.Success(_svc.ListMine(owner, top));
        }
        catch (Exception ex)
        {
            return ResponseResult<List<SailUsersChooseEntity>>.Error(ex.Message);
        }
    }

    /// <summary>POST api/WfUsersChoose/Record · { users: [{ userId, userName }] }</summary>
    [HttpPost]
    public ResponseResult Record([FromBody] RecordRequest? body)
    {
        try
        {
            var owner = SailAuthIdentity.RequireAccount(User);
            var pairs = (body?.Users ?? [])
                .Where(u => !string.IsNullOrWhiteSpace(u.UserId))
                .Select(u => (u.UserId!.Trim(), u.UserName));
            var n = _svc.Record(owner, pairs);
            return ResponseResult.Success($"recorded {n}");
        }
        catch (Exception ex)
        {
            return ResponseResult.Error(ex.Message);
        }
    }
}
