namespace BluRayMakerPro9000.Authoring.Bdmv
{
    /// <summary>Constants shared by the BDMV database file writers.</summary>
    public static class BdmvFormat
    {
        /// <summary>
        /// The version written in every database file header. libbluray accepts only 0100/0200/0240/0300 and
        /// 0200 is the 2D BD-ROM version tsMuxeR writes (bdmv-file-formats.md section 0).
        /// </summary>
        public const string Version = "0200";

        /// <summary>The id_ref meaning "no object" for FirstPlay/TopMenu (bdmv-file-formats.md section 1.4).</summary>
        public const ushort NoObject = 0xFFFF;
    }
}
