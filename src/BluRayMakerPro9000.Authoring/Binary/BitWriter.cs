namespace BluRayMakerPro9000.Authoring.Binary
{
    /// <summary>
    /// Writes big-endian bit fields, MSB first, as every BD-ROM structure is defined.
    /// </summary>
    /// <remarks>
    /// Deterministic and allocation-light: the buffer grows as needed. Fields wider than 32 bits are written with
    /// <see cref="WriteBits(ulong, int)"/>. Byte-oriented helpers require the writer to be byte aligned.
    /// </remarks>
    public sealed class BitWriter
    {
        private byte[] _buffer = new byte[256];
        private long _bitPosition;

        /// <summary>Gets the number of whole or partial bytes written so far.</summary>
        public int Length => (int)((_bitPosition + 7) / 8);

        /// <summary>Gets the current position in bits.</summary>
        public long BitPosition => _bitPosition;

        /// <summary>Gets whether the position is on a byte boundary.</summary>
        public bool IsByteAligned => (_bitPosition & 7) == 0;

        /// <summary>Writes the low <paramref name="bitCount"/> bits of <paramref name="value"/>, MSB first.</summary>
        /// <exception cref="ArgumentOutOfRangeException">The count is outside 0..64 or the value does not fit.</exception>
        public void WriteBits(ulong value, int bitCount)
        {
            if (bitCount < 0 || bitCount > 64)
            {
                throw new ArgumentOutOfRangeException(nameof(bitCount), bitCount, "A field is 0 to 64 bits wide.");
            }

            if (bitCount < 64 && (value >> bitCount) != 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(value), value, $"The value does not fit in {bitCount} bits.");
            }

            for (int i = bitCount - 1; i >= 0; i--)
            {
                WriteBit((value >> i) & 1UL);
            }
        }

        /// <summary>Writes an unsigned field of up to 32 bits.</summary>
        public void Write(uint value, int bitCount)
        {
            WriteBits(value, bitCount);
        }

        /// <summary>Writes a boolean as one bit.</summary>
        public void WriteFlag(bool value)
        {
            WriteBit(value ? 1UL : 0UL);
        }

        /// <summary>Writes <paramref name="bitCount"/> zero bits (reserved fields).</summary>
        public void WriteZeros(int bitCount)
        {
            for (int i = 0; i < bitCount; i++)
            {
                WriteBit(0);
            }
        }

        /// <summary>Writes whole bytes; the writer must be byte aligned.</summary>
        /// <exception cref="InvalidOperationException">The writer is not byte aligned.</exception>
        public void WriteBytes(ReadOnlySpan<byte> bytes)
        {
            RequireAligned();
            EnsureCapacity(Length + bytes.Length);
            bytes.CopyTo(_buffer.AsSpan((int)(_bitPosition / 8)));
            _bitPosition += bytes.Length * 8L;
        }

        /// <summary>Writes an ASCII string of exactly <paramref name="length"/> bytes.</summary>
        /// <exception cref="ArgumentException">The text is not exactly that long or not ASCII.</exception>
        public void WriteAscii(string text, int length)
        {
            if (text.Length != length || text.Any(c => c > 0x7F))
            {
                throw new ArgumentException($"Expected {length} ASCII characters, got '{text}'.", nameof(text));
            }

            WriteBytes(System.Text.Encoding.ASCII.GetBytes(text));
        }

        /// <summary>Pads with zero bits to the next byte boundary.</summary>
        public void AlignToByte()
        {
            while (!IsByteAligned)
            {
                WriteBit(0);
            }
        }

        /// <summary>Pads with zero bytes until the length reaches <paramref name="byteOffset"/>.</summary>
        /// <exception cref="InvalidOperationException">Already past that offset.</exception>
        public void PadTo(int byteOffset)
        {
            AlignToByte();
            if (Length > byteOffset)
            {
                throw new InvalidOperationException($"Already at byte {Length}, past the requested offset {byteOffset}.");
            }

            WriteZeros((byteOffset - Length) * 8);
        }

        /// <summary>Overwrites a 32-bit big-endian value at a byte offset already written (length fields).</summary>
        public void PatchUInt32(int byteOffset, uint value)
        {
            if (byteOffset < 0 || byteOffset + 4 > Length)
            {
                throw new ArgumentOutOfRangeException(nameof(byteOffset), byteOffset, "Patch outside written data.");
            }

            _buffer[byteOffset] = (byte)(value >> 24);
            _buffer[byteOffset + 1] = (byte)(value >> 16);
            _buffer[byteOffset + 2] = (byte)(value >> 8);
            _buffer[byteOffset + 3] = (byte)value;
        }

        /// <summary>Overwrites a 16-bit big-endian value at a byte offset already written.</summary>
        public void PatchUInt16(int byteOffset, ushort value)
        {
            if (byteOffset < 0 || byteOffset + 2 > Length)
            {
                throw new ArgumentOutOfRangeException(nameof(byteOffset), byteOffset, "Patch outside written data.");
            }

            _buffer[byteOffset] = (byte)(value >> 8);
            _buffer[byteOffset + 1] = (byte)value;
        }

        /// <summary>Returns a copy of the bytes written; the writer must be byte aligned.</summary>
        public byte[] ToArray()
        {
            RequireAligned();
            return _buffer.AsSpan(0, Length).ToArray();
        }

        private void WriteBit(ulong bit)
        {
            int byteIndex = (int)(_bitPosition / 8);
            EnsureCapacity(byteIndex + 1);
            if (bit != 0)
            {
                _buffer[byteIndex] |= (byte)(0x80 >> (int)(_bitPosition & 7));
            }

            _bitPosition++;
        }

        private void EnsureCapacity(int bytes)
        {
            if (bytes <= _buffer.Length)
            {
                return;
            }

            Array.Resize(ref _buffer, Math.Max(bytes, _buffer.Length * 2));
        }

        private void RequireAligned()
        {
            if (!IsByteAligned)
            {
                throw new InvalidOperationException($"The writer is at bit {_bitPosition}, not on a byte boundary.");
            }
        }
    }
}
