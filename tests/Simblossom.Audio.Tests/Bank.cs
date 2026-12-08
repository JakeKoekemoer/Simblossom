using MeltySynth;

namespace Simblossom.Audio.Tests;

/// <summary>The game's own SoundFont, loaded once for the tests that need real instruments.</summary>
internal static class Bank
{
    private static readonly Lazy<SoundFont> Loaded = new(() => new SoundFont(Path));

    public static string Path
    {
        get
        {
            var folder = new DirectoryInfo(AppContext.BaseDirectory);
            while (folder is not null && !File.Exists(System.IO.Path.Combine(folder.FullName, "Simblossom.sln"))) folder = folder.Parent;
            Assert.NotNull(folder);
            return System.IO.Path.Combine(folder.FullName, "src", "Simblossom.App", "Resources", "Raw", "audio", "GeneralUser-GS.sf2");
        }
    }

    public static SoundFont Font => Loaded.Value;
}
