namespace BluRayMakerPro9000.AppSupport.Diagnostics
{
    /// <summary>
    /// The file-system questions the doctor and services ask, so tests can answer them.
    /// </summary>
    public interface IStudioFileSystem
    {
        /// <summary>Returns whether a file exists.</summary>
        bool FileExists(string path);

        /// <summary>Returns whether a directory exists.</summary>
        bool DirectoryExists(string path);

        /// <summary>Returns whether the directory's entries can be listed (read access), without opening any file.</summary>
        bool CanList(string path);

        /// <summary>Returns a file's size and last write time (metadata only; the file is not opened).</summary>
        (long SizeBytes, DateTimeOffset LastWriteTime) GetFileInfo(string path);

        /// <summary>
        /// Lists the files of a directory whose names match <paramref name="searchPattern"/> (<c>*</c> and <c>?</c>
        /// wildcards), optionally in every subdirectory too (metadata only; no file is opened).
        /// </summary>
        IReadOnlyList<string> EnumerateFiles(string directory, string searchPattern, bool recursive);

        /// <summary>Creates the directory if needed, writes and deletes a small probe file; returns the error, or <c>null</c>.</summary>
        Task<string?> ProbeWritableAsync(string directory, CancellationToken cancellationToken);

        /// <summary>Writes a text file (creating its directory), replacing it atomically.</summary>
        Task WriteTextAtomicallyAsync(string path, string content, CancellationToken cancellationToken);

        /// <summary>Reads a text file.</summary>
        Task<string> ReadTextAsync(string path, CancellationToken cancellationToken);
    }
}
