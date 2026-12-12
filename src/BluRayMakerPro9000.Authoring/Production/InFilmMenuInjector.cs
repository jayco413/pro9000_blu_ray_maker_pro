using System.Globalization;
using BluRayMakerPro9000.Authoring.Bdmv;
using BluRayMakerPro9000.Authoring.Graphics;
using BluRayMakerPro9000.Authoring.Navigation;
using BluRayMakerPro9000.Authoring.Transport;

namespace BluRayMakerPro9000.Authoring.Production
{
    /// <summary>
    /// Writes a copy of every title clip with the always-on in-film menu IG (ADR-0004) added: reads
    /// <c>&lt;clips&gt;/&lt;clip&gt;_bd/BDMV</c> (never modified) and writes <c>&lt;out&gt;/&lt;clip&gt;_bd/BDMV/STREAM/00000.m2ts</c>
    /// and <c>CLIPINF/00000.clpi</c>, which <c>bdmaker disc build --clips &lt;out&gt;</c> then uses. Each new clip is
    /// verified against its original (<see cref="IgClipInjector.Verify"/>) before it is kept.
    /// </summary>
    public sealed class InFilmMenuInjector
    {
        private readonly List<string> _report = [];

        /// <summary>The report (one line per fact).</summary>
        public IReadOnlyList<string> Report => _report;

        /// <summary>Injects the IG into every title clip of <paramref name="plan"/> (or the ones named in <paramref name="only"/>).</summary>
        /// <param name="plan">The plan; its <see cref="AuthoringPlan.InFilmMenu"/> must be set.</param>
        /// <param name="planDirectory">Directory the plan's relative paths are relative to.</param>
        /// <param name="clipsDirectory">The original tsMuxeR outputs.</param>
        /// <param name="outputDirectory">Where the new clips go (must not be <paramref name="clipsDirectory"/>).</param>
        /// <param name="only">Title or clip ids to process; null for all.</param>
        /// <param name="verify">Re-read and verify each new clip against its original (recommended).</param>
        public void InjectAll(
            AuthoringPlan plan, string planDirectory, string clipsDirectory, string outputDirectory, IReadOnlyCollection<string>? only = null, bool verify = true)
        {
            ArgumentNullException.ThrowIfNull(plan);
            PlanInFilmMenu settings = plan.InFilmMenu ?? throw new InvalidDataException("The plan has no inFilmMenu section.");
            string source = Path.GetFullPath(clipsDirectory).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            string target = Path.GetFullPath(outputDirectory).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            if (string.Equals(source, target, StringComparison.OrdinalIgnoreCase))
            {
                throw new ArgumentException("The output folder must differ from the clips folder: the original clips are never modified.", nameof(outputDirectory));
            }

            // Validates the ids against the menus (and compiles the commands the Menu button runs).
            _ = NavigationCompiler.Compile(DiscBuilder.ToNavigation(plan));
            IReadOnlyList<HdmvCommand> menuCommands = NavigationCompiler.ReturnToMenuCommands();
            IgInjectionOptions options = IgInjectionOptions.Default with { IntervalSeconds = settings.IntervalS };
            foreach (PlanTitle title in plan.Titles)
            {
                if (only is not null && !only.Contains(title.Id) && !only.Contains(title.Clip))
                {
                    continue;
                }

                InjectTitle(title, settings, menuCommands, options, planDirectory, clipsDirectory, outputDirectory, verify);
            }
        }

        /// <summary>Finds the hint for a clip's video stream.</summary>
        public static PlanHint HintFor(PlanInFilmMenu settings, StreamAttributes video)
        {
            ArgumentNullException.ThrowIfNull(settings);
            ArgumentNullException.ThrowIfNull(video);
            (ushort width, ushort height) = InFilmMenuGraphics.PlaneFor(video.VideoFormat);
            string aspect = video.AspectRatio == AspectRatio.Ratio4By3 ? "4:3" : "16:9";
            return settings.Hints.FirstOrDefault(h => h.PlaneWidth == width && h.PlaneHeight == height && h.Aspect == aspect)
                ?? throw new InvalidDataException($"The plan has no in-film hint for a {width}x{height} {aspect} plane.");
        }

