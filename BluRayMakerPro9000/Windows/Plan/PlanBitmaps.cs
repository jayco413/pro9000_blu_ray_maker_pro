using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using BluRayMakerPro9000.Authoring.Production;
using BluRayMakerPro9000.Authoring.Simulation;

namespace BluRayMakerPro9000.Windows.Plan
{
    /// <summary>
    /// Loads and keeps the images of a plan for drawing: menu backgrounds (<c>bg/&lt;menu id&gt;.png</c>) and the raw
    /// RGBA button and hint images (via <see cref="PlanImages"/>, premultiplied BGRA). Files are only read. An image that
    /// cannot be loaded is remembered as missing and reported once in <see cref="TakeProblems"/>.
    /// </summary>
    internal sealed class PlanBitmaps : IDisposable
    {
        private readonly string _planDirectory;
        private readonly Dictionary<string, Bitmap?> _cache = new(StringComparer.OrdinalIgnoreCase);
        private readonly List<string> _problems = [];

        /// <summary>Initializes a new instance of the <see cref="PlanBitmaps"/> class.</summary>
        public PlanBitmaps(string planDirectory) => _planDirectory = planDirectory;

        /// <summary>Returns the path of a menu's background picture.</summary>
        public static string BackgroundPath(string planDirectory, string menuId) => Path.Combine(planDirectory, "bg", menuId + ".png");

        /// <summary>Returns a menu's background, or null when it is missing.</summary>
        public Bitmap? Background(string menuId)
        {
            string path = BackgroundPath(_planDirectory, menuId);
            return Get("bg|" + path, () => new Bitmap(path), $"The background of menu {menuId} ({path})");
        }

        /// <summary>Returns one of a button's images, or null when it is missing or malformed.</summary>
        public Bitmap? Button(PlanButton button, ButtonImageState state)
        {
            ArgumentNullException.ThrowIfNull(button);
            string relative = PlanImages.ImagePath(button, state);
            return Get(
                $"rgba|{relative}|{button.Width}x{button.Height}",
                () => FromPremultipliedBgra(PlanImages.LoadButtonImage(button, state, _planDirectory), button.Width, button.Height),
                $"The {state.ToString().ToLowerInvariant()} image of button {button.Id} ({button.Name}, {relative})");
        }

        /// <summary>Returns an in-film menu hint image, or null when it is missing or malformed.</summary>
        public Bitmap? Hint(PlanHint hint)
        {
            ArgumentNullException.ThrowIfNull(hint);
            return Get(
                $"rgba|{hint.Image}|{hint.Width}x{hint.Height}",
                () => FromPremultipliedBgra(PlanImages.LoadHintImage(hint, _planDirectory), hint.Width, hint.Height),
                $"The in-film menu hint ({hint.Image})");
        }

        /// <summary>Returns the problems found since the last call, and forgets them.</summary>
        public IReadOnlyList<string> TakeProblems()
        {
            List<string> problems = [.. _problems];
            _problems.Clear();
            return problems;
        }

        /// <summary>Makes a bitmap from premultiplied BGRA bytes (rows top to bottom, width x 4 bytes each).</summary>
        public static WriteableBitmap FromPremultipliedBgra(byte[] bgra, int width, int height)
        {
            ArgumentNullException.ThrowIfNull(bgra);
            WriteableBitmap bitmap = new(new PixelSize(width, height), new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Premul);
            using ILockedFramebuffer buffer = bitmap.Lock();
            int rowBytes = width * 4;
            for (int y = 0; y < height; y++)
            {
                Marshal.Copy(bgra, y * rowBytes, buffer.Address + (y * buffer.RowBytes), rowBytes);
            }

            return bitmap;
        }

        /// <inheritdoc />
        public void Dispose()
        {
            foreach (Bitmap? bitmap in _cache.Values)
            {
                bitmap?.Dispose();
            }

            _cache.Clear();
        }

        private Bitmap? Get(string key, Func<Bitmap> load, string what)
        {
            if (_cache.TryGetValue(key, out Bitmap? cached))
            {
                return cached;
            }

            Bitmap? bitmap = null;
            try
            {
                bitmap = load();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or ArgumentException or NotSupportedException or InvalidOperationException)
            {
                _problems.Add($"{what} could not be loaded: {ex.Message}");
            }

            _cache[key] = bitmap;
            return bitmap;
        }
    }
}
