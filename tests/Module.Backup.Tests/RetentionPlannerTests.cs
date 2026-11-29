using Cdax.Backup.Retention;

namespace Cdax.Backup.Tests;

public sealed class RetentionPlannerTests
{
    private static BackupSet Set(string id, int day) =>
        new(id, $"/backups/{id}", new DateTimeOffset(2026, 11, day, 0, 0, 0, TimeSpan.Zero), 100, $"000000010000000000{day:X8}");

    [Fact]
    public void KeepsTheNewestSetsAndDeletesTheRest()
    {
        var sets = new[] { Set("a", 1), Set("c", 3), Set("b", 2) };

        var plan = RetentionPlanner.Plan(sets, baseSetsKept: 2);

        Assert.Equal(["c", "b"], plan.Keep.Select(s => s.SetId));
        Assert.Equal(["a"], plan.Delete.Select(s => s.SetId));
    }

    [Fact]
    public void WalIsKeptFromTheOldestKeptSet()
    {
        var sets = new[] { Set("a", 1), Set("b", 2), Set("c", 3) };

        var plan = RetentionPlanner.Plan(sets, baseSetsKept: 2);

        Assert.Equal(Set("b", 2).StartWal, plan.WalKeepFrom);
    }

    [Fact]
    public void TiesOnTimeBreakBySetIdDescending()
    {
        var same = new DateTimeOffset(2026, 11, 5, 0, 0, 0, TimeSpan.Zero);
        var sets = new[]
        {
            new BackupSet("x", "/x", same, 1, "w1"),
            new BackupSet("y", "/y", same, 1, "w2"),
        };

        var plan = RetentionPlanner.Plan(sets, baseSetsKept: 1);

        Assert.Equal(["y"], plan.Keep.Select(s => s.SetId));
    }

    [Fact]
    public void RefusesToKeepZeroSets()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => RetentionPlanner.Plan([Set("a", 1)], baseSetsKept: 0));
    }

    [Fact]
    public void RefusesAnEmptySetList()
    {
        Assert.Throws<InvalidOperationException>(() => RetentionPlanner.Plan([], baseSetsKept: 1));
    }
}
