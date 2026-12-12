using BluRayMakerPro9000.Authoring.Audio;
using BluRayMakerPro9000.Authoring.Bdmv;
using BluRayMakerPro9000.Authoring.Graphics;
using BluRayMakerPro9000.Authoring.Navigation;
using BluRayMakerPro9000.Authoring.Transport;

namespace BluRayMakerPro9000.IntegrationPoc
{
    /// <summary>
    /// Builds the P-04 proof-of-concept BDMV tree from the synthetic media of make-test-media.sh:
    /// FirstPlay -> main menu (motion loop + music, 4 buttons) -> titles 1/2 (tsMuxeR clips, 4 chapters each),
    /// a two-page still chapter menu, "play all", button sounds, and return to the menu after each title.
    /// </summary>
    public sealed class PocDiscBuilder
    {
        private const ushort MainMenuPlaylist = 10;
        private const ushort ChapterMenuPlaylist = 11;
        private const byte SelectSound = 0;
        private const byte ActivateSound = 1;

        // Chapters at frames 0/300/600/900 of a 30000/1001 stream: 45 kHz offsets frame * 1501.5.
        private static readonly uint[] ChapterOffsets45K = [0, 450450, 900900, 1351350];

        private readonly string _media;
        private readonly string _output;
        private readonly List<string> _report = [];

        /// <summary>Creates a builder reading <paramref name="mediaDirectory"/> and writing <paramref name="outputDirectory"/>.</summary>
        public PocDiscBuilder(string mediaDirectory, string outputDirectory)
        {
            _media = mediaDirectory;
            _output = outputDirectory;
        }

        /// <summary>Builds the disc tree under &lt;output&gt;/disc and returns a human-readable report.</summary>
        public IReadOnlyList<string> Build()
        {
            string disc = Path.Combine(_output, "disc");
            if (Directory.Exists(disc))
            {
                Directory.Delete(disc, recursive: true);
            }

            DiscNavigation navigation = DefineNavigation();
            CompiledNavigation compiled = NavigationCompiler.Compile(navigation);
            Note($"Navigation: {compiled.MovieObjects.Count} movie objects; menus -> objects {string.Join(",", compiled.MenuObjectIds)}; titles -> objects {string.Join(",", compiled.TitleObjectIds)}");

            Dictionary<ushort, byte[]> playlists = [];
            Dictionary<string, byte[]> clipInfos = [];
            Dictionary<string, string> streamSources = [];
            Dictionary<string, byte[]> streamBytes = [];

            for (int t = 1; t <= 2; t++)
            {
                string clipName = $"{t:D5}";
                string tsMuxerBdmv = Path.Combine(_media, $"title{t}_bd", "BDMV");
                byte[] tsMuxerClpi = File.ReadAllBytes(Path.Combine(tsMuxerBdmv, "CLIPINF", "00000.clpi"));
                ClipInfo clip = ClipInfoReader.Read(tsMuxerClpi);
                byte[] clpi = ClipInfoWriter.Write(clip);
                Note($"Title {t}: tsMuxeR clip {clip.SourcePacketCount} packets, {clip.EpMap.Count} EP entries; CLPI rewrite identical to tsMuxeR: {clpi.AsSpan().SequenceEqual(tsMuxerClpi)}");
                clipInfos[clipName] = clpi;
                streamSources[clipName] = Path.Combine(tsMuxerBdmv, "STREAM", "00000.m2ts");

                byte[] mpls = MplsWriter.Write(TitlePlaylist(clipName, clip));
                byte[] tsMuxerMpls = File.ReadAllBytes(Path.Combine(tsMuxerBdmv, "PLAYLIST", "00000.mpls"));
                byte[] renamed = (byte[])tsMuxerMpls.Clone();
                System.Text.Encoding.ASCII.GetBytes(clipName).CopyTo(renamed, 0x46); // PlayList at 0x3A: length 4, reserved 2, counts 4, PlayItem length 2
                Note($"Title {t}: our MPLS equals tsMuxeR's (clip name aside): {mpls.AsSpan().SequenceEqual(renamed)}");
                playlists[(ushort)t] = mpls;
            }

            ButtonImageLibrary buttons = new(Path.Combine(_media, "buttons"));
            BuildMenu("00010", MainMenuPlaylist, "menu_main", MainMenuArtwork(buttons), StillMode.None, compiled, playlists, clipInfos, streamBytes);
            BuildMenu("00011", ChapterMenuPlaylist, "menu_chapters", ChapterMenuArtwork(buttons), StillMode.Infinite, compiled, playlists, clipInfos, streamBytes);

            ButtonSound[] sounds = [ClickSoundSynthesizer.SelectTick(), ClickSoundSynthesizer.ActivateConfirm()];
            byte[] sound = SoundBdmvWriter.Write(sounds);
            Note($"sound.bdmv: {sounds.Length} sounds, {sound.Length} bytes ({sounds[0].DurationSeconds:0.000} s mono, {sounds[1].DurationSeconds:0.000} s stereo)");

            BdmvFileSet files = new(
                IndexBdmvWriter.Write(compiled.Index),
                MovieObjectBdmvWriter.Write(compiled.MovieObjects),
                playlists,
                clipInfos,
                sound);

            foreach (string directory in BdmvFileSet.Directories)
            {
                Directory.CreateDirectory(Path.Combine(disc, directory));
            }

            foreach ((string path, byte[] data) in files.Files)
            {
                File.WriteAllBytes(Path.Combine(disc, path), data);
            }

            foreach ((string clipName, string source) in streamSources)
            {
                File.Copy(source, Path.Combine(disc, BdmvFileSet.StreamDirectory, clipName + ".m2ts"));
            }

            foreach ((string clipName, byte[] data) in streamBytes)
            {
                File.WriteAllBytes(Path.Combine(disc, BdmvFileSet.StreamDirectory, clipName + ".m2ts"), data);
            }

            Note($"Wrote {files.Files.Count} database files and {streamSources.Count + streamBytes.Count} streams to {disc}");
            return _report;
        }

