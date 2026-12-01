using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using sailflow.utils;
using SleveenAdmin.Sailflow.Entity;
using SleveenAdmin.Sailflow.Service;
using SleveenAdmin.Sailflow.Utility;

namespace SleveenAdmin.Sailflow.Controller;

/// <summary>发起收藏 / 最近发起 · sf_process_favorite</summary>
[Authorize]
[Route("api/[controller]/[action]/{id?}")]
[ApiController]
public class WfProcessFavoriteController : ControllerBase
{
    readonly SailProcessFavoriteService _svc;

    public WfProcessFavoriteController(SailProcessFavoriteService svc) =>
        _svc = svc ?? throw new ArgumentNullException(nameof(svc));

    public class FavoriteBody
    {
        public string? ProcessId { get; set; }
        public string? ProcessName { get; set; }
        public string? UnitId { get; set; }
    }

    /// <summary>GET api/WfProcessFavorite/List</summary>
    [HttpGet]
    public ResponseResult<List<SailProcessFavoriteEntity>> List()
    {
        try
        {
            var user = SailAuthIdentity.RequireAccount(User);
            return ResponseResult<List<SailProcessFavoriteEntity>>.Success(_svc.ListMine(user));
        }
        catch (Exception ex)
        {
            return ResponseResult<List<SailProcessFavoriteEntity>>.Error(ex.Message);
        }
    }

    /// <summary>POST api/WfProcessFavorite/Add</summary>
    [HttpPost]
    public ResponseResult<SailProcessFavoriteEntity> Add([FromBody] FavoriteBody? body)
    {
        try
        {
            if (body == null || string.IsNullOrWhiteSpace(body.ProcessId))
                return ResponseResult<SailProcessFavoriteEntity>.Error("ProcessId required");
            var user = SailAuthIdentity.RequireAccount(User);
            return ResponseResult<SailProcessFavoriteEntity>.Success(
                _svc.Add(user, body.ProcessId!, body.ProcessName, body.UnitId),
                "added");
        }
        catch (Exception ex)
        {
            return ResponseResult<SailProcessFavoriteEntity>.Error(ex.Message);
        }
    }

    /// <summary>POST api/WfProcessFavorite/Remove</summary>
    [HttpPost]
    public ResponseResult Remove([FromBody] FavoriteBody? body)
    {
        try
        {
            if (body == null || string.IsNullOrWhiteSpace(body.ProcessId))
                return ResponseResult.Error("ProcessId required");
            var user = SailAuthIdentity.RequireAccount(User);
            return _svc.Remove(user, body.ProcessId!, body.UnitId)
                ? ResponseResult.Success("removed")
                : ResponseResult.Error("not found");
        }
        catch (Exception ex)
        {
            return ResponseResult.Error(ex.Message);
        }
    }

    /// <summary>GET api/WfProcessFavorite/Recent?top=8</summary>
    [HttpGet]
    public ResponseResult<List<SailRecentStartItem>> Recent([FromQuery] int top = 8)
    {
        try
        {
            var user = SailAuthIdentity.RequireAccount(User);
            return ResponseResult<List<SailRecentStartItem>>.Success(_svc.ListRecent(user, top));
        }
        catch (Exception ex)
        {
            return ResponseResult<List<SailRecentStartItem>>.Error(ex.Message);
        }
    }
}
