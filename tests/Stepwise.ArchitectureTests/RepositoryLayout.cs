using System.Xml.Linq;

namespace Stepwise.ArchitectureTests;

/// <summary>
/// Describes one project in <c>src/</c> as read from its .csproj.
/// </summary>
public sealed record ProjectDescriptor(
    string Name,
    string RelativePath,
    bool IsWebHost,
    IReadOnlyList<string> ReferencedProjectNames)
{
    private const string ModulePrefix = "Stepwise.Modules.";

    /// <summary>"Tenants", "Users", "Authorization" — or null for a non-module project.</summary>
    public string? ModuleName =>
        Name.StartsWith(ModulePrefix, StringComparison.Ordinal)
            ? Name[ModulePrefix.Length..].Split('.')[0]
            : null;

    /// <summary>"Contracts", "Core" or "Infrastructure" — or null for a non-module project.</summary>
    public string? Layer =>
        ModuleName is null ? null : Name.Split('.').Last();

    public bool IsModule => ModuleName is not null;
}

/// <summary>
/// Reads the project graph from disk.
///
/// Deliberately reads the .csproj files rather than compiled assemblies. A
/// reference that exists but whose types are not yet used leaves no trace in
/// assembly metadata — and that is exactly the state a module is in on the day
/// someone adds a reference "to use later", which is when this rule should
/// fire, not months afterwards.
/// </summary>
public static class RepositoryLayout
{
    private const string SolutionFileName = "Stepwise.slnx";

    public static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, SolutionFileName)))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new InvalidOperationException(
            $"Could not find '{SolutionFileName}' above '{AppContext.BaseDirectory}'.");
    }

    /// <summary>
    /// Loads every project under <c>src/</c>. Test projects are not included:
    /// the rules describe how production code is allowed to be arranged, and a
    /// test project that inspects modules necessarily references them.
    /// </summary>
    public static IReadOnlyList<ProjectDescriptor> LoadSourceProjects()
    {
        var root = FindRepositoryRoot();
        var sourceDirectory = Path.Combine(root, "src");

        var projectFiles = Directory.GetFiles(sourceDirectory, "*.csproj", SearchOption.AllDirectories);

        if (projectFiles.Length == 0)
        {
            throw new InvalidOperationException($"No .csproj files found under '{sourceDirectory}'.");
        }

        return [.. projectFiles.Select(file => Describe(file, root))];
    }

    private static ProjectDescriptor Describe(string projectFile, string root)
    {
        var document = XDocument.Load(projectFile);
        var sdk = document.Root?.Attribute("Sdk")?.Value ?? string.Empty;

        var references = document
            .Descendants("ProjectReference")
            .Select(element => element.Attribute("Include")?.Value)
            .Where(include => !string.IsNullOrWhiteSpace(include))
            .Select(include => Path.GetFileNameWithoutExtension(include!.Replace('\\', '/')))
            .ToList();

        return new ProjectDescriptor(
            Name: Path.GetFileNameWithoutExtension(projectFile),
            RelativePath: Path.GetRelativePath(root, projectFile).Replace('\\', '/'),
            IsWebHost: sdk.Equals("Microsoft.NET.Sdk.Web", StringComparison.OrdinalIgnoreCase),
            ReferencedProjectNames: references);
    }
}
