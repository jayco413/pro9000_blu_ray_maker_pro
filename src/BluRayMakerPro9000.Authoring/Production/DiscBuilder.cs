using BluRayMakerPro9000.Authoring.Bdmv;
using BluRayMakerPro9000.Authoring.Graphics;
using BluRayMakerPro9000.Authoring.Navigation;
using BluRayMakerPro9000.Authoring.Transport;

namespace BluRayMakerPro9000.Authoring.Production
{
    /// <summary>
    /// Writes a complete disc folder (BDMV with BACKUP, and CERTIFICATE) from an <see cref="AuthoringPlan"/>, the
    /// tsMuxeR-muxed title clips and the rendered menu artwork. Numbering: title n plays playlist and clip n; menu m uses
    /// playlist and clip 100 + m. Chapter marks are snapped to the nearest EP-map entry (an IDR picture) of the clip.
    /// </summary>
    public sealed class DiscBuilder
    {
        /// <summary>Playlist and clip number of menu 0.</summary>
        public const int FirstMenuNumber = 100;

        private readonly List<string> _report = [];

        /// <summary>The build report (one line per fact).</summary>
        public IReadOnlyList<string> Report => _report;

        /// <summary>Builds the disc.</summary>
        /// <param name="plan">The plan.</param>
        /// <param name="planDirectory">Directory the plan's relative paths are relative to.</param>
        /// <param name="clipsDirectory">Directory holding <c>&lt;clip&gt;_bd/BDMV</c> tsMuxeR outputs.</param>
        /// <param name="outputDirectory">Disc root to write (created; must be empty or hold only a previous disc).</param>
        public void Build(AuthoringPlan plan, string planDirectory, string clipsDirectory, string outputDirectory)
        {
            ArgumentNullException.ThrowIfNull(plan);
            PrepareOutput(outputDirectory);

            DiscNavigation navigation = ToNavigation(plan);
            CompiledNavigation compiled = NavigationCompiler.Compile(navigation);
            Note($"Navigation: {compiled.MovieObjects.Count} movie objects; menus -> objects {string.Join(",", compiled.MenuObjectIds)}; titles -> objects {string.Join(",", compiled.TitleObjectIds)}");

            Dictionary<ushort, byte[]> playlists = [];
            Dictionary<string, byte[]> clipInfos = [];
            Dictionary<string, string> copies = [];
            Dictionary<string, byte[]> written = [];

            for (int t = 0; t < plan.Titles.Count; t++)
            {
                PlanTitle title = plan.Titles[t];
                ushort number = (ushort)(t + 1);
                string clipName = $"{number:D5}";
                string bdmv = Path.Combine(clipsDirectory, title.Clip + "_bd", "BDMV");
                ClipInfo clip = ClipInfoReader.Read(File.ReadAllBytes(Path.Combine(bdmv, "CLIPINF", "00000.clpi")));
                playlists[number] = MplsWriter.Write(TitlePlaylist(title, clipName, clip, plan.InFilmMenu is not null, out string summary));
                clipInfos[clipName] = ClipInfoWriter.Write(clip);
                copies[clipName] = Path.Combine(bdmv, "STREAM", "00000.m2ts");
                Note($"Title {number} {title.Id}: {summary}");
            }

            ImageCache images = new(planDirectory);
            for (int m = 0; m < plan.Menus.Count; m++)
            {
                PlanMenu menu = plan.Menus[m];
                ushort number = (ushort)(FirstMenuNumber + m);
                string clipName = $"{number:D5}";
                MenuGraphics graphics = MenuGraphicsBuilder.Build(ToArtwork(menu, images), compiled.ButtonCommands);
                IgDisplaySet displaySet = graphics.DisplaySet;
                int segmentBytes = IgDisplaySetEncoder.Encode(displaySet, 54_000_000, IgDecoderModel.Conservative).Sum(s => s.Bytes.Length);
                IReadOnlyList<string> overBudget = CheckBudget(displaySet, segmentBytes);
                if (overBudget.Count > 0)
                {
                    throw new InvalidDataException($"Menu {menu.Id} exceeds the IG budget (menu-design.md rule 4): {string.Join(" ", overBudget)}");
                }

                MuxedClip muxed = MenuClipMuxer.Mux(new MenuClipSource(
                    File.ReadAllBytes(Path.Combine(planDirectory, menu.Video)),
                    VideoFormat.Format1080i,
                    FrameRate.Rate2997,
                    File.ReadAllBytes(Path.Combine(planDirectory, menu.Audio)),
                    "zxx",
                    displaySet,
                    "eng"));
                written[clipName] = muxed.M2ts;
                clipInfos[clipName] = ClipInfoWriter.Write(muxed.ClipInfo);
                playlists[number] = MplsWriter.Write(MenuPlaylist(clipName, muxed, menu.Still));
                double seconds = (muxed.ClipInfo.PresentationEnd - muxed.ClipInfo.PresentationStart) / 45000.0;
                Note($"Menu {m} {menu.Id}: playlist {number:D5}, {displaySet.Composition.Pages.Count} pages, {displaySet.Objects.Count} objects, "
                    + $"{displaySet.Palettes[0].Entries.Count - 1} colours (exact {graphics.PaletteIsExact}), IG display set {segmentBytes} bytes, "
                    + $"clip {seconds:0.0} s {muxed.M2ts.Length} bytes, {(menu.Still ? "still" : "loop")}");
            }

            BdmvFileSet files = new(
                IndexBdmvWriter.Write(compiled.Index),
                MovieObjectBdmvWriter.Write(compiled.MovieObjects),
                playlists,
                clipInfos,
                null);
            foreach (string directory in BdmvFileSet.Directories)
            {
                Directory.CreateDirectory(Path.Combine(outputDirectory, directory));
            }

            foreach ((string path, byte[] data) in files.Files)
            {
                File.WriteAllBytes(Path.Combine(outputDirectory, path), data);
            }

            foreach ((string clipName, byte[] data) in written)
            {
                File.WriteAllBytes(Path.Combine(outputDirectory, BdmvFileSet.StreamDirectory, clipName + ".m2ts"), data);
            }

            long copied = 0;
            foreach ((string clipName, string source) in copies)
            {
                string target = Path.Combine(outputDirectory, BdmvFileSet.StreamDirectory, clipName + ".m2ts");
                File.Copy(source, target);
                copied += new FileInfo(target).Length;
            }

            Note($"Wrote {files.Files.Count} database files, {written.Count} menu clips and {copies.Count} title clips ({copied / 1e9:0.000} GB) to {outputDirectory}");
        }

