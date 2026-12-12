using System.Globalization;
using BluRayMakerPro9000.AppSupport.Diagnostics;
using BluRayMakerPro9000.Authoring.Production;

namespace BluRayMakerPro9000.AppSupport.Budget
{
    /// <summary>
    /// Computes the <see cref="DiscBudget"/> of a disc plan from file sizes only (no file is opened).
    /// </summary>
    /// <remarks>
    /// <para>Titles: the clip of title n is where <see cref="DiscBuilder"/> takes it from,
    /// <c>&lt;clips&gt;/&lt;clip&gt;_bd/BDMV/STREAM</c>; every <c>*.m2ts</c> there is counted (tsMuxeR writes
    /// <c>00000.m2ts</c>; the builder copies it byte for byte).</para>
    /// <para>Menus: measured from a built disc folder (<c>BDMV/STREAM/&lt;100 + m&gt;.m2ts</c>) when one is given, else
    /// estimated as (menu video + menu audio elementary stream bytes) x the mux overhead factor when the plan folder is
    /// given, else unknown. The IG stream of a menu is small (under 1 MiB by the IG budget) and is inside the overhead.</para>
    /// <para>A built disc (folder or ISO) is measured as a whole; when present, its size is the used figure (the reserve
    /// is not added to a measurement).</para>
    /// </remarks>
    public sealed class DiscBudgetCalculator
    {
        private readonly IStudioFileSystem _files;

        /// <summary>Creates a calculator over <paramref name="files"/>.</summary>
        public DiscBudgetCalculator(IStudioFileSystem files)
        {
            ArgumentNullException.ThrowIfNull(files);
            _files = files;
        }

        /// <summary>Computes the budget of <paramref name="plan"/>.</summary>
        /// <exception cref="ArgumentOutOfRangeException">The capacity, margin, reserve or overhead factor is out of range.</exception>
        public DiscBudget Calculate(AuthoringPlan plan, DiscBudgetOptions options)
        {
            ArgumentNullException.ThrowIfNull(plan);
            ArgumentNullException.ThrowIfNull(options);
            ArgumentException.ThrowIfNullOrEmpty(options.ClipsDirectory);
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(options.CapacityBytes);
            ArgumentOutOfRangeException.ThrowIfNegative(options.ReserveBytes);
            if (options.SafetyMarginFraction is < 0 or >= 1 || double.IsNaN(options.SafetyMarginFraction))
            {
                throw new ArgumentOutOfRangeException(nameof(options), options.SafetyMarginFraction, "The safety margin fraction must be in [0, 1).");
            }

            if (options.MenuMuxOverheadFactor < 1 || double.IsNaN(options.MenuMuxOverheadFactor))
            {
                throw new ArgumentOutOfRangeException(nameof(options), options.MenuMuxOverheadFactor, "The mux overhead factor must be at least 1.");
            }

            List<string> problems = [];
            List<TitleBudgetItem> titles = [];
            for (int t = 0; t < plan.Titles.Count; t++)
            {
                titles.Add(MeasureTitle(t, plan.Titles[t], options, problems));
            }

            string? builtDiscRoot = options.BuiltDiscPath is string built && _files.DirectoryExists(built) ? built : null;
            List<MenuBudgetItem> menus = [];
            for (int m = 0; m < plan.Menus.Count; m++)
            {
                menus.Add(SizeMenu(m, plan.Menus[m], builtDiscRoot, options, problems));
            }

            long? measured = MeasureDisc(options.BuiltDiscPath, problems);
            long titleBytes = titles.Sum(t => t.Bytes);
            long menuBytes = menus.Sum(m => m.Bytes);
            long planned = titleBytes + menuBytes + options.ReserveBytes;
            long margin = (long)Math.Floor(options.CapacityBytes * options.SafetyMarginFraction);
            return new DiscBudget(
                titles,
                menus,
                titleBytes,
                menuBytes,
                options.ReserveBytes,
                planned,
                measured,
                measured ?? planned,
                options.CapacityBytes,
                margin,
                options.CapacityBytes - margin,
                problems);
        }

        private TitleBudgetItem MeasureTitle(int index, PlanTitle title, DiscBudgetOptions options, List<string> problems)
        {
            string stream = Path.Combine(options.ClipsDirectory, title.Clip + "_bd", "BDMV", "STREAM");
            IReadOnlyList<string> files = _files.DirectoryExists(stream)
                ? _files.EnumerateFiles(stream, "*.m2ts", recursive: false).Order(StringComparer.OrdinalIgnoreCase).ToList()
                : [];
            if (files.Count == 0)
            {
                problems.Add($"Title {index + 1} ({title.Id}): no clip in {stream}.");
                return new TitleBudgetItem(index + 1, title.Id, title.Label, title.Clip, stream, files, 0, BudgetSizeSource.Unknown);
            }

            long bytes = files.Sum(f => _files.GetFileInfo(f).SizeBytes);
            return new TitleBudgetItem(index + 1, title.Id, title.Label, title.Clip, stream, files, bytes, BudgetSizeSource.Measured);
        }

        private MenuBudgetItem SizeMenu(int index, PlanMenu menu, string? builtDiscRoot, DiscBudgetOptions options, List<string> problems)
        {
            if (builtDiscRoot is not null)
            {
                string clip = Path.Combine(builtDiscRoot, "BDMV", "STREAM",
                    (DiscBuilder.FirstMenuNumber + index).ToString("D5", CultureInfo.InvariantCulture) + ".m2ts");
                if (_files.FileExists(clip))
                {
                    return new MenuBudgetItem(index, menu.Id, _files.GetFileInfo(clip).SizeBytes, BudgetSizeSource.Measured, $"Measured {clip}.");
                }
            }

            if (options.PlanDirectory is string planDirectory)
            {
                // Plan paths use forward slashes and may be absolute; GetFullPath normalizes both (no disk access).
                string video = Path.GetFullPath(Path.Combine(planDirectory, menu.Video));
                string audio = Path.GetFullPath(Path.Combine(planDirectory, menu.Audio));
                if (_files.FileExists(video) && _files.FileExists(audio))
                {
                    long elementary = _files.GetFileInfo(video).SizeBytes + _files.GetFileInfo(audio).SizeBytes;
                    long estimate = (long)Math.Ceiling(elementary * options.MenuMuxOverheadFactor);
                    return new MenuBudgetItem(index, menu.Id, estimate, BudgetSizeSource.Estimated,
                        string.Create(CultureInfo.InvariantCulture, $"Estimated: {elementary} elementary-stream bytes x {options.MenuMuxOverheadFactor}."));
                }

                problems.Add($"Menu {index} ({menu.Id}): its video {video} or audio {audio} is missing; its size is unknown.");
                return new MenuBudgetItem(index, menu.Id, 0, BudgetSizeSource.Unknown, "The menu's video or audio file is missing.");
            }

            problems.Add($"Menu {index} ({menu.Id}): no built disc or plan folder to size it from; its size is unknown.");
            return new MenuBudgetItem(index, menu.Id, 0, BudgetSizeSource.Unknown, "No built disc or plan folder was given.");
        }

        private long? MeasureDisc(string? path, List<string> problems)
        {
            if (path is null)
            {
                return null;
            }

            if (_files.FileExists(path))
            {
                return _files.GetFileInfo(path).SizeBytes;
            }

            if (_files.DirectoryExists(path))
            {
                return _files.EnumerateFiles(path, "*", recursive: true).Sum(f => _files.GetFileInfo(f).SizeBytes);
            }

            problems.Add($"The built disc {path} does not exist; it was not measured.");
            return null;
        }
    }
}
