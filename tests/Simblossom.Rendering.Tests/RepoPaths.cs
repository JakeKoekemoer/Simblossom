namespace Simblossom.Rendering.Tests;

/// <summary>Finds the repo's folders from the test output directory.</summary>
public static class RepoPaths
{
    public static string Root { get; } = FindRoot();

    public static string Assets => Path.Combine(Root, "assets");

    public static IEnumerable<string> AllSvgFiles() =>
        Directory.EnumerateFiles(Assets, "*.svg", SearchOption.AllDirectories).OrderBy(p => p, StringComparer.Ordinal);

    /// <summary>Path relative to assets/, with forward slashes ("crops/lettuce_s3.svg").</summary>
    public static string Relative(string file) => Path.GetRelativePath(Assets, file).Replace('\\', '/');

    private static string FindRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "Simblossom.sln"))) return dir.FullName;
            dir = dir.Parent;
        }
        throw new InvalidOperationException("Could not find Simblossom.sln above " + AppContext.BaseDirectory);
    }
}
