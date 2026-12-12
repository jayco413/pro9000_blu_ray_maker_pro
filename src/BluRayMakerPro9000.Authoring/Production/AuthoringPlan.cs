using System.Text.Json;
using System.Text.Json.Serialization;

namespace BluRayMakerPro9000.Authoring.Production
{
    /// <summary>
    /// The disc build plan (<c>disc-plan.json</c>): every title with its clip and chapters, and every menu with its
    /// rendered artwork and button actions. A production's menu renderer writes it from the project definition, so the
    /// menus and the chapter marks always come from the same chapter list.
    /// </summary>
    /// <param name="Format">Always <c>bluray-studio-disc-plan</c>.</param>
    /// <param name="SchemaVersion">Always 1.</param>
    /// <param name="DiscTitle">Disc title (META/DL and the report).</param>
    /// <param name="VolumeLabel">UDF volume label of the image.</param>
    /// <param name="TopMenu">Index into <paramref name="Menus"/> of the top menu.</param>
    /// <param name="Titles">Index titles in title-number order (title n = element n-1).</param>
    /// <param name="Menus">Menus in menu-index order.</param>
    /// <param name="InFilmMenu">The always-on in-film menu button of every title (ADR-0004), or null for none.</param>
    public sealed record AuthoringPlan(
        string Format,
        int SchemaVersion,
        string DiscTitle,
        string VolumeLabel,
        int TopMenu,
        IReadOnlyList<PlanTitle> Titles,
        IReadOnlyList<PlanMenu> Menus,
        PlanInFilmMenu? InFilmMenu = null)
    {
        /// <summary>The <see cref="Format"/> value.</summary>
        public const string FormatName = "bluray-studio-disc-plan";

        private static readonly JsonSerializerOptions Options = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            ReadCommentHandling = JsonCommentHandling.Skip,
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        };

        /// <summary>Parses a plan; throws <see cref="InvalidDataException"/> when it is not a schema-1 plan.</summary>
        public static AuthoringPlan Parse(string json)
        {
            AuthoringPlan plan = JsonSerializer.Deserialize<AuthoringPlan>(json, Options)
                ?? throw new InvalidDataException("The plan is empty.");
            if (plan.Format != FormatName || plan.SchemaVersion != 1)
            {
                throw new InvalidDataException($"Not a {FormatName} schema 1 file (format '{plan.Format}', schema {plan.SchemaVersion}).");
            }

            return plan;
        }

