using System.Reflection;

namespace Stepwise.BuildingBlocks.Observability;

/// <summary>
/// The version a deployable was built from (FR-041).
///
/// <para>
/// The value is read from the entry assembly's
/// <see cref="AssemblyInformationalVersionAttribute"/>, which the build stamps
/// from GitVersion's output — see <c>Directory.Build.props</c> and the
/// <c>build-test</c> job in <c>.github/workflows/ci.yml</c>. Reading it rather
/// than declaring it is the point: a constant in source is a number somebody
/// has to remember to change, and FR-039 forbids exactly that.
/// </para>
/// <para>
/// The .NET SDK always writes <em>some</em> informational version — by default
/// <c>1.0.0+&lt;commit sha&gt;</c> — so the attribute's presence proves nothing.
/// What proves a GitVersion stamp is the assembly metadata entry the build adds
/// alongside it. Without that marker the version is reported as unknown rather
/// than as a plausible-looking number that nobody derived.
/// </para>
/// </summary>
public static class StepwiseBuild
{
    /// <summary>
    /// The assembly metadata key the build writes when, and only when,
    /// GitVersion supplied the version.
    /// </summary>
    public const string VersionSourceKey = "Stepwise.VersionSource";

    /// <summary>
    /// Reported when the entry assembly carries no GitVersion stamp, which is
    /// the normal case for a local <c>dotnet run</c> outside CI. It is a label,
    /// not a version number, so nothing can mistake it for one.
    /// </summary>
    public const string UnknownVersion = "unknown (not built from git)";

    private static readonly string VersionValue = ReadVersion(Assembly.GetEntryAssembly());

    /// <summary>The version the running deployable was built from.</summary>
    public static string Version => VersionValue;

    /// <summary>
    /// Exposed for tests, which need to ask the question of an assembly other
    /// than the one that happens to be running the test host.
    /// </summary>
    public static string ReadVersion(Assembly? assembly)
    {
        var stamped = assembly?
            .GetCustomAttributes<AssemblyMetadataAttribute>()
            .Any(attribute => string.Equals(attribute.Key, VersionSourceKey, StringComparison.Ordinal))
            ?? false;

        if (!stamped)
        {
            return UnknownVersion;
        }

        var informational = assembly?
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?
            .InformationalVersion;

        return string.IsNullOrWhiteSpace(informational) ? UnknownVersion : informational;
    }
}
