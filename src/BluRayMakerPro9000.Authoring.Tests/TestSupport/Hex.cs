namespace BluRayMakerPro9000.Authoring.Tests.TestSupport
{
    /// <summary>Hex helpers for byte fixtures (whitespace and '|' separators are ignored).</summary>
    internal static class Hex
    {
        public static byte[] Parse(string hex)
        {
            string clean = new(hex.Where(Uri.IsHexDigit).ToArray());
            return Convert.FromHexString(clean);
        }

        public static string Format(ReadOnlySpan<byte> bytes) => Convert.ToHexString(bytes).ToLowerInvariant();
    }
}