        /// <summary>Serializes a plan (tests and tools).</summary>
        public string ToJson() => JsonSerializer.Serialize(this, Options);
    }

    /// <summary>One title of the plan.</summary>
    /// <param name="Id">Stable id, e.g. <c>harbor-lights</c> or <c>x-harbor-lights-trailer</c>.</param>
    /// <param name="Label">Display name.</param>
    /// <param name="Clip">tsMuxeR output folder stem: the clip is <c>&lt;clips&gt;/&lt;Clip&gt;_bd/BDMV</c>.</param>
    /// <param name="AudioStreams">Primary audio streams the title must carry (stream 1 is the default).</param>
    /// <param name="SubtitleStreams">PG streams the title must carry, in the menu's language order (0 for none).</param>
    /// <param name="Chapters">Chapters (chapter 1 at 0 s); extras usually have only chapter 1.</param>
    public sealed record PlanTitle(
        string Id,
        string Label,
        string Clip,
        int AudioStreams,
        int SubtitleStreams,
        IReadOnlyList<PlanChapter> Chapters);

    /// <summary>One chapter.</summary>
    /// <param name="N">1-based chapter number.</param>
    /// <param name="TimeS">Start in seconds from the start of the title.</param>
    /// <param name="Label">Menu label.</param>
    public sealed record PlanChapter(int N, double TimeS, string Label);

    /// <summary>One menu: a looping (or still) menu clip with its IG pages.</summary>
    /// <param name="Id">Stable id, e.g. <c>main</c> or <c>film-harbor-lights</c>.</param>
    /// <param name="Video">H.264 elementary stream of the background (1080i29.97, no B-frames), relative to the plan.</param>
    /// <param name="Audio">AC-3 elementary stream of the menu music, relative to the plan.</param>
    /// <param name="Still">True: hold the last picture (infinite still) instead of looping the clip.</param>
    /// <param name="Pages">IG pages; page 0 first.</param>
    public sealed record PlanMenu(string Id, string Video, string Audio, bool Still, IReadOnlyList<PlanPage> Pages);

    /// <summary>One IG page.</summary>
    /// <param name="Id">page_id.</param>
    /// <param name="DefaultButton">default_selected_button_id_ref (0xFFFF: PSR10 decides).</param>
    /// <param name="Buttons">Buttons, labels and indicators.</param>
    public sealed record PlanPage(int Id, int DefaultButton, IReadOnlyList<PlanButton> Buttons);

    /// <summary>One IG button (selectable, a label or a state indicator).</summary>
    /// <param name="Id">button_id, unique per disc.</param>
    /// <param name="Name">Readable name (report only).</param>
    /// <param name="X">Left edge.</param>
    /// <param name="Y">Top edge.</param>
    /// <param name="Width">Image width.</param>
    /// <param name="Height">Image height.</param>
    /// <param name="Normal">Raw RGBA (straight alpha) normal image, relative to the plan.</param>
    /// <param name="Selected">Raw RGBA selected image (may name the same file as another state).</param>
    /// <param name="Activated">Raw RGBA activated image.</param>
    /// <param name="Up">Up neighbour (own id for none).</param>
    /// <param name="Down">Down neighbour.</param>
    /// <param name="Left">Left neighbour.</param>
    /// <param name="Right">Right neighbour.</param>
    /// <param name="Action">What activating the button does.</param>
    /// <param name="Group">Overlap group key (buttons sharing it on a page share a BOG), or null.</param>
    /// <param name="GroupDefault">Default valid button of its group.</param>
    /// <param name="AutoAction">Activates on selection.</param>
    public sealed record PlanButton(
        int Id,
        string Name,
        int X,
        int Y,
        int Width,
        int Height,
        string Normal,
        string Selected,
        string Activated,
        int Up,
        int Down,
        int Left,
        int Right,
        PlanAction Action,
        int? Group = null,
        bool GroupDefault = false,
        bool AutoAction = false);

    /// <summary>
    /// A button action. <paramref name="Type"/> is one of playTitle (title), playChapter (title, chapter), showPage
    /// (page, button?), showMenu (menu, button?), selectOption (register, value, on, off), syncOptions (options,
    /// fallback), restorePage (the hidden auto-action button that brings back the stored page after a
    /// menu-clip loop) or none.
    /// </summary>
    /// <param name="Type">Action type.</param>
    /// <param name="Title">Title number.</param>
    /// <param name="Chapter">Chapter number.</param>
    /// <param name="Page">Page id.</param>
    /// <param name="Menu">Menu index.</param>
    /// <param name="Button">Button to select on arrival.</param>
    /// <param name="Register">Choice register.</param>
    /// <param name="Value">Choice value.</param>
    /// <param name="On">"Chosen" indicator to enable.</param>
    /// <param name="Off">"Not chosen" indicators to enable.</param>
    /// <param name="Options">Options of a sync button.</param>
    /// <param name="Fallback">Fallback focus of a sync button.</param>
    public sealed record PlanAction(
        string Type,
        int? Title = null,
        int? Chapter = null,
        int? Page = null,
        int? Menu = null,
        int? Button = null,
        int? Register = null,
        uint? Value = null,
        int? On = null,
        IReadOnlyList<int>? Off = null,
        IReadOnlyList<PlanOption>? Options = null,
        int? Fallback = null);

    /// <summary>One option of a syncOptions action.</summary>
    /// <param name="Register">Choice register.</param>
    /// <param name="Value">Option value.</param>
    /// <param name="On">"Chosen" indicator.</param>
    /// <param name="Focus">Button to select when chosen, or null.</param>
    public sealed record PlanOption(int Register, uint Value, int On, int? Focus = null);

    /// <summary>
    /// The in-film menu of every title (ADR-0004): a hidden Idle button and a Menu button whose selected state shows
    /// the hint image. The hint images come per graphics plane; <c>bdmaker disc inject-ig</c> picks the one matching
    /// each title's video format and aspect ratio.
    /// </summary>
    /// <param name="IdleButton">Button id of Idle (must not be a menu button id).</param>
    /// <param name="MenuButton">Button id of Menu.</param>
    /// <param name="IntervalS">Acquisition Point spacing in seconds (between chapter marks).</param>
    /// <param name="Hints">Hint artwork per plane.</param>
    public sealed record PlanInFilmMenu(int IdleButton, int MenuButton, double IntervalS, IReadOnlyList<PlanHint> Hints);

    /// <summary>The "OK: Menu" hint for one graphics plane.</summary>
    /// <param name="PlaneWidth">IG plane width (720, 1280 or 1920).</param>
    /// <param name="PlaneHeight">IG plane height (480, 576, 720 or 1080).</param>
    /// <param name="Aspect">Display aspect ratio of the video, <c>4:3</c> or <c>16:9</c> (matters for SD only).</param>
    /// <param name="Image">Raw RGBA (straight alpha), relative to the plan.</param>
    /// <param name="Width">Image width.</param>
    /// <param name="Height">Image height.</param>
    /// <param name="X">Left edge on the plane.</param>
    /// <param name="Y">Top edge on the plane.</param>
    public sealed record PlanHint(int PlaneWidth, int PlaneHeight, string Aspect, string Image, int Width, int Height, int X, int Y);
}
