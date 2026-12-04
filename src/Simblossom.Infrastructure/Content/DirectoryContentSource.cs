namespace Simblossom.Infrastructure.Content;

/// <summary>Reads content files from a folder on disk (tests and tools; the app reads its package instead).</summary>
public sealed class DirectoryContentSource(string folder) : IContentSource
{
    public string Folder { get; } = folder;

    public Stream? Open(string name)
    {
        string path = Path.Combine(Folder, name.Replace('/', Path.DirectorySeparatorChar));
        return File.Exists(path) ? File.OpenRead(path) : null;
    }

    /// <summary>The repo's content folder, found by walking up from <paramref name="startDirectory"/> to Simblossom.sln.</summary>
    public static DirectoryContentSource ForRepo(string? startDirectory = null)
    {
        var dir = new DirectoryInfo(startDirectory ?? AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "Simblossom.sln")))
                return new DirectoryContentSource(Path.Combine(dir.FullName, "src", "Simblossom.App", "Resources", "Raw", "content"));
            dir = dir.Parent;
        }
        throw new DirectoryNotFoundException("Could not find Simblossom.sln above " + (startDirectory ?? AppContext.BaseDirectory));
    }
}