        /// <summary>Converts the plan's titles and menus to the navigation model.</summary>
        public static DiscNavigation ToNavigation(AuthoringPlan plan)
        {
            ArgumentNullException.ThrowIfNull(plan);
            ushort? idle = plan.InFilmMenu is PlanInFilmMenu inFilm ? checked((ushort)inFilm.IdleButton) : null;
            List<TitleDefinition> titles = plan.Titles.Select((title, i) => new TitleDefinition(
                (ushort)(i + 1),
                Enumerable.Range(0, title.Chapters.Count).ToList(),
                new TitleStreamSelection(title.AudioStreams, title.SubtitleStreams),
                idle)).ToList();
            List<MenuDefinition> menus = plan.Menus.Select((menu, m) => new MenuDefinition(
                (ushort)(FirstMenuNumber + m),
                menu.Pages.Select(page => new MenuPageDefinition(
                    checked((byte)page.Id),
                    page.Buttons.Select(b => new MenuButtonDefinition(checked((ushort)b.Id), ToAction(b))).ToList())).ToList())).ToList();
            if (plan.InFilmMenu is PlanInFilmMenu settings)
            {
                HashSet<int> menuIds = plan.Menus.SelectMany(m => m.Pages).SelectMany(p => p.Buttons).Select(b => b.Id).ToHashSet();
                if (settings.IdleButton == settings.MenuButton || menuIds.Contains(settings.MenuButton) || settings.IntervalS <= 0)
                {
                    throw new InvalidDataException("inFilmMenu: Idle and Menu need two distinct button ids that no menu uses, and a positive interval.");
                }
            }

            return new DiscNavigation(titles, menus, plan.TopMenu);
        }

