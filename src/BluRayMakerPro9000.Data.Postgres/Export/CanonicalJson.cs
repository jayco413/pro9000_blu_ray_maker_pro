using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace BluRayMakerPro9000.Data.Postgres.Export
{
    /// <summary>
    /// Writes JSON deterministically: object members sorted by ordinal name at every level, two-space indent, LF line
    /// ends and a final newline, so the same data always gives the same bytes (SAVE_FILE_GUIDELINES.md section 1).
    /// </summary>
    public static class CanonicalJson
    {
        /// <summary>Serialises <paramref name="node"/> canonically.</summary>
        public static string Write(JsonNode? node)
        {
            using MemoryStream stream = new();
            using (Utf8JsonWriter writer = new(stream, new JsonWriterOptions
            {
                Indented = true,
                NewLine = "\n",
                Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            }))
            {
                WriteNode(writer, node);
            }

            return Encoding.UTF8.GetString(stream.ToArray()) + "\n";
        }

        /// <summary>
        /// Parses JSON column text into a node for embedding; text that is not JSON is kept as a string node.
        /// </summary>
        public static JsonNode? ParseEmbedded(string? json)
        {
            if (json is null)
            {
                return null;
            }

            try
            {
                return JsonNode.Parse(json);
            }
            catch (JsonException)
            {
                return JsonValue.Create(json);
            }
        }

        private static void WriteNode(Utf8JsonWriter writer, JsonNode? node)
        {
            switch (node)
            {
                case null:
                    writer.WriteNullValue();
                    break;
                case JsonObject obj:
                    writer.WriteStartObject();
                    foreach (KeyValuePair<string, JsonNode?> member in obj.OrderBy(member => member.Key, StringComparer.Ordinal))
                    {
                        writer.WritePropertyName(member.Key);
                        WriteNode(writer, member.Value);
                    }

                    writer.WriteEndObject();
                    break;
                case JsonArray array:
                    writer.WriteStartArray();
                    foreach (JsonNode? item in array)
                    {
                        WriteNode(writer, item);
                    }

                    writer.WriteEndArray();
                    break;
                default:
                    node.WriteTo(writer);
                    break;
            }
        }
    }
}
