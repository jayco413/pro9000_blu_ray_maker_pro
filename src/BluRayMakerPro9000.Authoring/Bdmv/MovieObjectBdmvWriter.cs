using BluRayMakerPro9000.Authoring.Binary;
using BluRayMakerPro9000.Authoring.Navigation;

namespace BluRayMakerPro9000.Authoring.Bdmv
{
    /// <summary>
    /// Writes BDMV/MovieObject.bdmv (MOBJ).
    /// </summary>
    /// <remarks>
    /// Layout: bdmv-file-formats.md section 2 (libbluray <c>hdmv/mobj_parse.c</c>). Objects are packed back to
    /// back; their ids are their 0-based positions. No extension data.
    /// </remarks>
    public static class MovieObjectBdmvWriter
    {
        private const int ObjectsLengthOffset = 40;

        /// <summary>Serializes <paramref name="objects"/>.</summary>
        public static byte[] Write(IReadOnlyList<MovieObject> objects)
        {
            ArgumentNullException.ThrowIfNull(objects);
            if (objects.Count > 0xFFFF)
            {
                throw new ArgumentException("Too many movie objects.", nameof(objects));
            }

            BitWriter writer = new();
            writer.WriteAscii("MOBJ", 4);
            writer.WriteAscii(BdmvFormat.Version, 4);
            writer.Write(0, 32); // ExtensionData_start_address
            writer.PadTo(ObjectsLengthOffset);

            writer.Write(0, 32); // length, patched below
            writer.WriteZeros(32);
            writer.Write((uint)objects.Count, 16);
            foreach (MovieObject movieObject in objects)
            {
                writer.WriteFlag(movieObject.ResumeIntention);
                writer.WriteFlag(movieObject.MenuCallMask);
                writer.WriteFlag(movieObject.TitleSearchMask);
                writer.WriteZeros(13);
                writer.Write((uint)movieObject.Commands.Count, 16);
                foreach (HdmvCommand command in movieObject.Commands)
                {
                    command.WriteTo(writer);
                }
            }

            writer.PatchUInt32(ObjectsLengthOffset, (uint)(writer.Length - ObjectsLengthOffset - 4));
            return writer.ToArray();
        }
    }
}
