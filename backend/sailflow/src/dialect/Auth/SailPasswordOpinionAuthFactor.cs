using System.Security.Claims;
using mooSQL.data;
using sailflow.hosting;
using SleveenAdmin.Foundation.Data;
using SleveenAdmin.Foundation.Security;
using SleveenAdmin.Sailflow.Utility;

namespace SleveenAdmin.Sailflow.Auth;

/// <summary>登录密码二次确认（默认因子）：查主库 SysUser + PasswordHasher。</summary>
public sealed class SailPasswordOpinionAuthFactor : ISailOpinionAuthFactor
{
    public string Name => "Password";

    public bool IsAvailable => true;

    public Task<(bool Ok, string? Error)> VerifyAsync(
        ClaimsPrincipal user,
        string? credential,
        CancellationToken ct = default)
    {
        try
        {
            var account = SailAuthIdentity.RequireAccount(user);
            if (string.IsNullOrEmpty(credential))
                return Task.FromResult<(bool, string?)>((false, "请输入登录密码"));

            var kit = DBCash.useSQL(MooSqlSetup.DefaultPosition);
            var row = kit.clear()
                .setTable("SysUser")
                .select("Su_Account,Su_Password,Su_Status")
                .where("Su_Account", account)
                .queryRow();
            if (row == null)
                return Task.FromResult<(bool, string?)>((false, "用户不存在"));

            var statusObj = row["Su_Status"];
            if (statusObj != null && statusObj != DBNull.Value && Convert.ToInt32(statusObj) != 1)
                return Task.FromResult<(bool, string?)>((false, "账号已停用"));

            var stored = Convert.ToString(row["Su_Password"]) ?? "";
            var ok = PasswordHasher.Verify(credential, stored);
            return Task.FromResult<(bool, string?)>(
                ok ? (true, null) : (false, "密码不正确"));
        }
        catch (UnauthorizedAccessException)
        {
            return Task.FromResult<(bool, string?)>((false, "未登录"));
        }
        catch (Exception ex)
        {
            return Task.FromResult<(bool, string?)>((false, ex.Message));
        }
    }
}
