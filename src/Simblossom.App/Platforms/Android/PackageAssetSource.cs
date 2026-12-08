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
            using var input = Android.App.Application.Context.Assets!.Open(packagePath);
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
