using System.Reflection;
using NetArchTest.Rules;

namespace Stepwise.ArchitectureTests;

/// <summary>
/// The type-level half of the boundary rules (research.md section 1).
///
/// <para>
/// These complement <see cref="ProjectReferenceRulesTests"/> rather than
/// duplicating them. The .csproj test catches a reference that exists; this one
/// catches a dependency that arrives another way — through a transitive
/// reference, or a shared build import — which a project-file scan cannot see.
/// </para>
/// <para>
/// <b>Honest status:</b> the module assemblies contain no types yet, so these
/// rules currently pass without inspecting anything. They are written now so
/// the first type added to a module is governed from its first commit rather
/// than from whenever somebody remembers. <see cref="Module_assemblies_load"/>
/// records that state explicitly, and will need updating — deliberately — when
/// the modules stop being empty.
/// </para>
/// </summary>
public sealed class TypeDependencyRulesTests
{
    private static readonly string[] ModuleNames = ["Tenants", "Users", "Authorization"];
    private static readonly string[] LayerNames = ["Contracts", "Core", "Infrastructure"];

    private static Assembly LoadModule(string module, string layer) =>
        Assembly.Load($"Stepwise.Modules.{module}.{layer}");

    [Theory]
    [InlineData("Tenants")]
    [InlineData("Users")]
    [InlineData("Authorization")]
    public void Core_types_do_not_depend_on_any_infrastructure_namespace(string module)
    {
        var forbidden = ModuleNames
            .Select(other => $"Stepwise.Modules.{other}.Infrastructure")
            .ToArray();

        var result = Types.InAssembly(LoadModule(module, "Core"))
            .Should()
            .NotHaveDependencyOnAny(forbidden)
            .GetResult();

        Assert.True(result.IsSuccessful, FailureText(result, $"{module}.Core", forbidden));
    }

    [Theory]
    [InlineData("Tenants")]
    [InlineData("Users")]
    [InlineData("Authorization")]
    public void A_module_does_not_depend_on_another_modules_internals(string module)
    {
        var forbidden = ModuleNames
            .Where(other => other != module)
            .SelectMany(other => new[]
            {
                $"Stepwise.Modules.{other}.Core",
                $"Stepwise.Modules.{other}.Infrastructure",
            })
            .ToArray();

        foreach (var layer in LayerNames)
        {
            var result = Types.InAssembly(LoadModule(module, layer))
                .Should()
                .NotHaveDependencyOnAny(forbidden)
                .GetResult();

            Assert.True(result.IsSuccessful, FailureText(result, $"{module}.{layer}", forbidden));
        }
    }

    [Fact]
    public void Module_assemblies_load()
    {
        var assemblies = ModuleNames
            .SelectMany(module => LayerNames
                .Select(layer => LoadModule(module, layer)))
            .ToArray();

        Assert.Equal(9, assemblies.Length);

        // Deliberate record of a known-vacuous state: no module has types yet,
        // so the rules above have nothing to reject. Delete this assertion in
        // the phase that gives a module its first type — the failure is the
        // reminder.
        var typeCount = assemblies.Sum(assembly => assembly.GetTypes().Length);
        Assert.Equal(0, typeCount);
    }

    private static string FailureText(NetArchTest.Rules.TestResult result, string subject, string[] forbidden) =>
        $"{subject} depends on a forbidden namespace. Forbidden: {string.Join(", ", forbidden)}. " +
        $"Offending types: {string.Join(", ", result.FailingTypeNames ?? [])}";
}
