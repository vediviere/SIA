namespace SIA.ArchitectureTests;

/// <summary>
/// ADR-03: el filtro global de tenant solo se ignora en la capa Infrastructure y con un comentario
/// que cite el ADR, para que cada excepción quede justificada y revisable.
/// </summary>
public class TenantFilterRulesTests
{
    [Fact]
    public void IgnoreQueryFilters_should_only_be_used_in_infrastructure_with_an_ADR03_comment()
    {
        var root = FindRepositoryRoot();
        var violations = new List<string>();

        var sourceFiles = Directory
            .GetFiles(Path.Combine(root, "src"), "*.cs", SearchOption.AllDirectories)
            .Where(path => !IsBuildOutput(path) && !IsTestProject(path));

        foreach (var file in sourceFiles)
        {
            var lines = File.ReadAllLines(file);

            for (var index = 0; index < lines.Length; index++)
            {
                var line = lines[index].Trim();

                if (!line.Contains("IgnoreQueryFilters", StringComparison.Ordinal) || line.StartsWith("//", StringComparison.Ordinal))
                {
                    continue;
                }

                var relativePath = Path.GetRelativePath(root, file);

                if (!IsInfrastructure(file))
                {
                    violations.Add($"{relativePath}:{index + 1} usa IgnoreQueryFilters fuera de la capa Infrastructure.");
                    continue;
                }

                if (!HasAdrComment(lines, index))
                {
                    violations.Add($"{relativePath}:{index + 1} usa IgnoreQueryFilters sin un comentario que cite ADR-03.");
                }
            }
        }

        Assert.Empty(violations);
    }

    private static bool HasAdrComment(string[] lines, int index)
    {
        for (var previous = index - 1; previous >= Math.Max(0, index - 4); previous--)
        {
            var line = lines[previous].Trim();

            if (line.StartsWith("//", StringComparison.Ordinal) && line.Contains("ADR-03", StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsInfrastructure(string path)
    {
        return path.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
            .Any(segment => segment.EndsWith(".Infrastructure", StringComparison.Ordinal));
    }

    private static bool IsTestProject(string path)
    {
        return path.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
            .Any(segment => segment.EndsWith(".Tests", StringComparison.Ordinal));
    }

    private static bool IsBuildOutput(string path)
    {
        var segments = path.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        return segments.Contains("bin") || segments.Contains("obj");
    }

    private static string FindRepositoryRoot()
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory);

        while (current is not null)
        {
            if (File.Exists(Path.Combine(current.FullName, "SIA.Platform.slnx")))
            {
                return current.FullName;
            }

            current = current.Parent;
        }

        throw new DirectoryNotFoundException("No se encontró la raíz del repositorio SIA.");
    }
}
