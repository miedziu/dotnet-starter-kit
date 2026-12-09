using System.Reflection;
using FSH.Framework.Core.Domain;
using Shouldly;
using Xunit;

namespace Architecture.Tests;

/// <summary>
/// Enforces the single-tenant convention this deployment relies on: the
/// framework's default is "tenant-isolated unless marked global", but every
/// entity in our own modules must be platform-wide. Marking them
/// <see cref="IGlobalEntity"/> is what stops the AI (and humans) from
/// generating tenant-aware queries for data that has no tenant dimension.
///
/// Upstream modules (Catalog, Billing, ...) are untouched and excluded: they
/// keep the default behaviour so merging upstream stays conflict-free.
/// </summary>
public sealed class GlobalEntityConventionTests
{
    /// <summary>Modules owned by this product (see AGENTS.md, zone "Own").</summary>
    private static readonly string[] OwnedModulePrefixes = ["FSH.Modules.Civic"];

    [Fact]
    public void Entities_In_Owned_Modules_Should_Be_Global()
    {
        var violations = new List<string>();

        foreach (var assembly in ModuleAssemblyDiscovery.GetModuleAssemblies())
        {
            if (!OwnedModulePrefixes.Any(prefix =>
                assembly.GetName().Name?.StartsWith(prefix, StringComparison.Ordinal) == true))
            {
                continue;
            }

            var entityTypes = assembly.GetTypes()
                .Where(t => t.IsClass && !t.IsAbstract)
                .Where(t => t.Namespace?.Contains(".Domain", StringComparison.Ordinal) == true)
                .Where(t => !t.Name.EndsWith("Event", StringComparison.Ordinal))
                .Where(t => !t.Name.EndsWith("Dto", StringComparison.Ordinal))
                .Where(t => !t.Name.EndsWith("Exception", StringComparison.Ordinal));

            foreach (var entityType in entityTypes)
            {
                if (!typeof(IGlobalEntity).IsAssignableFrom(entityType))
                {
                    violations.Add(
                        $"{entityType.FullName} must implement IGlobalEntity (this product is single-tenant; " +
                        "see AGENTS.md zone rules)");
                }
            }
        }

        violations.ShouldBeEmpty(
            "Every entity in an owned module must implement FSH.Framework.Core.Domain.IGlobalEntity. " +
            $"Violations:\n  {string.Join("\n  ", violations)}");
    }
}
