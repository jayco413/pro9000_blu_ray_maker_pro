using System.IO.Enumeration;
using BluRayMakerPro9000.AppSupport.Diagnostics;

namespace BluRayMakerPro9000.AppSupport.Tests.Fakes
{
    internal sealed class FakeFileSystem : IStudioFileSystem
    {
        public HashSet<string> Files { get; } = new(StringComparer.OrdinalIgnoreCase);

        public HashSet<string> Directories { get; } = new(StringComparer.OrdinalIgnoreCase);

        public HashSet<string> Unreadable { get; } = new(StringComparer.OrdinalIgnoreCase);

        public Dictionary<string, string> NotWritable { get; } = new(StringComparer.OrdinalIgnoreCase);

        public List<string> Probed { get; } = [];

        public Dictionary<string, string> Written { get; } = new(StringComparer.OrdinalIgnoreCase);

        public Dictionary<string, long> Sizes { get; } = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>Adds a file of <paramref name="size"/> bytes and its parent directories.</summary>
        public void AddFile(string path, long size)
        {
            Files.Add(path);
            Sizes[path] = size;
            for (string? directory = Path.GetDirectoryName(path); !string.IsNullOrEmpty(directory); directory = Path.GetDirectoryName(directory))
            {
                Directories.Add(directory);
            }
        }

        public bool FileExists(string path) => Files.Contains(path) || Written.ContainsKey(path);

        public bool DirectoryExists(string path) => Directories.Contains(path);

        public bool CanList(string path) => !Unreadable.Contains(path);

        public (long SizeBytes, DateTimeOffset LastWriteTime) GetFileInfo(string path)
            => (Sizes.TryGetValue(path, out long size) ? size : 1234, new DateTimeOffset(2009, 1, 1, 0, 0, 0, TimeSpan.Zero));

        public IReadOnlyList<string> EnumerateFiles(string directory, string searchPattern, bool recursive)
        {
            string prefix = directory.TrimEnd('\\', '/') + Path.DirectorySeparatorChar;
            return Files.Where(f => f.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
                    && (recursive || string.Equals(Path.GetDirectoryName(f), prefix.TrimEnd(Path.DirectorySeparatorChar), StringComparison.OrdinalIgnoreCase))
                    && FileSystemName.MatchesSimpleExpression(searchPattern, Path.GetFileName(f)))
                .ToList();
        }

        public Task<string?> ProbeWritableAsync(string directory, CancellationToken cancellationToken)
        {
            Probed.Add(directory);
            return Task.FromResult(NotWritable.TryGetValue(directory, out string? error) ? error : null);
        }

        public Task WriteTextAtomicallyAsync(string path, string content, CancellationToken cancellationToken)
        {
            Written[path] = content;
            return Task.CompletedTask;
        }

        public Task<string> ReadTextAsync(string path, CancellationToken cancellationToken) => Task.FromResult(Written[path]);
    }
}
