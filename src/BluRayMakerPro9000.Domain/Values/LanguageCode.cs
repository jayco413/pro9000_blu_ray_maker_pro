namespace BluRayMakerPro9000.Domain.Values
{
    /// <summary>
    /// An ISO 639-2 three-letter language code in lowercase (for example <c>eng</c>), as Blu-ray stream attributes
    /// and the database's <c>ck_*_language_code</c> constraints require.
    /// </summary>
    public readonly record struct LanguageCode
    {
        private LanguageCode(string value)
        {
            Value = value;
        }

        /// <summary>Gets "undetermined" (<c>und</c>).</summary>
        public static LanguageCode Undetermined => new("und");

        /// <summary>Gets the three-letter code.</summary>
        public string Value { get; }

        /// <summary>Parses a code; surrounding white space is ignored and letters are lower-cased.</summary>
        /// <exception cref="FormatException">The text is not three ASCII letters.</exception>
        public static LanguageCode Parse(string text)
        {
            return TryParse(text, out LanguageCode code)
                ? code
                : throw new FormatException($"'{text}' is not an ISO 639-2 language code (three letters, e.g. eng).");
        }

        /// <summary>Tries to parse a code.</summary>
        public static bool TryParse(string? text, out LanguageCode code)
        {
            code = default;
            if (text is null)
            {
                return false;
            }

            string trimmed = text.Trim();
            if (trimmed.Length != 3 || !trimmed.All(char.IsAsciiLetter))
            {
                return false;
            }

            code = new LanguageCode(trimmed.ToLowerInvariant());
            return true;
        }

        /// <inheritdoc />
        public override string ToString()
        {
            return Value ?? string.Empty;
        }
    }
}
