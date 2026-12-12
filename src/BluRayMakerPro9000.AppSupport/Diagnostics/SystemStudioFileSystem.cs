using System.Globalization;
using System.Text;

namespace BluRayMakerPro9000.AppSupport.Diagnostics
{
    /// <summary>
    /// The real file system.
    /// </summary>
    public sealed class SystemStudioFileSystem : IStudioFileSystem
    {
        /// <inheritdoc />
        public bool FileExists(string path) => File.Exists(path);

        /// <inheritdoc />
        public bool DirectoryExists(string path) => Directory.Exists(path);

        /// <inheritdoc />
        public bool CanList(string path)
        {
            try
            {
                using IEnumerator<string> entries = Directory.EnumerateFileSystemEntries(path).GetEnumerator();
                entries.MoveNext();
                return true;
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                return false;
            }
        }

        /// <inheritdoc />
        public (long SizeBytes, DateTimeOffset LastWriteTime) GetFileInfo(string path)
        {
            FileInfo info = new(path);
            return (info.Length, new DateTimeOffset(info.LastWriteTimeUtc, TimeSpan.Zero));
        }

        /// <inheritdoc />
        public IReadOnlyList<string> EnumerateFiles(string directory, string searchPattern, bool recursive)
        {
            return Directory.EnumerateFiles(directory, searchPattern, recursive ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly).ToList();
        }

        /// <inheritdoc />
        public async Task<string?> ProbeWritableAsync(string directory, CancellationToken cancellationToken)
        {
            try
            {
                Directory.CreateDirectory(directory);
                string probe = Path.Combine(directory, string.Create(CultureInfo.InvariantCulture, $".bdmaker-probe-{Guid.NewGuid():N}.tmp"));
                await File.WriteAllTextAsync(probe, "probe", cancellationToken).ConfigureAwait(false);
                File.Delete(probe);
                return null;
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                return exception.Message;
            }
        }

        /// <inheritdoc />
        public async Task WriteTextAtomicallyAsync(string path, string content, CancellationToken cancellationToken)
        {
            string full = Path.GetFullPath(path);
            Directory.CreateDirectory(Path.GetDirectoryName(full)!);
            string temporary = full + ".tmp-" + Guid.NewGuid().ToString("N", CultureInfo.InvariantCulture);
            await File.WriteAllTextAsync(temporary, content, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false), cancellationToken).ConfigureAwait(false);
            File.Move(temporary, full, overwrite: true);
        }

        /// <inheritdoc />
        public Task<string> ReadTextAsync(string path, CancellationToken cancellationToken) => File.ReadAllTextAsync(path, cancellationToken);
    }
}