        /// <summary>
        /// The conservative IG budget of menu-design.md rule 4: at most 8 pages, 32 BOGs and 32 buttons per page, under
        /// 100 objects, under 4 MiB of decoded object area and under 1 MiB of coded segments per display set.
        /// </summary>
        /// <returns>One message per violated limit (empty when within budget).</returns>
        public static IReadOnlyList<string> CheckBudget(IgDisplaySet displaySet, int segmentBytes)
        {
            ArgumentNullException.ThrowIfNull(displaySet);
            List<string> problems = [];
            IReadOnlyList<IgPage> pages = displaySet.Composition.Pages;
            if (pages.Count > 8)
            {
                problems.Add($"{pages.Count} pages (max 8).");
            }

            foreach (IgPage page in pages)
            {
                int buttons = page.BogGroups.Sum(g => g.Buttons.Count);
                if (page.BogGroups.Count > 32 || buttons > 32)
                {
                    problems.Add($"Page {page.Id}: {page.BogGroups.Count} BOGs and {buttons} buttons (max 32 each).");
                }
            }

            if (displaySet.Objects.Count >= 100)
            {
                problems.Add($"{displaySet.Objects.Count} objects (max 99).");
            }

            long area = displaySet.Objects.Sum(o => (long)o.Image.Width * o.Image.Height);
            if (area >= IgDecoderModel.ObjectBufferBytes)
            {
                problems.Add($"{area} bytes of decoded objects (under {IgDecoderModel.ObjectBufferBytes}).");
            }

            if (segmentBytes >= IgDecoderModel.CodedDataBufferBytes)
            {
                problems.Add($"{segmentBytes} coded bytes (under {IgDecoderModel.CodedDataBufferBytes}).");
            }

            return problems;
        }

        /// <summary>Snaps chapter times to the clip's EP map; returns 45 kHz mark timestamps.</summary>
        public static IReadOnlyList<uint> SnapChapters(IReadOnlyList<PlanChapter> chapters, ClipInfo clip, out double worstOffsetSeconds)
        {
            ArgumentNullException.ThrowIfNull(chapters);
            ArgumentNullException.ThrowIfNull(clip);
            if (clip.EpMap.Count == 0)
            {
                throw new InvalidDataException("The clip has no EP map.");
            }

            ulong first = (ulong)clip.PresentationStart * 2;
            ulong end = (ulong)clip.PresentationEnd * 2;
            List<uint> marks = [];
            worstOffsetSeconds = 0;
            for (int i = 0; i < chapters.Count; i++)
            {
                PlanChapter chapter = chapters[i];
                if (chapter.N != i + 1 || chapter.TimeS < 0 || (i == 0 && chapter.TimeS != 0) || (i > 0 && chapter.TimeS <= chapters[i - 1].TimeS))
                {
                    throw new InvalidDataException($"Chapters must be numbered 1..n, start at 0 s and increase (chapter {chapter.N} at {chapter.TimeS} s).");
                }

                ulong target = first + (ulong)Math.Round(chapter.TimeS * 90000);
                if (target >= end)
                {
                    throw new InvalidDataException($"Chapter {chapter.N} at {chapter.TimeS} s is past the end of the clip ({(end - first) / 90000.0:0.000} s).");
                }

                // Chapter 1 is the PlayItem's IN_time. tsMuxeR's first EP entry can lie a few ticks before the
                // presentation start (its PTS minus the B-frame reorder delay), so marks never go below IN_time.
                EpMapEntry nearest = clip.EpMap.MinBy(e => Math.Abs((long)e.Pts - (long)target))!;
                uint mark = i == 0 ? clip.PresentationStart : Math.Max(clip.PresentationStart, (uint)(nearest.Pts / 2));
                if (marks.Count > 0 && mark <= marks[^1])
                {
                    throw new InvalidDataException($"Chapter {chapter.N} snaps onto the same or an earlier IDR picture than chapter {chapter.N - 1}.");
                }

                worstOffsetSeconds = Math.Max(worstOffsetSeconds, Math.Abs((long)nearest.Pts - (long)target) / 90000.0);
                marks.Add(mark);
            }

            return marks;
        }

