using Simblossom.Rendering.Assets;

namespace Simblossom.App;

/// <summary>Reads files from the APK's assets ("assets/…", "content/…"). Synchronous, so it can be used while drawing.</summary>
public sealed class PackageAssetSource : IAssetSource
{
    public Stream? Open(string packagePath)
    {
        try
        {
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
    }
}
