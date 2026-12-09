using System.Reflection;
using System.Reflection.Emit;
using Stepwise.BuildingBlocks.Observability;

namespace Stepwise.UnitTests;

/// <summary>
/// FR-041: a deployable reports the version it was built from — and, just as
/// importantly, does not report a number nobody derived.
///
/// <para>
/// The .NET SDK stamps an informational version on every assembly whether or
/// not anyone asked, so the attribute's presence proves nothing. These tests
/// pin the distinction: only the marker that `Directory.Build.props` writes
/// when GitVersion actually supplied a version makes the value trustworthy.
/// They build throwaway assemblies rather than asserting against this test run,
/// so both branches are covered on a developer's machine and in CI alike.
/// </para>
/// </summary>
public sealed class BuildVersionTests
{
    private static AssemblyBuilder AssemblyWith(string? informationalVersion, bool stamped)
    {
        var name = new AssemblyName($"VersionProbe{Guid.NewGuid():N}");
        var builder = AssemblyBuilder.DefineDynamicAssembly(name, AssemblyBuilderAccess.Run);

        if (informationalVersion is not null)
        {
            builder.SetCustomAttribute(new CustomAttributeBuilder(
                typeof(AssemblyInformationalVersionAttribute).GetConstructor([typeof(string)])!,
                [informationalVersion]));
        }

        if (stamped)
        {
            builder.SetCustomAttribute(new CustomAttributeBuilder(
                typeof(AssemblyMetadataAttribute).GetConstructor([typeof(string), typeof(string)])!,
                [StepwiseBuild.VersionSourceKey, "GitVersion"]));
        }

        return builder;
    }

    [Fact]
    public void A_build_stamped_by_GitVersion_reports_its_informational_version()
    {
        var assembly = AssemblyWith("1.4.0-7+Branch.master.Sha.abc123", stamped: true);

        Assert.Equal("1.4.0-7+Branch.master.Sha.abc123", StepwiseBuild.ReadVersion(assembly));
    }

    [Fact]
    public void An_unstamped_build_reports_unknown_rather_than_the_SDK_default()
    {
        // This is the case that matters. "1.0.0+<sha>" is what the SDK writes
        // when nobody set a version, and reporting it would look exactly like a
        // real release to anyone reading a health endpoint.
        var assembly = AssemblyWith("1.0.0+0000000000000000000000000000000000000000", stamped: false);

        Assert.Equal(StepwiseBuild.UnknownVersion, StepwiseBuild.ReadVersion(assembly));
    }

    [Fact]
    public void An_assembly_with_no_informational_version_reports_unknown()
    {
        var assembly = AssemblyWith(informationalVersion: null, stamped: true);

        Assert.Equal(StepwiseBuild.UnknownVersion, StepwiseBuild.ReadVersion(assembly));
    }

    [Fact]
    public void A_missing_assembly_reports_unknown()
    {
        Assert.Equal(StepwiseBuild.UnknownVersion, StepwiseBuild.ReadVersion(null));
    }

    [Fact]
    public void The_unknown_marker_cannot_be_mistaken_for_a_version()
    {
        Assert.DoesNotContain(".", StepwiseBuild.UnknownVersion, StringComparison.Ordinal);
        Assert.Contains("unknown", StepwiseBuild.UnknownVersion, StringComparison.OrdinalIgnoreCase);
    }
}