        private static Playlist TitlePlaylist(PlanTitle title, string clipName, ClipInfo clip, bool inFilmMenu, out string summary)
        {
            // ADR-0004: with an in-film menu every title clip carries exactly one IG stream (bdmaker disc inject-ig);
            // without, none. Mixing the two would leave titles whose button ids the title objects do not know.
            List<StreamEntry> ig = clip.Streams.Where(s => s.Attributes.CodingType == StreamCodingType.InteractiveGraphics)
                .Select(s => new StreamEntry(s.Pid, s.Attributes)).ToList();
            if (ig.Count != (inFilmMenu ? 1 : 0))
            {
                throw new InvalidDataException(
                    $"Title {title.Id}: the clip has {ig.Count} IG stream(s); the plan needs {(inFilmMenu ? "1 (in-film menu; run bdmaker disc inject-ig)" : "0")}.");
            }

            List<StreamEntry> video = clip.Streams.Where(s => s.Attributes.IsVideo).Select(s => new StreamEntry(s.Pid, s.Attributes)).ToList();
            List<StreamEntry> audio = clip.Streams.Where(s => s.Attributes.IsAudio).Select(s => new StreamEntry(s.Pid, s.Attributes)).ToList();
            List<StreamEntry> pg = clip.Streams.Where(s => s.Attributes.CodingType == StreamCodingType.PresentationGraphics)
                .Select(s => new StreamEntry(s.Pid, s.Attributes)).ToList();
            if (video.Count != 1 || audio.Count != title.AudioStreams || pg.Count != title.SubtitleStreams)
            {
                throw new InvalidDataException(
                    $"Title {title.Id}: the clip has {video.Count} video, {audio.Count} audio and {pg.Count} PG streams; "
                    + $"the plan needs 1, {title.AudioStreams} and {title.SubtitleStreams}.");
            }

            IReadOnlyList<uint> marks = SnapChapters(title.Chapters, clip, out double worst);
            double seconds = (clip.PresentationEnd - clip.PresentationStart) / 45000.0;
            summary = $"clip {title.Clip} {seconds:0.000} s, audio {string.Join("/", audio.Select(a => a.Attributes.Language))}, "
                + $"PG {(pg.Count == 0 ? "none" : string.Join("/", pg.Select(p => p.Attributes.Language)))}, "
                + $"{marks.Count} chapter mark(s) (worst IDR snap {worst:0.000} s)"
                + (ig.Count > 0 ? $", in-film menu IG 0x{ig[0].Pid:X4}" : string.Empty);
            return new Playlist(
                [new PlayItem(clipName, clip.PresentationStart, clip.PresentationEnd, new StreamNumberTable(video, audio, pg, ig))],
                marks.Select(m => new PlaylistMark(MarkType.Entry, 0, m)).ToList());
        }

        private static Playlist MenuPlaylist(string clipName, MuxedClip muxed, bool still)
        {
            // Menus prohibit chapter search, time search and skips (bdmv-file-formats.md 3.9).
            UoMask menuMask = UoMask.None.Prohibit(
                UserOperation.ChapterSearch, UserOperation.TimeSearch, UserOperation.SkipToNextPoint, UserOperation.SkipBackToPreviousPoint);
            return new Playlist(
                [new PlayItem(clipName, muxed.ClipInfo.PresentationStart, muxed.ClipInfo.PresentationEnd, muxed.Streams,
                    UoMask: menuMask, Still: still ? StillMode.Infinite : StillMode.None)],
                [new PlaylistMark(MarkType.Entry, 0, muxed.ClipInfo.PresentationStart)]);
        }

