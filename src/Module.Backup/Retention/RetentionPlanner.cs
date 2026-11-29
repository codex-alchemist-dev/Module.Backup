namespace Cdax.Backup.Retention;

/// <summary>Pure retention rules. Never deletes the newest <c>baseSetsKept</c> sets.</summary>
public static class RetentionPlanner
{
    public static RetentionPlan Plan(IReadOnlyList<BackupSet> sets, int baseSetsKept)
    {
        ArgumentNullException.ThrowIfNull(sets);
        if (baseSetsKept < 1)
            throw new ArgumentOutOfRangeException(nameof(baseSetsKept), "At least one base set must be kept.");
        if (sets.Count == 0)
            throw new InvalidOperationException("Retention needs at least one base set.");

        var newestFirst = sets.OrderByDescending(s => s.TakenAt).ThenByDescending(s => s.SetId, StringComparer.Ordinal).ToList();
        var keep = newestFirst.Take(baseSetsKept).ToList();
        var delete = newestFirst.Skip(baseSetsKept).ToList();
        var walKeepFrom = keep[^1].StartWal;
        return new RetentionPlan(keep, delete, walKeepFrom);
    }
}
