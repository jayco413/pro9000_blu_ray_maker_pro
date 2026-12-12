namespace BluRayMakerPro9000.Authoring.Transport
{
    /// <summary>Reads Exp-Golomb codes from an H.264 RBSP, removing emulation prevention bytes on the fly.</summary>
    internal sealed class ExpGolombReader
    {
        private readonly byte[] _data;
        private int _byte;
        private int _bit;
        private int _zeros;

        /// <summary>Starts reading at <paramref name="offset"/> (the first byte after the NAL header).</summary>
        public ExpGolombReader(byte[] data, int offset)
        {
            _data = data;
            _byte = offset;
        }

        /// <summary>Reads one ue(v) value.</summary>
        public uint ReadUnsigned()
        {
            int leadingZeros = 0;
            while (ReadBit() == 0)
            {
                leadingZeros++;
                if (leadingZeros > 31)
                {
                    throw new InvalidDataException("Invalid Exp-Golomb code in a slice header.");
                }
            }

            uint value = 0;
            for (int i = 0; i < leadingZeros; i++)
            {
                value = (value << 1) | (uint)ReadBit();
            }

            return (1u << leadingZeros) - 1 + value;
        }

        private int ReadBit()
        {
            if (_bit == 0)
            {
                // 00 00 03 -> the 03 is an emulation prevention byte, not data.
                if (_zeros >= 2 && _byte < _data.Length && _data[_byte] == 3)
                {
                    _byte++;
                    _zeros = 0;
                }

                if (_byte >= _data.Length)
                {
                    throw new InvalidDataException("The slice header runs past the end of the stream.");
                }

                _zeros = _data[_byte] == 0 ? _zeros + 1 : 0;
            }

            int bit = (_data[_byte] >> (7 - _bit)) & 1;
            if (++_bit == 8)
            {
                _bit = 0;
                _byte++;
            }

            return bit;
        }
    }
}
