using BluRayMakerPro9000.Authoring.Binary;

namespace BluRayMakerPro9000.Authoring.Tests.Binary
{
    public sealed class BitWriterTests
    {
        [Fact]
        public void PacksFieldsMsbFirstAcrossByteBoundaries()
        {
            BitWriter writer = new();
            writer.Write(0b101, 3);
            writer.Write(0b11, 2);
            writer.Write(0b001, 3);
            writer.Write(0xABC, 12);
            writer.Write(0x5, 4);
            Assert.Equal(new byte[] { 0xB9, 0xAB, 0xC5 }, writer.ToArray());
        }

        [Fact]
        public void WritesWideFieldsAndPatches()
        {
            BitWriter writer = new();
            writer.WriteZeros(7);
            writer.WriteBits(0x1_2345_6789UL, 33);
            Assert.Equal(new byte[] { 0x01, 0x23, 0x45, 0x67, 0x89 }, writer.ToArray());
            writer.PatchUInt16(1, 0xBEEF);
            Assert.Equal(new byte[] { 0x01, 0xBE, 0xEF, 0x67, 0x89 }, writer.ToArray());
        }

        [Fact]
        public void RejectsValuesThatDoNotFit()
        {
            BitWriter writer = new();
            Assert.Throws<ArgumentOutOfRangeException>(() => writer.Write(4, 2));
        }

        [Fact]
        public void RequiresAlignmentForByteOperations()
        {
            BitWriter writer = new();
            writer.WriteFlag(true);
            Assert.Throws<InvalidOperationException>(() => writer.WriteBytes([1]));
            Assert.Throws<InvalidOperationException>(() => writer.ToArray());
            writer.PadTo(4);
            Assert.Equal(new byte[] { 0x80, 0, 0, 0 }, writer.ToArray());
        }

        [Fact]
        public void ReaderReadsWhatWriterWrote()
        {
            BitWriter writer = new();
            writer.Write(5, 3);
            writer.WriteBits(0x1FFFFFFFFUL, 33);
            writer.Write(0x1234, 16);
            writer.AlignToByte();
            BitReader reader = new(writer.ToArray());
            Assert.Equal(5u, reader.Read(3));
            Assert.Equal(0x1FFFFFFFFUL, reader.ReadBits(33));
            Assert.Equal(0x1234u, reader.Read(16));
            Assert.Throws<InvalidDataException>(() => reader.Read(16));
        }
    }
}