        private void InjectTitle(
            PlanTitle title, PlanInFilmMenu settings, IReadOnlyList<HdmvCommand> menuCommands, IgInjectionOptions options,
            string planDirectory, string clipsDirectory, string outputDirectory, bool verify)
        {
            string bdmv = Path.Combine(clipsDirectory, title.Clip + "_bd", "BDMV");
            string clpiPath = Path.Combine(bdmv, "CLIPINF", "00000.clpi");
            string m2tsPath = Path.Combine(bdmv, "STREAM", "00000.m2ts");
            ClipInfo clip = ClipInfoReader.Read(File.ReadAllBytes(clpiPath));
            StreamAttributes video = clip.Streams.Single(s => s.Attributes.IsVideo).Attributes;
            PlanHint hint = HintFor(settings, video);
            (ushort width, ushort height) = InFilmMenuGraphics.PlaneFor(video.VideoFormat);
            RgbaImage image = new(hint.Width, hint.Height, File.ReadAllBytes(Path.Combine(planDirectory, hint.Image)));
            IgDisplaySet displaySet = InFilmMenuGraphics.Build(
                new InFilmMenuArtwork(width, height, video.FrameRate, image, checked((ushort)hint.X), checked((ushort)hint.Y),
                    checked((ushort)settings.IdleButton), checked((ushort)settings.MenuButton)),
                menuCommands);
            int segmentBytes = IgDisplaySetEncoder.Encode(displaySet, 54_000_000, IgDecoderModel.Conservative).Sum(s => s.Bytes.Length);
            IReadOnlyList<string> overBudget = DiscBuilder.CheckBudget(displaySet, segmentBytes);
            if (overBudget.Count > 0)
            {
                throw new InvalidDataException($"Title {title.Id}: the in-film IG exceeds the budget: {string.Join(" ", overBudget)}");
            }

            IReadOnlyList<uint> marks = DiscBuilder.SnapChapters(title.Chapters, clip, out _);
            string outBdmv = Path.Combine(outputDirectory, title.Clip + "_bd", "BDMV");
            Directory.CreateDirectory(Path.Combine(outBdmv, "STREAM"));
            Directory.CreateDirectory(Path.Combine(outBdmv, "CLIPINF"));
            string outM2ts = Path.Combine(outBdmv, "STREAM", "00000.m2ts");
            string outClpi = Path.Combine(outBdmv, "CLIPINF", "00000.clpi");
            string partial = outM2ts + ".partial";
            File.Delete(outClpi);
            File.Delete(outM2ts);

            IgInjectionResult result;
            using (FileStream input = new(m2tsPath, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 20, FileOptions.SequentialScan))
            using (FileStream output = new(partial, FileMode.Create, FileAccess.Write, FileShare.None, 1 << 20))
            {
                result = IgClipInjector.Inject(input, output, clip, displaySet, marks, options);
            }

            string verdict = "not verified";
            if (verify)
            {
                IgVerification check;
                using (FileStream original = new(m2tsPath, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 20, FileOptions.SequentialScan))
                using (FileStream injected = new(partial, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 20, FileOptions.SequentialScan))
                {
                    check = IgClipInjector.Verify(original, injected, clip, result.ClipInfo, result.PmtPayload);
                }

                if (!check.Ok)
                {
                    File.Delete(partial);
                    throw new InvalidDataException($"Title {title.Id}: the injected clip failed verification: {string.Join(" | ", check.Problems)}");
                }

                verdict = string.Create(CultureInfo.InvariantCulture,
                    $"verified: {check.OriginalPackets} original packets unchanged in order, {check.GraphicsPes} IG segments ({check.EpochStarts} Epoch Start, {check.AcquisitionPoints} Acquisition Points), "
                    + $"min DTS margin {check.MinimumMarginTicks / 90.0:0.0} ms, min spacing {check.MinimumSpacing} (original {check.OriginalMinimumSpacing}) x 1/27 us");
            }

            File.WriteAllBytes(outClpi, ClipInfoWriter.Write(result.ClipInfo));
            File.Move(partial, outM2ts);

            IReadOnlyList<IgDisplaySetPlacement> sets = result.DisplaySets;
            List<IgDisplaySetPlacement> chapterSets = sets.Where(s => s.AtChapter).ToList();
            double maxChapterDelay = chapterSets.Count == 0 ? 0 : chapterSets.Max(s => s.Pts - s.TargetPts) / 90000.0;
            double maxGap = sets.Count < 2 ? 0 : sets.Zip(sets.Skip(1), (x, y) => (y.Pts - x.Pts) / 90000.0).Max();
            double firstPts = (sets[0].Pts - ((long)clip.PresentationStart * 2)) / 90000.0;
            Note(string.Create(CultureInfo.InvariantCulture,
                $"{title.Id}: {width}x{height} {video.FrameRate}, hint {hint.Width}x{hint.Height} at ({hint.X},{hint.Y}); {sets.Count} display sets "
                + $"({chapterSets.Count} at chapter marks, max {maxChapterDelay:0.000} s after the mark; Epoch Start {firstPts:0.000} s after the clip start; "
                + $"largest gap {maxGap:0.0} s), {result.DisplaySets[0].Bytes} bytes / {result.DisplaySets[0].Packets} packets each, "
                + $"{result.GraphicsPackets} IG + {result.PaddingPackets} null packets added ({result.InputPackets} -> {result.OutputPackets}), "
                + $"min DTS margin {sets.Min(s => s.MarginTicks) / 90.0:0.0} ms; {verdict}"));
            File.WriteAllLines(Path.Combine(outputDirectory, title.Clip + "_bd", "inject-ig.txt"),
                [
                    string.Create(CultureInfo.InvariantCulture, $"source {m2tsPath} ({result.InputPackets} packets)"),
                    _report[^1],
                    "state target_pts pts ics_dts first_arrival last_arrival first_spn packets bytes margin chapter",
                    .. sets.Select(s => string.Create(CultureInfo.InvariantCulture,
                        $"{s.State} {s.TargetPts} {s.Pts} {s.IcsDts} {s.FirstArrival} {s.LastArrival} {s.FirstSpn} {s.Packets} {s.Bytes} {s.MarginTicks} {(s.AtChapter ? 1 : 0)}")),
                ]);
        }

        private void Note(string line) => _report.Add(line);
    }
}