        private static DiscNavigation DefineNavigation()
        {
            List<int> chapters = [0, 1, 2, 3];
            return new DiscNavigation(
                [new TitleDefinition(1, chapters), new TitleDefinition(2, chapters)],
                [
                    new MenuDefinition(MainMenuPlaylist,
                    [
                        new MenuPageDefinition(0,
                        [
                            new MenuButtonDefinition(1, new PlayTitleAction(1)),
                            new MenuButtonDefinition(2, new PlayTitleAction(2)),
                            new MenuButtonDefinition(3, new ShowMenuAction(1)),
                            new MenuButtonDefinition(4, new PlayAllAction()),
                        ]),
                    ]),
                    new MenuDefinition(ChapterMenuPlaylist,
                    [
                        new MenuPageDefinition(0,
                        [
                            new MenuButtonDefinition(10, new PlayChapterAction(1, 1)),
                            new MenuButtonDefinition(11, new PlayChapterAction(1, 2)),
                            new MenuButtonDefinition(12, new PlayChapterAction(1, 3)),
                            new MenuButtonDefinition(13, new PlayChapterAction(1, 4)),
                            new MenuButtonDefinition(14, new ShowPageAction(1, 20)),
                            new MenuButtonDefinition(15, new ShowMenuAction(0, 3)),
                        ]),
                        new MenuPageDefinition(1,
                        [
                            new MenuButtonDefinition(20, new PlayChapterAction(2, 1)),
                            new MenuButtonDefinition(21, new PlayChapterAction(2, 2)),
                            new MenuButtonDefinition(22, new PlayChapterAction(2, 3)),
                            new MenuButtonDefinition(23, new PlayChapterAction(2, 4)),
                            new MenuButtonDefinition(24, new ShowPageAction(0, 14)),
                            new MenuButtonDefinition(25, new ShowMenuAction(0, 3)),
                        ]),
                    ]),
                ]);
        }

        private static Playlist TitlePlaylist(string clipName, ClipInfo clip)
        {
            StreamNumberTable stn = new(
                clip.Streams.Where(s => s.Attributes.IsVideo).Select(s => new StreamEntry(s.Pid, s.Attributes)).ToList(),
                clip.Streams.Where(s => s.Attributes.IsAudio).Select(s => new StreamEntry(s.Pid, s.Attributes)).ToList(),
                [],
                []);
            return new Playlist(
                [new PlayItem(clipName, clip.PresentationStart, clip.PresentationEnd, stn)],
                ChapterOffsets45K.Select(o => new PlaylistMark(MarkType.Entry, 0, clip.PresentationStart + o)).ToList());
        }

        private static MenuArtwork MainMenuArtwork(ButtonImageLibrary images)
        {
            string[] names = ["main_title1", "main_title2", "main_chapters", "main_playall"];
            List<ButtonArtwork> buttons = [];
            for (int i = 0; i < names.Length; i++)
            {
                ushort id = (ushort)(i + 1);
                ushort up = (ushort)(i == 0 ? names.Length : i);
                ushort down = (ushort)(i == names.Length - 1 ? 1 : i + 2);
                buttons.Add(Button(images, names[i], id, 700, (ushort)(480 + (i * 100)), up, down));
            }

            return new MenuArtwork(1920, 1080, FrameRate.Rate2997, [new PageArtwork(0, buttons)]);
        }

        private static MenuArtwork ChapterMenuArtwork(ButtonImageLibrary images)
        {
            PageArtwork Page(byte pageId, ushort firstId, int title, string switchName)
            {
                string[] names = [.. Enumerable.Range(1, 4).Select(c => $"ch_t{title}_c{c}"), switchName, "ch_main"];
                List<ButtonArtwork> buttons = [];
                for (int i = 0; i < names.Length; i++)
                {
                    ushort id = (ushort)(firstId + i);
                    ushort up = (ushort)(i == 0 ? firstId + names.Length - 1 : id - 1);
                    ushort down = (ushort)(i == names.Length - 1 ? firstId : id + 1);
                    buttons.Add(Button(images, names[i], id, 660, (ushort)(300 + (i * 95)), up, down));
                }

                // Default selected = first chapter, so a page switch always highlights something on the new page.
                return new PageArtwork(pageId, buttons, DefaultSelectedButtonId: 0xFFFF);
            }

            return new MenuArtwork(1920, 1080, FrameRate.Rate2997, [Page(0, 10, 1, "ch_next"), Page(1, 20, 2, "ch_prev")]);
        }

