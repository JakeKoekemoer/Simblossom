using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Running;

// Simblossom.Benchmarks [BenchmarkDotNet arguments, e.g. --filter *Audio*]
// Reports go to artifacts\benchmarks under the repository.
var config = DefaultConfig.Instance.WithArtifactsPath(Path.Combine(Simblossom.Benchmarks.Repo.Root, "artifacts", "benchmarks"));
BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly).Run(args.Length == 0 ? ["--filter", "*"] : args, config);

namespace Simblossom.Benchmarks
{
    internal static class Repo
    {
        /// <summary>Found by walking up: BenchmarkDotNet runs from a folder of its own deep under bin.</summary>
        public static string Root { get; } = Find();

        public static string SoundFont => Path.Combine(Root, "src", "Simblossom.App", "Resources", "Raw", "audio", "GeneralUser-GS.sf2");

        public static string Content => Infrastructure.Content.DirectoryContentSource.ForRepo(AppContext.BaseDirectory).Folder;

        private static string Find()
        {
            for (var folder = new DirectoryInfo(AppContext.BaseDirectory); folder is not null; folder = folder.Parent)
                if (File.Exists(Path.Combine(folder.FullName, "Simblossom.sln"))) return folder.FullName;
            throw new InvalidOperationException("Simblossom.sln not found above " + AppContext.BaseDirectory);
        }
    }
}
