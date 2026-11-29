using System.Reflection;
using Cdax.Backup;

namespace Cdax.Backup.Tests;

/// <summary>Guards the public surface: stable namespaces, no third-party references, no product coupling.</summary>
public sealed class ApiSurfaceTests
{
    private static Assembly Library => typeof(BackupRun).Assembly;

    [Fact]
    public void EveryPublicTypeIsInTheCdaxBackupNamespace()
    {
        var offenders = Library.GetExportedTypes()
            .Where(t => !(t.Namespace ?? string.Empty).StartsWith("Cdax.Backup", StringComparison.Ordinal))
            .Select(t => t.FullName)
            .ToList();

        Assert.Empty(offenders);
    }

    [Fact]
    public void TheLibraryReferencesOnlyTheDotNetFramework()
    {
        var references = Library.GetReferencedAssemblies().Select(a => a.Name ?? string.Empty).ToList();

        var offenders = references
            .Where(n => !(n.StartsWith("System", StringComparison.Ordinal) || n.StartsWith("netstandard", StringComparison.Ordinal) || n == "mscorlib"))
            .ToList();

        Assert.Empty(offenders);
    }

    [Fact]
    public void PublicTypesDoNotNameProductTerms()
    {
        string[] forbidden = ["Bazaar", "Resibo", "Soul", "AgentId"];
        var names = Library.GetExportedTypes().SelectMany(t => new[] { t.FullName ?? string.Empty }
            .Concat(t.GetMembers(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly).Select(m => m.Name)));

        Assert.DoesNotContain(names, n => forbidden.Any(f => n.Contains(f, StringComparison.OrdinalIgnoreCase)));
    }
}
