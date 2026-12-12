using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace BluRayMakerPro9000.Cli.Infrastructure
{
    /// <summary>
    /// Writes results as human-readable lines, or as one JSON document on standard output with <c>--json</c>.
    /// </summary>
    public sealed class CliOutput
    {
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            Converters = { new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower) },
        };

        private readonly CliContext _context;

        /// <summary>Creates the output for a context and format.</summary>
        public CliOutput(CliContext context, bool json)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            IsJson = json;
        }

        /// <summary>Gets whether output is JSON.</summary>
        public bool IsJson { get; }

        /// <summary>Writes a human-readable line (ignored in JSON mode).</summary>
        public void Line(string text = "")
        {
            if (!IsJson)
            {
                _context.Out.WriteLine(text);
            }
        }

        /// <summary>Writes the JSON result (ignored in human mode).</summary>
        public void Json(object value)
        {
            if (IsJson)
            {
                _context.Out.WriteLine(JsonSerializer.Serialize(value, JsonOptions));
            }
        }

        /// <summary>Writes a warning to standard error (both modes, so JSON on standard output stays parseable).</summary>
        public void Warning(string text)
        {
            _context.Error.WriteLine($"bdmaker: warning: {text}");
        }

        /// <summary>Writes an error: to standard error, and as <c>{"ok":false,...}</c> on standard output in JSON mode.</summary>
        public void Failure(int exitCode, string message, IEnumerable<object>? details = null)
        {
            _context.Error.WriteLine($"bdmaker: error: {message}");
            if (IsJson)
            {
                _context.Out.WriteLine(JsonSerializer.Serialize(new { ok = false, exitCode, error = message, details }, JsonOptions));
            }
        }
    }
}
