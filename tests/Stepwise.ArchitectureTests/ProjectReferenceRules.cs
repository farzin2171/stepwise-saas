namespace Stepwise.ArchitectureTests;

/// <summary>
/// FR-019 to FR-022: the real project graph obeys the module boundaries, and
/// this test is what makes the rule a failing build rather than a convention.
/// </summary>
public sealed class ProjectReferenceRulesTests
{
    private static readonly IReadOnlyList<ProjectDescriptor> Projects = RepositoryLayout.LoadSourceProjects();

    [Fact]
    public void Source_projects_honour_every_module_boundary()
    {
        var violations = ModuleBoundaryRules.Check(Projects);

        Assert.True(violations.Count == 0, ModuleBoundaryRules.Describe(violations));
    }

    [Fact]
    public void The_graph_that_was_loaded_is_the_one_we_think_it_is()
    {
        // Guards against the rules passing because nothing was loaded — the
        // vacuous green that FR-016 exists to prevent, in miniature.
        Assert.Equal(13, Projects.Count);
        Assert.Equal(3, Projects.Count(project => project.IsWebHost));
        Assert.Equal(9, Projects.Count(project => project.IsModule));
    }

    [Theory]
    [InlineData("Tenants")]
    [InlineData("Users")]
    [InlineData("Authorization")]
    public void Each_module_has_its_three_layers(string moduleName)
    {
        var layers = Projects
            .Where(project => project.ModuleName == moduleName)
            .Select(project => project.Layer ?? string.Empty)
            .OrderBy(layer => layer, StringComparer.Ordinal)
            .ToArray();

        Assert.Equal(["Contracts", "Core", "Infrastructure"], layers);
    }

    [Fact]
    public void Only_the_platform_api_composes_modules()
    {
        var composers = Projects
            .Where(project => project.ReferencedProjectNames.Any(name => name.EndsWith(".Infrastructure", StringComparison.Ordinal)))
            .Where(project => !project.IsModule)
            .Select(project => project.Name)
            .ToArray();

        Assert.Equal(["Stepwise.Platform.Api"], composers);
    }
}
