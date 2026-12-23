using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Runepawn.Architecture.Tests;

/// <summary>
/// Zasady niezależności z Docs/opis-projektu.md. Moduły serwera to osobne projekty, a moduły klienta mogą dzielić
/// jeden projekt Godota, dlatego oprócz referencji sprawdzamy też nazwy przestrzeni użyte w kodzie.
/// </summary>
internal static partial class ModuleRules
{
    private const string ContractsProject = "Runepawn.Contracts";

    [GeneratedRegex(@"\bRunepawn\s*\.\s*(Server|Client)\s*\.\s*(\w+)")]
    private static partial Regex ModuleNamespace();

    public static IReadOnlyList<string> FindViolations(string root)
    {
        var violations = new List<string>();

        foreach (var side in new[] { "Server", "Client" })
        {
            var modules = Path.Combine(root, side, "Modules");
            if (!Directory.Exists(modules)) continue;

            foreach (var module in Directory.GetDirectories(modules))
            {
                CheckReferences(root, module, project => project == ContractsProject, violations);
                CheckNamespaces(root, module, side, violations);
            }
        }

        var contracts = Path.Combine(root, "Shared", "Contracts");
        CheckReferences(root, contracts, _ => false, violations);
        foreach (var project in Files(contracts, "*.csproj"))
            if (Elements(project, "PackageReference").Any())
                violations.Add($"{Relative(root, project)}: kontrakty nie używają pakietów zewnętrznych");

        return violations;
    }

    private static void CheckReferences(string root, string directory, Func<string, bool> isAllowed, List<string> violations)
    {
        foreach (var project in Files(directory, "*.csproj"))
            foreach (var reference in Elements(project, "ProjectReference"))
            {
                var name = Path.GetFileNameWithoutExtension(reference.Replace('\\', '/'));
                if (!isAllowed(name))
                    violations.Add($"{Relative(root, project)}: niedozwolona referencja do {name}");
            }
    }

    private static void CheckNamespaces(string root, string module, string side, List<string> violations)
    {
        var name = Path.GetFileName(module);
        foreach (var file in Files(module, "*.cs"))
            foreach (Match match in ModuleNamespace().Matches(File.ReadAllText(file)))
                if (match.Groups[1].Value != side || match.Groups[2].Value != name)
                    violations.Add($"{Relative(root, file)}: moduł {name} używa {match.Value}");
    }

    private static IEnumerable<string> Elements(string project, string element) =>
        XDocument.Load(project).Descendants().Where(e => e.Name.LocalName == element)
            .Select(e => (string?)e.Attribute("Include") ?? "");

    private static IEnumerable<string> Files(string directory, string pattern) =>
        Directory.EnumerateFiles(directory, pattern, SearchOption.AllDirectories)
            .Where(f => !Path.GetRelativePath(directory, f).Split(Path.DirectorySeparatorChar)
                .Any(part => part is "bin" or "obj" or ".godot"));

    private static string Relative(string root, string path) => Path.GetRelativePath(root, path).Replace('\\', '/');
}
