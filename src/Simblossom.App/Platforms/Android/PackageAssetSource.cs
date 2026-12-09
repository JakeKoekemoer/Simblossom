using Simblossom.Rendering.Assets;

namespace Simblossom.App;

/// <summary>
/// Reads files from the APK's assets ("assets/…", "audio/…", "content/…"), or from the Play asset pack's folder when the
/// art came that way. Synchronous, so it can be used while drawing.
/// </summary>
public sealed class PackageAssetSource : IAssetSource
{
    /// <summary>The asset pack's folder (<see cref="PlayAssetPacks"/>), or null when everything is inside the package.</summary>
    public string? PackFolder { get; set; }

    /// <summary>Files worth asking the length of: the ones big enough for a growing buffer to waste real memory.</summary>
    private static bool IsBig(string packagePath) => packagePath.EndsWith(".sf2", StringComparison.OrdinalIgnoreCase);

    /// <summary>The length of a package file, or -1 when Android cannot say (the file is compressed, or missing: opening it then reports which).</summary>
    private static long LengthOf(Android.Content.Res.AssetManager assets, string packagePath)
    {
        try
        {
            using var descriptor = assets.OpenFd(packagePath);
            return descriptor.Length;
        }
        catch (Java.IO.IOException)
        {
            return -1;
        }
    }

    public Stream? Open(string packagePath)
    {
        try
        {
            if (PackFolder is { } folder)
            {
                var file = Path.Combine(folder, packagePath);
                if (File.Exists(file)) return new MemoryStream(File.ReadAllBytes(file), writable: false);
            }

            // AssetManager streams are not seekable; copy to memory so readers can do what they like.
            var assets = Android.App.Application.Context.Assets!;

            // P30.6: a big file's length is asked for first, so it is read into one array of exactly that size instead of a buffer that doubles as
            // it grows (the SoundFont cost three times its size to load). Android can say it only for a file stored uncompressed, which the
            // SoundFont is (the csproj); anything else falls through to the copy below.
            long length = IsBig(packagePath) ? LengthOf(assets, packagePath) : -1;
            using var input = assets.Open(packagePath);
            if (length >= 0) return new MemoryStream(AssetStreams.ReadAll(input, length), writable: false);

            var memory = new MemoryStream();
            input.CopyTo(memory);
            memory.Position = 0;
            return memory;
        }
        catch (Java.IO.FileNotFoundException)
        {
            return null;
        }
        catch (Java.IO.IOException e)
        {
            Diagnostics.Error($"PackageAssetSource.Open({packagePath})", e);
            return null;
        }
        catch (IOException e)
        {
            Diagnostics.Error($"PackageAssetSource.Open({packagePath})", e);
            return null;
        }
    }
}
