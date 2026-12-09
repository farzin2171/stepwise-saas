namespace Stepwise.ArchitectureTests;

/// <summary>
/// FR-021: the failure message must name the referencing module, the referenced
/// module and the forbidden reference.
///
/// These tests feed the rules a synthetic graph rather than breaking the real
/// one, so the quality of the message is itself under test — permanently, and
/// without anyone having to remember to try a violation by hand.
/// </summary>
public sealed class FailureMessageTests
{
    private static ProjectDescriptor Module(string module, string layer, params string[] references) =>
        new(
            Name: $"Stepwise.Modules.{module}.{layer}",
            RelativePath: $"src/Platform/Modules/{module}/Stepwise.Modules.{module}.{layer}/Stepwise.Modules.{module}.{layer}.csproj",
            IsWebHost: false,
            ReferencedProjectNames: references);

    private static ProjectDescriptor Host(string name, params string[] references) =>
        new(name, $"src/{name}/{name}.csproj", IsWebHost: true, ReferencedProjectNames: references);

    [Fact]
    public void Cross_module_reference_to_a_non_contracts_project_is_reported()
    {
        ProjectDescriptor[] graph =
        [
            Module("Users", "Core", "Stepwise.Modules.Tenants.Core"),
            Module("Tenants", "Core"),
        ];

        var violation = Assert.Single(ModuleBoundaryRules.Check(graph));

        Assert.Equal(ModuleBoundaryRules.ContractsOnlyRule, violation.Rule);
        Assert.Contains("Users", violation.Message, StringComparison.Ordinal);
        Assert.Contains("Tenants", violation.Message, StringComparison.Ordinal);
        Assert.Contains("Stepwise.Modules.Tenants.Core", violation.Message, StringComparison.Ordinal);
        Assert.Contains("Stepwise.Modules.Tenants.Contracts", violation.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Cross_module_reference_through_contracts_is_allowed()
    {
        ProjectDescriptor[] graph =
        [
            Module("Users", "Core", "Stepwise.Modules.Tenants.Contracts"),
            Module("Tenants", "Contracts"),
        ];

        Assert.Empty(ModuleBoundaryRules.Check(graph));
    }

    [Fact]
    public void Core_referencing_infrastructure_is_reported()
    {
        ProjectDescriptor[] graph =
        [
            Module("Users", "Core", "Stepwise.Modules.Users.Infrastructure"),
            Module("Users", "Infrastructure"),
        ];

        var violation = Assert.Single(ModuleBoundaryRules.Check(graph));

        Assert.Equal(ModuleBoundaryRules.CoreIsolationRule, violation.Rule);
        Assert.Contains("Stepwise.Modules.Users.Core", violation.Message, StringComparison.Ordinal);
        Assert.Contains("Stepwise.Modules.Users.Infrastructure", violation.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void A_non_host_borrowing_another_modules_infrastructure_is_reported()
    {
        ProjectDescriptor[] graph =
        [
            Module("Users", "Infrastructure", "Stepwise.Modules.Tenants.Infrastructure"),
            Module("Tenants", "Infrastructure"),
        ];

        var violations = ModuleBoundaryRules.Check(graph);

        Assert.Contains(violations, v => v.Rule == ModuleBoundaryRules.HostsComposeRule);
        Assert.All(violations, v => Assert.Contains("Tenants", v.Message, StringComparison.Ordinal));
    }

    [Fact]
    public void A_host_composing_module_infrastructure_is_allowed()
    {
        ProjectDescriptor[] graph =
        [
            Host("Stepwise.Platform.Api", "Stepwise.Modules.Users.Infrastructure"),
            Module("Users", "Infrastructure"),
        ];

        Assert.Empty(ModuleBoundaryRules.Check(graph));
    }

    [Fact]
    public void Describe_lists_every_violation()
    {
        ProjectDescriptor[] graph =
        [
            Module("Users", "Core", "Stepwise.Modules.Tenants.Core"),
            Module("Tenants", "Core", "Stepwise.Modules.Users.Core"),
        ];

        var description = ModuleBoundaryRules.Describe(ModuleBoundaryRules.Check(graph));

        Assert.Contains("2 module boundary violation(s)", description, StringComparison.Ordinal);
        Assert.Contains(ModuleBoundaryRules.ContractsOnlyRule, description, StringComparison.Ordinal);
    }
}
