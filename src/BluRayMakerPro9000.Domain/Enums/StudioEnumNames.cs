using System.Text;

namespace BluRayMakerPro9000.Domain.Enums
{
    /// <summary>
    /// Converts the studio enums to and from the lowercase <c>snake_case</c> names the database check constraints and
    /// the JSON export use (<see cref="AssetKind.SoundEffect"/> is <c>sound_effect</c>).
    /// </summary>
    public static class StudioEnumNames
    {
        /// <summary>Returns the database name of an enum value.</summary>
        /// <exception cref="ArgumentOutOfRangeException">The value is not a defined member.</exception>
        public static string ToName<TEnum>(TEnum value)
            where TEnum : struct, Enum
        {
            string? member = Enum.GetName(value);
            if (member is null)
            {
                throw new ArgumentOutOfRangeException(nameof(value), value, $"Undefined {typeof(TEnum).Name} value.");
            }

            return ToSnakeCase(member);
        }

        /// <summary>Parses a database name (or a member name, case-insensitively) into an enum value.</summary>
        /// <exception cref="FormatException">No member has that name; the message lists the accepted names.</exception>
        public static TEnum Parse<TEnum>(string name)
            where TEnum : struct, Enum
        {
            if (TryParse(name, out TEnum value))
            {
                return value;
            }

            throw new FormatException(
                $"'{name}' is not a valid {typeof(TEnum).Name}; expected one of: {string.Join(", ", Names<TEnum>())}.");
        }

        /// <summary>Tries to parse a database name (or a member name, case-insensitively).</summary>
        public static bool TryParse<TEnum>(string? name, out TEnum value)
            where TEnum : struct, Enum
        {
            value = default;
            if (string.IsNullOrWhiteSpace(name))
            {
                return false;
            }

            string normalized = name.Trim().Replace("-", "_", StringComparison.Ordinal);
            foreach (TEnum candidate in Enum.GetValues<TEnum>())
            {
                if (string.Equals(ToName(candidate), normalized, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(Enum.GetName(candidate), normalized, StringComparison.OrdinalIgnoreCase))
                {
                    value = candidate;
                    return true;
                }
            }

            return false;
        }

        /// <summary>Lists the database names of every member, in declaration order.</summary>
        public static IReadOnlyList<string> Names<TEnum>()
            where TEnum : struct, Enum
        {
            return [.. Enum.GetValues<TEnum>().Select(ToName)];
        }

        private static string ToSnakeCase(string member)
        {
            StringBuilder builder = new(member.Length + 4);
            for (int i = 0; i < member.Length; i++)
            {
                char c = member[i];
                if (char.IsUpper(c) && i > 0)
                {
                    builder.Append('_');
                }

                builder.Append(char.ToLowerInvariant(c));
            }

            return builder.ToString();
        }
    }
}
