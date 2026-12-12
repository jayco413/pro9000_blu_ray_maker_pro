namespace BluRayMakerPro9000.Authoring.Bdmv
{
    /// <summary>
    /// Assembles the BDMV database files into disc-relative paths, including the BACKUP copies and the empty
    /// directories of the standard tree (same skeleton tsMuxeR creates: AUXDATA, BDJO, JAR, META, CERTIFICATE).
    /// </summary>
    /// <remarks>
    /// BACKUP holds copies of index.bdmv, MovieObject.bdmv, every playlist and every clip info file; libbluray falls
    /// back to them when a primary fails to parse. sound.bdmv has no backup copy (bdmv-file-formats.md section 0).
    /// Stream files (.m2ts) are not part of the set; the caller writes them to <see cref="StreamDirectory"/>.
    /// </remarks>
    public sealed class BdmvFileSet
    {
        /// <summary>The directory stream files go to.</summary>
        public const string StreamDirectory = "BDMV/STREAM";

        private readonly SortedDictionary<string, byte[]> _files = new(StringComparer.Ordinal);

        /// <summary>Creates the file set.</summary>
        /// <param name="index">index.bdmv bytes.</param>
        /// <param name="movieObjects">MovieObject.bdmv bytes.</param>
        /// <param name="playlists">Playlist bytes by mpls number.</param>
        /// <param name="clipInfos">CLPI bytes by 5-digit clip name.</param>
        /// <param name="sound">sound.bdmv bytes, or null for a disc without button sounds.</param>
        public BdmvFileSet(
            byte[] index,
            byte[] movieObjects,
            IReadOnlyDictionary<ushort, byte[]> playlists,
            IReadOnlyDictionary<string, byte[]> clipInfos,
            byte[]? sound)
        {
            ArgumentNullException.ThrowIfNull(index);
            ArgumentNullException.ThrowIfNull(movieObjects);
            ArgumentNullException.ThrowIfNull(playlists);
            ArgumentNullException.ThrowIfNull(clipInfos);

            AddWithBackup("index.bdmv", index);
            AddWithBackup("MovieObject.bdmv", movieObjects);
            foreach (KeyValuePair<ushort, byte[]> playlist in playlists)
            {
                AddWithBackup($"PLAYLIST/{playlist.Key:D5}.mpls", playlist.Value);
            }

            foreach (KeyValuePair<string, byte[]> clip in clipInfos)
            {
                if (clip.Key.Length != 5 || !clip.Key.All(char.IsAsciiDigit))
                {
                    throw new ArgumentException($"Clip names are 5 digits, got '{clip.Key}'.", nameof(clipInfos));
                }

                AddWithBackup($"CLIPINF/{clip.Key}.clpi", clip.Value);
            }

            if (sound is not null)
            {
                _files["BDMV/AUXDATA/sound.bdmv"] = sound;
            }
        }

        /// <summary>Gets the files by disc-relative path ('/' separated).</summary>
        public IReadOnlyDictionary<string, byte[]> Files => _files;

        /// <summary>Gets every directory of the standard tree, including empty ones.</summary>
        public static IReadOnlyList<string> Directories { get; } =
        [
            "BDMV",
            "BDMV/AUXDATA",
            "BDMV/BACKUP",
            "BDMV/BACKUP/BDJO",
            "BDMV/BACKUP/CLIPINF",
            "BDMV/BACKUP/JAR",
            "BDMV/BACKUP/PLAYLIST",
            "BDMV/BDJO",
            "BDMV/CLIPINF",
            "BDMV/JAR",
            "BDMV/META",
            "BDMV/PLAYLIST",
            StreamDirectory,
            "CERTIFICATE",
            "CERTIFICATE/BACKUP",
        ];

        private void AddWithBackup(string relativeToBdmv, byte[] data)
        {
            _files["BDMV/" + relativeToBdmv] = data;
            _files["BDMV/BACKUP/" + relativeToBdmv] = data;
        }
    }
}
