using BluRayMakerPro9000.Authoring.Bdmv;
using BluRayMakerPro9000.Authoring.Navigation;

namespace BluRayMakerPro9000.Authoring.Graphics
{
    /// <summary>
    /// The always-on in-film menu IG of a title (ADR-0004): one page with a hidden "Idle" button and a "Menu" button.
    /// </summary>
    /// <remarks>
    /// <para>Idle is a real 8x8 object of fully transparent pixels in all three states. libbluray takes no key input
    /// until a button object has been drawn (graphics_controller.c <c>ig_drawn</c>); an object id of 0xFFFF would leave
    /// VLC/Kodi deaf to the arrows. OK on Idle runs no command. Every arrow from Idle selects Menu.</para>
    /// <para>Menu's normal state is a transparent object of the hint's size (all three states of a button share one
    /// size); selected and activated show the hint. Every arrow from Menu returns to Idle; OK runs the commands a title
    /// object runs after its playlist ends (<see cref="NavigationCompiler.ReturnToMenuCommands"/>).</para>
    /// <para>The page's default_selected_button is 0xFFFF so the player keeps PSR10: libbluray re-initialises the page
    /// on every complete display set (bluray.c <c>GC_CTRL_INIT_MENU</c>) and only a page default would reset the
    /// selection to Idle. Idle is the first button of the first BOG, which is also what the "first valid button" rule
    /// picks when PSR10 holds nothing of this page. No time-outs are used (selection_time_out_pts would auto-activate;
    /// libbluray implements neither selection nor composition time-outs). The page masks no user operation, so audio,
    /// subtitle, chapter and trick-play keys keep working.</para>
    /// </remarks>
    public static class InFilmMenuGraphics
    {
        /// <summary>Size of the transparent Idle object.</summary>
        public const int IdleSize = 8;

        /// <summary>Builds the Epoch Start display set.</summary>
        /// <param name="artwork">Plane, hint image and button ids.</param>
        /// <param name="menuCommands">Commands of the Menu button.</param>
        /// <exception cref="ArgumentException">The hint does not fit the plane or the ids clash.</exception>
        public static IgDisplaySet Build(InFilmMenuArtwork artwork, IReadOnlyList<HdmvCommand> menuCommands)
        {
            ArgumentNullException.ThrowIfNull(artwork);
            ArgumentNullException.ThrowIfNull(menuCommands);
            if (artwork.IdleButtonId == artwork.MenuButtonId)
            {
                throw new ArgumentException("The Idle and Menu buttons need different ids.", nameof(artwork));
            }

            if (artwork.HintX + artwork.Hint.Width > artwork.Width || artwork.HintY + artwork.Hint.Height > artwork.Height
                || artwork.Hint.Width < IdleSize || artwork.Hint.Height < IdleSize)
            {
                throw new ArgumentException($"The {artwork.Hint.Width}x{artwork.Hint.Height} hint at ({artwork.HintX},{artwork.HintY}) does not fit the {artwork.Width}x{artwork.Height} plane.", nameof(artwork));
            }

            RgbaImage idle = Transparent(IdleSize, IdleSize);
            RgbaImage menuNormal = Transparent(artwork.Hint.Width, artwork.Hint.Height);
            ushort idleId = artwork.IdleButtonId;
            ushort menuId = artwork.MenuButtonId;

            // Idle sits in the hint's top-right corner, inside the same title-safe area.
            ushort idleX = (ushort)(artwork.HintX + artwork.Hint.Width - IdleSize);
            List<ButtonArtwork> buttons =
            [
                new ButtonArtwork(idleId, idleX, artwork.HintY, idle, idle, idle, menuId, menuId, menuId, menuId),
                new ButtonArtwork(menuId, artwork.HintX, artwork.HintY, menuNormal, artwork.Hint, artwork.Hint, idleId, idleId, idleId, idleId),
            ];
            MenuArtwork menu = new(
                artwork.Width,
                artwork.Height,
                artwork.FrameRate,
                [new PageArtwork(0, buttons, DefaultSelectedButtonId: 0xFFFF, UoMask: UoMask.None)],
                IgUserInterfaceModel.AlwaysOn);
            Dictionary<ushort, IReadOnlyList<HdmvCommand>> commands = new()
            {
                [idleId] = [],
                [menuId] = menuCommands,
            };
            return MenuGraphicsBuilder.Build(menu, commands).DisplaySet;
        }

        /// <summary>The same display set as an Acquisition Point (same composition number: nothing changed).</summary>
        public static IgDisplaySet AsAcquisitionPoint(IgDisplaySet epochStart)
        {
            ArgumentNullException.ThrowIfNull(epochStart);
            return epochStart with { Composition = epochStart.Composition with { State = CompositionState.AcquisitionPoint } };
        }

        /// <summary>
        /// The graphics plane of a video format: 720x480/576 for SD, 1280x720 and 1920x1080 for HD (a 1440x1080 video
        /// stream is still a 1080 format with a 1920x1080 plane).
        /// </summary>
        public static (ushort Width, ushort Height) PlaneFor(VideoFormat format)
        {
            return format switch
            {
                VideoFormat.Format480i or VideoFormat.Format480p => (720, 480),
                VideoFormat.Format576i or VideoFormat.Format576p => (720, 576),
                VideoFormat.Format720p => (1280, 720),
                VideoFormat.Format1080i or VideoFormat.Format1080p => (1920, 1080),
                _ => throw new ArgumentOutOfRangeException(nameof(format), format, "No graphics plane for this video format."),
            };
        }

        private static RgbaImage Transparent(int width, int height) => new(width, height, new byte[width * height * 4]);
    }

    /// <summary>The artwork of one title's in-film menu.</summary>
    /// <param name="Width">IG plane width (from the video format).</param>
    /// <param name="Height">IG plane height.</param>
    /// <param name="FrameRate">Video frame-rate code of the title clip.</param>
    /// <param name="Hint">The "OK: Menu" hint (Menu selected and activated).</param>
    /// <param name="HintX">Left edge of the hint.</param>
    /// <param name="HintY">Top edge of the hint.</param>
    /// <param name="IdleButtonId">Id of the hidden Idle button.</param>
    /// <param name="MenuButtonId">Id of the Menu button.</param>
    public sealed record InFilmMenuArtwork(
        ushort Width,
        ushort Height,
        FrameRate FrameRate,
        RgbaImage Hint,
        ushort HintX,
        ushort HintY,
        ushort IdleButtonId,
        ushort MenuButtonId);
}
