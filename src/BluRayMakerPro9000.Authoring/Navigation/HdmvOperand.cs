namespace BluRayMakerPro9000.Authoring.Navigation
{
    /// <summary>
    /// One operand of an HDMV navigation command: an immediate value, a general purpose register (GPR) or a player
    /// status register (PSR).
    /// </summary>
    /// <remarks>
    /// Encoding (libbluray hdmv_vm.c, <c>_fetch_operand</c>): an immediate is the 32-bit value with the command's
    /// imm flag set; a register is its number with the imm flag clear, PSRs having bit 31 set
    /// (<c>0x80000000 | n</c>). GPRs are 0-4095, PSRs 0-127.
    /// </remarks>
    public readonly record struct HdmvOperand(uint Value, bool IsImmediate)
    {
        /// <summary>
        /// The empty operand used for unused slots: value 0 with the I-flag clear, which is exactly what an unused
        /// operand decodes to (see <see cref="HdmvCommand.WriteTo"/>).
        /// </summary>
        public static readonly HdmvOperand None = new(0, false);

        /// <summary>An immediate value.</summary>
        public static HdmvOperand Immediate(uint value) => new(value, true);

        /// <summary>General purpose register <paramref name="number"/> (0-4095).</summary>
        /// <exception cref="ArgumentOutOfRangeException">The register does not exist.</exception>
        public static HdmvOperand Gpr(int number)
        {
            if (number is < 0 or > 4095)
            {
                throw new ArgumentOutOfRangeException(nameof(number), number, "GPRs are numbered 0-4095.");
            }

            return new HdmvOperand((uint)number, false);
        }

        /// <summary>Player status register <paramref name="number"/> (0-127).</summary>
        /// <exception cref="ArgumentOutOfRangeException">The register does not exist.</exception>
        public static HdmvOperand Psr(int number)
        {
            if (number is < 0 or > 127)
            {
                throw new ArgumentOutOfRangeException(nameof(number), number, "PSRs are numbered 0-127.");
            }

            return new HdmvOperand(0x80000000u | (uint)number, false);
        }
    }
}
