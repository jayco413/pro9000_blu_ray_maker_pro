using BluRayMakerPro9000.Authoring.Binary;
using BluRayMakerPro9000.Authoring.Transport;

namespace BluRayMakerPro9000.Authoring.Tests.Binary
{
    public sealed class Crc32Mpeg2Tests
    {
        [Fact]
        public void MatchesTheStandardCheckValue()
        {
            // CRC-32/MPEG-2 check value for "123456789".
            Assert.Equal(0x0376E6E7u, Crc32Mpeg2.Compute("123456789"u8));
        }

        [Fact]
        public void SectionWithItsCrcAppendedChecksToZero()
        {
            // A PSI section including its CRC_32 yields 0 (ISO/IEC 13818-1 Annex A); tsMuxeR's SIT is our sample.
            Assert.Equal(0u, Crc32Mpeg2.Compute(ProgramTables.SitSectionBytes()));
        }
    }
}
