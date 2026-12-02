using SleveenAdmin.Sailflow.Assignee;
using SleveenAdmin.Sailflow.Entity;

namespace SleveenAdmin.Tests;

public class SurrogateMatchRulesTests
{
    static readonly Guid P1 = Guid.Parse("11111111-1111-1111-1111-111111111111");
    static readonly Guid Other = Guid.Parse("22222222-2222-2222-2222-222222222222");

    static SailSurrogateEntity Row(
        Guid id,
        Guid? processId,
        int enabled = 1,
        DateTime? start = null,
        DateTime? end = null,
        DateTime? updated = null,
        string agent = "agent1",
        string? starterDeptCodes = null) =>
        new()
        {
            Id = id,
            GrantorId = "grantor",
            AgentId = agent,
            ProcessId = processId,
            Enabled = enabled,
            StartAt = start,
            EndAt = end,
            UpdatedAt = updated,
            StarterDeptCodes = starterDeptCodes
        };

    [Fact]
    public void Disabled_Not_In_Window()
    {
        var now = DateTime.UtcNow;
        Assert.False(SurrogateMatchRules.InWindow(Row(Guid.NewGuid(), null, enabled: 0), now));
    }

    [Fact]
    public void Outside_Window_Rejected()
    {
        var now = DateTime.UtcNow;
        Assert.False(SurrogateMatchRules.InWindow(
            Row(Guid.NewGuid(), null, start: now.AddDays(1)), now));
        Assert.False(SurrogateMatchRules.InWindow(
            Row(Guid.NewGuid(), null, end: now.AddDays(-1)), now));
    }

    [Fact]
    public void Exact_ProcessId_Beats_Global()
    {
        var now = DateTime.UtcNow;
        var rows = new[]
        {
            Row(Guid.NewGuid(), null, updated: now.AddHours(-1), agent: "global-agent"),
            Row(Guid.NewGuid(), P1, updated: now.AddHours(-2), agent: "exact-agent")
        };
        var hit = SurrogateMatchRules.PickActive(rows, P1.ToString("D"), now);
        Assert.NotNull(hit);
        Assert.Equal("exact-agent", hit!.AgentId);
    }

    [Fact]
    public void Falls_Back_To_Global_When_No_Exact()
    {
        var now = DateTime.UtcNow;
        var rows = new[]
        {
            Row(Guid.NewGuid(), null, updated: now, agent: "global-agent"),
            Row(Guid.NewGuid(), Other, updated: now.AddHours(1), agent: "other-agent")
        };
        var hit = SurrogateMatchRules.PickActive(rows, P1.ToString("D"), now);
        Assert.NotNull(hit);
        Assert.Equal("global-agent", hit!.AgentId);
    }

    [Fact]
    public void Same_Scope_Takes_Latest()
    {
        var now = DateTime.UtcNow;
        var rows = new[]
        {
            Row(Guid.NewGuid(), P1, updated: now.AddDays(-2), agent: "old-agent"),
            Row(Guid.NewGuid(), P1, updated: now.AddDays(-1), agent: "new-agent")
        };
        var hit = SurrogateMatchRules.PickActive(rows, P1.ToString("D"), now);
        Assert.Equal("new-agent", hit!.AgentId);
    }

    [Fact]
    public void Dept_Scoped_Beats_Default_When_Starter_Matches()
    {
        var now = DateTime.UtcNow;
        var rows = new[]
        {
            Row(Guid.NewGuid(), P1, updated: now, agent: "default-agent"),
            Row(Guid.NewGuid(), P1, updated: now.AddHours(-1), agent: "dept-agent", starterDeptCodes: "D001")
        };
        var hit = SurrogateMatchRules.PickActive(rows, P1.ToString("D"), now, new[] { "D001" });
        Assert.Equal("dept-agent", hit!.AgentId);
    }

    [Fact]
    public void Dept_Scoped_Skipped_When_Starter_Misses()
    {
        var now = DateTime.UtcNow;
        var rows = new[]
        {
            Row(Guid.NewGuid(), null, updated: now, agent: "default-agent"),
            Row(Guid.NewGuid(), null, updated: now.AddHours(1), agent: "dept-agent", starterDeptCodes: "D001")
        };
        var hit = SurrogateMatchRules.PickActive(rows, P1.ToString("D"), now, new[] { "OTHER" });
        Assert.Equal("default-agent", hit!.AgentId);
    }

    [Fact]
    public void Self_Delegate_Detected()
    {
        Assert.True(SurrogateMatchRules.IsSelfDelegate("u1", "U1"));
        Assert.False(SurrogateMatchRules.IsSelfDelegate("u1", "u2"));
    }
}