        private static ButtonArtwork Button(ButtonImageLibrary images, string name, ushort id, ushort x, ushort y, ushort up, ushort down)
        {
            return new ButtonArtwork(
                id, x, y,
                images.Load(name, "normal"), images.Load(name, "selected"), images.Load(name, "activated"),
                up, down, id, id, SelectSound, ActivateSound);
        }

        private void BuildMenu(
            string clipName,
            ushort playlistNumber,
            string mediaName,
            MenuArtwork artwork,
            StillMode still,
            CompiledNavigation compiled,
            Dictionary<ushort, byte[]> playlists,
            Dictionary<string, byte[]> clipInfos,
            Dictionary<string, byte[]> streams)
        {
            MenuGraphics graphics = MenuGraphicsBuilder.Build(artwork, compiled.ButtonCommands);
            IgDisplaySet displaySet = graphics.DisplaySet;
            int segmentBytes = IgDisplaySetEncoder.Encode(displaySet, 54_000_000, IgDecoderModel.Conservative).Sum(s => s.Bytes.Length);
            Note($"Menu {clipName}: {displaySet.Composition.Pages.Count} page(s), {displaySet.Objects.Count} objects, palette {displaySet.Palettes[0].Entries.Count - 1} colours (exact: {graphics.PaletteIsExact}), IG display set {segmentBytes} bytes");
            ReportQuantizationError(artwork, displaySet);

            MenuClipSource source = new(
                File.ReadAllBytes(Path.Combine(_media, mediaName + ".264")),
                VideoFormat.Format1080i,
                FrameRate.Rate2997,
                File.ReadAllBytes(Path.Combine(_media, mediaName + ".ac3")),
                "eng",
                displaySet,
                "eng");
            MuxedClip muxed = MenuClipMuxer.Mux(source);
            Note($"Menu {clipName}: m2ts {muxed.M2ts.Length} bytes ({muxed.ClipInfo.SourcePacketCount} packets), {muxed.ClipInfo.EpMap.Count} EP entries, preroll {muxed.PrerollTicks / 90.0:0.0} ms, min decode margin {muxed.MinimumDeadlineMarginTicks / 90.0:0.0} ms");

            streams[clipName] = muxed.M2ts;
            clipInfos[clipName] = ClipInfoWriter.Write(muxed.ClipInfo);

            // Menus prohibit chapter search, time search and skips (byte 0 = 0x3C; bdmv-file-formats.md 3.9).
            UoMask menuMask = UoMask.None.Prohibit(
                UserOperation.ChapterSearch, UserOperation.TimeSearch, UserOperation.SkipToNextPoint, UserOperation.SkipBackToPreviousPoint);
            Playlist playlist = new(
                [new PlayItem(clipName, muxed.ClipInfo.PresentationStart, muxed.ClipInfo.PresentationEnd, muxed.Streams, UoMask: menuMask, Still: still)],
                [new PlaylistMark(MarkType.Entry, 0, muxed.ClipInfo.PresentationStart)]);
            playlists[playlistNumber] = MplsWriter.Write(playlist);
        }

        private void ReportQuantizationError(MenuArtwork artwork, IgDisplaySet displaySet)
        {
            // Compare each decoded object (palette -> RGBA, premultiplied) with its source image.
            List<RgbaImage> sources = artwork.Pages.SelectMany(p => p.Buttons).SelectMany(b => new[] { b.Normal, b.Selected, b.Activated }).ToList();
            double worst = 0;
            double total = 0;
            for (int i = 0; i < sources.Count; i++)
            {
                RgbaImage source = sources[i];
                IndexedImage decoded = displaySet.Objects[i].Image;
                double sum = 0;
                for (int p = 0; p < decoded.Indices.Length; p++)
                {
                    uint rgba = ColorSpace.ToRgba(displaySet.Palettes[0].Entries[decoded.Indices[p]], hd: true);
                    for (int c = 0; c < 3; c++)
                    {
                        double expected = source.Pixels[(p * 4) + c] * source.Pixels[(p * 4) + 3] / 255.0;
                        double actual = ((rgba >> (24 - (8 * c))) & 0xFF) * (rgba & 0xFF) / 255.0;
                        sum += Math.Abs(expected - actual);
                    }
                }

                double mean = sum / (decoded.Indices.Length * 3);
                worst = Math.Max(worst, mean);
                total += mean;
            }

            Note($"  quantization error (premultiplied RGB, 0-255): mean {total / sources.Count:0.00}, worst object {worst:0.00}");
        }

        private void Note(string line)
        {
            _report.Add(line);
        }
    }
}
