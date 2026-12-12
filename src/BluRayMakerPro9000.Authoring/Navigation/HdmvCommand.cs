using BluRayMakerPro9000.Authoring.Binary;

namespace BluRayMakerPro9000.Authoring.Navigation
{
    /// <summary>
    /// One 12-byte HDMV navigation command, as stored in MovieObject.bdmv and in IG button command lists.
    /// </summary>
    /// <remarks>
    /// Layout (libbluray mobj_parse.c <c>mobj_parse_cmd</c>): operand_count(3) group(2) sub_group(3) imm_op1(1)
    /// imm_op2(1) reserved(2) branch_option(4) reserved(4) compare_option(4) reserved(3) set_option(5),
    /// destination(32), source(32). Build commands with <see cref="HdmvCommands"/>.
    /// </remarks>
    /// <param name="OperandCount">Number of operands the instruction uses (0-2).</param>
    /// <param name="Group">0 branch, 1 compare, 2 set.</param>
    /// <param name="SubGroup">Sub-group within the group (for example branch: 0 goto, 1 jump, 2 play).</param>
    /// <param name="BranchOption">Opcode within a branch sub-group.</param>
    /// <param name="CompareOption">Opcode within the compare group.</param>
    /// <param name="SetOption">Opcode within a set sub-group.</param>
    /// <param name="Destination">First operand.</param>
    /// <param name="Source">Second operand.</param>
    public sealed record HdmvCommand(
        int OperandCount,
        int Group,
        int SubGroup,
        int BranchOption,
        int CompareOption,
        int SetOption,
        HdmvOperand Destination,
        HdmvOperand Source)
    {
        /// <summary>The encoded size of every command in bytes.</summary>
        public const int EncodedLength = 12;

        /// <summary>Writes the command's 12 bytes.</summary>
        public void WriteTo(BitWriter writer)
        {
            writer.Write((uint)OperandCount, 3);
            writer.Write((uint)Group, 2);
            writer.Write((uint)SubGroup, 3);
            // NOTE: I-flags are written only for operands the instruction uses (hdmv-navigation.md section 6:
            // "I-flags set only for operands that are actually used"), so unused slots stay canonical zeros.
            writer.WriteFlag(OperandCount >= 1 && Destination.IsImmediate);
            writer.WriteFlag(OperandCount >= 2 && Source.IsImmediate);
            writer.WriteZeros(2);
            writer.Write((uint)BranchOption, 4);
            writer.WriteZeros(4);
            writer.Write((uint)CompareOption, 4);
            writer.WriteZeros(3);
            writer.Write((uint)SetOption, 5);
            writer.Write(Destination.Value, 32);
            writer.Write(Source.Value, 32);
        }

        /// <summary>Returns the command's 12 bytes.</summary>
        public byte[] ToBytes()
        {
            BitWriter writer = new();
            WriteTo(writer);
            return writer.ToArray();
        }

        /// <summary>Decodes a 12-byte command (the inverse of <see cref="WriteTo"/>).</summary>
        /// <exception cref="ArgumentException">The span is not 12 bytes long.</exception>
        public static HdmvCommand Parse(ReadOnlySpan<byte> bytes)
        {
            if (bytes.Length != EncodedLength)
            {
                throw new ArgumentException($"A navigation command is {EncodedLength} bytes, got {bytes.Length}.", nameof(bytes));
            }

            BitReader reader = new(bytes.ToArray());
            int operandCount = (int)reader.Read(3);
            int group = (int)reader.Read(2);
            int subGroup = (int)reader.Read(3);
            bool immediate1 = reader.ReadFlag();
            bool immediate2 = reader.ReadFlag();
            reader.Skip(2);
            int branchOption = (int)reader.Read(4);
            reader.Skip(4);
            int compareOption = (int)reader.Read(4);
            reader.Skip(3);
            int setOption = (int)reader.Read(5);
            uint destination = reader.Read(32);
            uint source = reader.Read(32);
            return new HdmvCommand(
                operandCount,
                group,
                subGroup,
                branchOption,
                compareOption,
                setOption,
                new HdmvOperand(destination, immediate1),
                new HdmvOperand(source, immediate2));
        }
    }
}