        private static MenuAction ToAction(PlanButton button)
        {
            PlanAction a = button.Action;
            int Need(int? value, string name) => value ?? throw new InvalidDataException($"Button {button.Id} ({a.Type}) lacks '{name}'.");
            ushort Id(int value) => checked((ushort)value);
            return a.Type switch
            {
                "playTitle" => new PlayTitleAction(Need(a.Title, "title")),
                "playChapter" => new PlayChapterAction(Need(a.Title, "title"), Need(a.Chapter, "chapter")),
                "showPage" => new ShowPageAction(checked((byte)Need(a.Page, "page")), a.Button is int b ? Id(b) : null),
                "showMenu" => new ShowMenuAction(Need(a.Menu, "menu"), a.Button is int mb ? Id(mb) : null),
                "selectOption" => new SelectOptionAction(
                    Need(a.Register, "register"),
                    a.Value ?? throw new InvalidDataException($"Button {button.Id} lacks 'value'."),
                    Id(Need(a.On, "on")),
                    (a.Off ?? []).Select(Id).ToList()),
                "syncOptions" => new SyncOptionsAction(
                    (a.Options ?? []).Select(o => new OptionState(o.Register, o.Value, Id(o.On), o.Focus is int f ? Id(f) : null)).ToList(),
                    Id(Need(a.Fallback, "fallback"))),
                "none" => new NoAction(),
                "restorePage" => new RestorePageAction(),
                _ => throw new InvalidDataException($"Button {button.Id} has unknown action '{a.Type}'."),
            };
        }

        private static MenuArtwork ToArtwork(PlanMenu menu, ImageCache images)
        {
            List<PageArtwork> pages = menu.Pages.Select(page => new PageArtwork(
                checked((byte)page.Id),
                page.Buttons.Select(b => new ButtonArtwork(
                    checked((ushort)b.Id),
                    checked((ushort)b.X),
                    checked((ushort)b.Y),
                    images.Load(b.Normal, b.Width, b.Height),
                    images.Load(b.Selected, b.Width, b.Height),
                    images.Load(b.Activated, b.Width, b.Height),
                    checked((ushort)b.Up),
                    checked((ushort)b.Down),
                    checked((ushort)b.Left),
                    checked((ushort)b.Right),
                    AutoAction: b.AutoAction,
                    GroupId: b.Group,
                    GroupDefault: b.GroupDefault)).ToList(),
                checked((ushort)page.DefaultButton))).ToList();
            return new MenuArtwork(1920, 1080, FrameRate.Rate2997, pages);
        }

        private static void PrepareOutput(string outputDirectory)
        {
            if (Directory.Exists(outputDirectory))
            {
                string[] entries = Directory.GetFileSystemEntries(outputDirectory).Select(Path.GetFileName).ToArray()!;
                if (entries.Any(e => e is not ("BDMV" or "CERTIFICATE")))
                {
                    throw new IOException($"{outputDirectory} holds more than a previous disc (BDMV, CERTIFICATE); refusing to replace it.");
                }

                Directory.Delete(outputDirectory, recursive: true);
            }

            Directory.CreateDirectory(outputDirectory);
        }

        private void Note(string line) => _report.Add(line);

        /// <summary>Loads raw RGBA files once each, so states and buttons that share a file share an IG object.</summary>
        private sealed class ImageCache(string directory)
        {
            private readonly Dictionary<string, RgbaImage> _images = new(StringComparer.OrdinalIgnoreCase);

            public RgbaImage Load(string relativePath, int width, int height)
            {
                if (!_images.TryGetValue(relativePath, out RgbaImage? image))
                {
                    image = new RgbaImage(width, height, File.ReadAllBytes(Path.Combine(directory, relativePath)));
                    _images[relativePath] = image;
                }
                else if (image.Width != width || image.Height != height)
                {
                    throw new InvalidDataException($"{relativePath} is used with two sizes.");
                }

                return image;
            }
        }
    }
}
