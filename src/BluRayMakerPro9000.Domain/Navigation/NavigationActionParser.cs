using System.Text.Json;
using BluRayMakerPro9000.Domain.Enums;

namespace BluRayMakerPro9000.Domain.Navigation
{
    /// <summary>
    /// Parses navigation-action JSON (<c>{"kind":"play_chapter","title":"&lt;uuid&gt;","chapter":3}</c>).
    /// </summary>
    public static class NavigationActionParser
    {
        /// <summary>Tries to parse an action; <paramref name="error"/> says what is wrong when it fails.</summary>
        public static bool TryParse(string? json, out NavigationAction? action, out string? error)
        {
            action = null;
            error = null;
            if (string.IsNullOrWhiteSpace(json))
            {
                error = "the action is empty";
                return false;
            }

            try
            {
                using JsonDocument document = JsonDocument.Parse(json);
                JsonElement root = document.RootElement;
                if (root.ValueKind != JsonValueKind.Object
                    || !root.TryGetProperty("kind", out JsonElement kindElement)
                    || kindElement.ValueKind != JsonValueKind.String)
                {
                    error = "the action is not an object with a string 'kind'";
                    return false;
                }

                if (!StudioEnumNames.TryParse(kindElement.GetString(), out NavigationActionKind kind))
                {
                    error = $"unknown action kind '{kindElement.GetString()}' (expected one of: "
                        + $"{string.Join(", ", StudioEnumNames.Names<NavigationActionKind>())})";
                    return false;
                }

                return TryBuild(kind, root, out action, out error);
            }
            catch (JsonException exception)
            {
                error = $"the action is not valid JSON ({exception.Message})";
                return false;
            }
        }

        private static bool TryBuild(NavigationActionKind kind, JsonElement root, out NavigationAction? action, out string? error)
        {
            action = null;
            error = null;
            Guid? title = ReadGuid(root, "title");
            Guid? menu = ReadGuid(root, "menu");
            int? chapter = ReadInt(root, "chapter");
            int? page = ReadInt(root, "page");
            int? stream = ReadInt(root, "stream");
            bool off = root.TryGetProperty("stream", out JsonElement streamElement)
                && streamElement.ValueKind == JsonValueKind.String
                && string.Equals(streamElement.GetString(), "off", StringComparison.Ordinal);

            string? missing = kind switch
            {
                NavigationActionKind.PlayTitle or NavigationActionKind.PlayNext when title is null => "'title' (a title id)",
                NavigationActionKind.PlayChapter when title is null || chapter is null => "'title' (a title id) and 'chapter' (a number)",
                NavigationActionKind.GoPage when menu is null || page is null => "'menu' (a menu id) and 'page' (a number)",
                NavigationActionKind.SetAudio when stream is null => "'stream' (a number)",
                NavigationActionKind.SetSubtitle when stream is null && !off => "'stream' (a number or \"off\")",
                _ => null,
            };
            if (missing is not null)
            {
                error = $"{StudioEnumNames.ToName(kind)} needs {missing}";
                return false;
            }

            action = new NavigationAction
            {
                Kind = kind,
                TitleId = title,
                ChapterNumber = chapter,
                MenuId = menu,
                PageNumber = page,
                StreamNumber = stream,
                IsSubtitleOff = off,
            };
            return true;
        }

        private static Guid? ReadGuid(JsonElement root, string name)
        {
            return root.TryGetProperty(name, out JsonElement element)
                && element.ValueKind == JsonValueKind.String
                && Guid.TryParse(element.GetString(), out Guid value)
                    ? value
                    : null;
        }

        private static int? ReadInt(JsonElement root, string name)
        {
            return root.TryGetProperty(name, out JsonElement element)
                && element.ValueKind == JsonValueKind.Number
                && element.TryGetInt32(out int value)
                    ? value
                    : null;
        }
    }
}
