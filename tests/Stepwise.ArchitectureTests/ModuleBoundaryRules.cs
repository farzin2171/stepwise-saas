namespace Stepwise.ArchitectureTests;

/// <summary>One broken rule, described well enough to fix without opening the file.</summary>
public sealed record BoundaryViolation(string Rule, string Message);

/// <summary>
/// The module boundary rules (constitution Principle III), expressed as a pure
/// function over a project graph so they can be tested against a synthetic
/// graph as well as the real one. The rules are the cheap part; the messages
/// are what make a failing build actionable (FR-021).
/// </summary>
public static class ModuleBoundaryRules
{
    public const string ContractsOnlyRule = "modules-talk-through-contracts";
    public const string CoreIsolationRule = "core-does-not-know-infrastructure";
    public const string HostsComposeRule = "only-hosts-reference-infrastructure";

    private const string ContractsLayer = "Contracts";
    private const string CoreLayer = "Core";
    private const string InfrastructureLayer = "Infrastructure";

    public static IReadOnlyList<BoundaryViolation> Check(IReadOnlyCollection<ProjectDescriptor> projects)
    {
        ArgumentNullException.ThrowIfNull(projects);

        var byName = projects.ToDictionary(project => project.Name, StringComparer.Ordinal);
        var violations = new List<BoundaryViolation>();

        foreach (var project in projects)
        {
            foreach (var referenceName in project.ReferencedProjectNames)
            {
                if (!byName.TryGetValue(referenceName, out var reference))
                {
                    // A reference outside src/ (there are none today). Not this rule's business.
                    continue;
                }

                violations.AddRange(CheckReference(project, reference));
            }
        }

        return violations;
    }

    private static IEnumerable<BoundaryViolation> CheckReference(ProjectDescriptor project, ProjectDescriptor reference)
    {
        var sameModule = project.IsModule
            && reference.IsModule
            && string.Equals(project.ModuleName, reference.ModuleName, StringComparison.Ordinal);

        // Rule 1: a module may reach another module only through its Contracts.
        if (project.IsModule && reference.IsModule && !sameModule && reference.Layer != ContractsLayer)
        {
            yield return new BoundaryViolation(
                ContractsOnlyRule,
                $"Module '{project.ModuleName}' must not reference module '{reference.ModuleName}' through " +
                $"'{reference.Name}'. {project.Name} ({project.RelativePath}) references {reference.Name}, which is " +
                $"the '{reference.Layer}' layer of module '{reference.ModuleName}'. A module may reference another " +
                $"module only through its Contracts project ('Stepwise.Modules.{reference.ModuleName}.Contracts').");
        }

        // Rule 2: domain logic must not know about adapters, even its own.
        if (project.Layer == CoreLayer && reference.Layer == InfrastructureLayer)
        {
            yield return new BoundaryViolation(
                CoreIsolationRule,
                $"Module '{project.ModuleName}' must not reference module '{reference.ModuleName}' this way. " +
                $"{project.Name} is a Core project and references {reference.Name}, an Infrastructure project. " +
                "Core holds domain logic and must not depend on adapters; invert the dependency with an " +
                "abstraction in Core that Infrastructure implements.");
        }

        // Rule 3: Infrastructure is wired up by a host, not borrowed by a sibling.
        if (reference.IsModule && reference.Layer == InfrastructureLayer && !project.IsWebHost && !sameModule)
        {
            yield return new BoundaryViolation(
                HostsComposeRule,
                $"Module '{reference.ModuleName}' Infrastructure must only be referenced by a host. " +
                $"{project.Name} ({project.RelativePath}) references {reference.Name}" +
                (project.IsModule ? $", crossing from module '{project.ModuleName}'" : string.Empty) +
                ". Only the ASP.NET Core host projects compose modules.");
        }
    }

    /// <summary>Formats violations for an assertion message.</summary>
    public static string Describe(IReadOnlyCollection<BoundaryViolation> violations) =>
        violations.Count == 0
            ? "No module boundary violations."
            : $"{violations.Count} module boundary violation(s):" + Environment.NewLine +
              string.Join(Environment.NewLine, violations.Select(v => $"  [{v.Rule}] {v.Message}"));
}
