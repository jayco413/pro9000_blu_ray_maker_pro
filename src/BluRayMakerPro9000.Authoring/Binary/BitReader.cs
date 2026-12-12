namespace BluRayMakerPro9000.Authoring.Binary
{
    /// <summary>
    /// Reads big-endian bit fields, MSB first; the counterpart of <see cref="BitWriter"/>.
    /// </summary>
    /// <remarks>
    /// Used to read clip information produced by other muxers (tsMuxeR) and to verify our own output.
    /// Reading past the end throws, so a truncated structure is never silently accepted.
    /// </remarks>
    public sealed class BitReader
    {
        private readonly byte[] _data;
        private long _bitPosition;

        /// <summary>Creates a reader over <paramref name="data"/> starting at byte 0.</summary>
        public BitReader(byte[] data)
        {
            _data = data ?? throw new ArgumentNullException(nameof(data));
        }

        /// <summary>Gets the total length of the data in bytes.</summary>
        public int Length => _data.Length;

        /// <summary>Gets the current byte position (the position must be byte aligned to be meaningful).</summary>
        public int BytePosition => (int)(_bitPosition / 8);

        /// <summary>Gets whether the position is on a byte boundary.</summary>
        public bool IsByteAligned => (_bitPosition & 7) == 0;

        /// <summary>Reads an unsigned field of up to 64 bits.</summary>
        /// <exception cref="ArgumentOutOfRangeException">The count is outside 0..64.</exception>
        /// <exception cref="InvalidDataException">The field runs past the end of the data.</exception>
        public ulong ReadBits(int bitCount)
        {
            if (bitCount < 0 || bitCount > 64)
            {
                throw new ArgumentOutOfRangeException(nameof(bitCount), bitCount, "A field is 0 to 64 bits wide.");
            }

            if (_bitPosition + bitCount > _data.Length * 8L)
            {
                throw new InvalidDataException(
                    $"Read of {bitCount} bits at bit {_bitPosition} runs past the end of {_data.Length} bytes.");
            }

            ulong value = 0;
            for (int i = 0; i < bitCount; i++)
            {
                int bit = (_data[_bitPosition >> 3] >> (7 - (int)(_bitPosition & 7))) & 1;
                value = (value << 1) | (uint)bit;
                _bitPosition++;
            }

            return value;
        }

        /// <summary>Reads an unsigned field of up to 32 bits.</summary>
        public uint Read(int bitCount)
        {
            if (bitCount > 32)
            {
                throw new ArgumentOutOfRangeException(nameof(bitCount), bitCount, "Use ReadBits for fields over 32 bits.");
            }

            return (uint)ReadBits(bitCount);
        }

        /// <summary>Reads one bit as a boolean.</summary>
        public bool ReadFlag()
        {
            return ReadBits(1) != 0;
        }

        /// <summary>Skips <paramref name="bitCount"/> bits.</summary>
        public void Skip(int bitCount)
        {
            if (_bitPosition + bitCount > _data.Length * 8L)
            {
                throw new InvalidDataException($"Skip of {bitCount} bits runs past the end of the data.");
            }

            _bitPosition += bitCount;
        }

        /// <summary>Moves to an absolute byte offset.</summary>
        public void SeekByte(int byteOffset)
        {
            if (byteOffset < 0 || byteOffset > _data.Length)
            {
                throw new InvalidDataException($"Offset {byteOffset} is outside the {_data.Length}-byte structure.");
            }

            _bitPosition = byteOffset * 8L;
        }

        /// <summary>Reads <paramref name="count"/> whole bytes; the reader must be byte aligned.</summary>
        public byte[] ReadBytes(int count)
        {
            if (!IsByteAligned)
            {
                throw new InvalidOperationException("ReadBytes requires a byte-aligned position.");
            }

            if (BytePosition + count > _data.Length)
            {
                throw new InvalidDataException($"Read of {count} bytes runs past the end of the data.");
            }

            byte[] result = _data.AsSpan(BytePosition, count).ToArray();
            _bitPosition += count * 8L;
            return result;
        }

        /// <summary>Reads an ASCII string of <paramref name="length"/> bytes.</summary>
        public string ReadAscii(int length)
        {
            return System.Text.Encoding.ASCII.GetString(ReadBytes(length));
        }
    }
}
