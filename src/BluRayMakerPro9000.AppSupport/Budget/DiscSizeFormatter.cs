using System.Globalization;

namespace BluRayMakerPro9000.AppSupport.Budget
{
    /// <summary>
    /// Formats byte counts the way disc budgets are reported: decimal gigabytes (10^9 bytes, as discs and burners count;
    /// not the GiB Windows Explorer shows) with two decimals, and exact bytes.
    /// </summary>
    public static class DiscSizeFormatter
    {
        /// <summary>Bytes per decimal gigabyte.</summary>
        public const long BytesPerGigabyte = 1_000_000_000;

        /// <summary>Formats <paramref name="bytes"/> as decimal GB with two decimals, e.g. <c>23.95 GB</c>.</summary>
        public static string FormatGigabytes(long bytes)
        {
            return ((decimal)bytes / BytesPerGigabyte).ToString("0.00", CultureInfo.InvariantCulture) + " GB";
        }

        /// <summary>Formats exact bytes with thousands separators, e.g. <c>23,948,623,872 bytes</c>.</summary>
        public static string FormatBytes(long bytes)
        {
            return bytes.ToString("#,0", CultureInfo.InvariantCulture) + (Math.Abs(bytes) == 1 ? " byte" : " bytes");
        }

        /// <summary>Formats both, e.g. <c>23.95 GB (23,948,623,872 bytes)</c>.</summary>
        public static string Format(long bytes) => $"{FormatGigabytes(bytes)} ({FormatBytes(bytes)})";
    }
}
