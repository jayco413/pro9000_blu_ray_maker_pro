using BluRayMakerPro9000.Authoring.Binary;

namespace BluRayMakerPro9000.Authoring.Bdmv
{
    /// <summary>
    /// A 64-bit UO_mask_table: a set bit prohibits the user operation. Same layout in MPLS AppInfo, PlayItem and
    /// IG pages; libbluray ORs the active masks together (bdmv-file-formats.md section 3.9).
    /// </summary>
    /// <param name="Bits">The raw mask; bit 63 is bit index 0 (Menu Call).</param>
    public readonly record struct UoMask(ulong Bits)
    {
        /// <summary>No operation prohibited.</summary>
        public static readonly UoMask None = new(0);

        /// <summary>Returns a mask that also prohibits <paramref name="operations"/>.</summary>
        public UoMask Prohibit(params UserOperation[] operations)
        {
            ulong bits = Bits;
            foreach (UserOperation operation in operations)
            {
                bits |= 1UL << (63 - (int)operation);
            }

            return new UoMask(bits);
        }

        /// <summary>Gets whether <paramref name="operation"/> is prohibited.</summary>
        public bool IsProhibited(UserOperation operation) => (Bits & (1UL << (63 - (int)operation))) != 0;

        /// <summary>Writes the 8 mask bytes.</summary>
        public void WriteTo(BitWriter writer)
        {
            writer.WriteBits(Bits, 64);
        }
    }
}
