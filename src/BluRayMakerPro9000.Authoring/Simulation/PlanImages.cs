using BluRayMakerPro9000.Authoring.Production;

namespace BluRayMakerPro9000.Authoring.Simulation
{
    /// <summary>
    /// Reads the plan's raw RGBA images (straight alpha, rows top to bottom, width x height x 4 bytes) and converts them
    /// to premultiplied BGRA (the byte order and alpha form of WPF's <c>Pbgra32</c> and Direct2D), with no UI dependency.
    /// </summary>
    public static class PlanImages
    {
        /// <summary>Converts straight-alpha RGBA bytes to premultiplied BGRA bytes.</summary>
        /// <param name="rgba">R, G, B, A per pixel.</param>
        /// <param name="width">Width in pixels.</param>
        /// <param name="height">Height in pixels.</param>
        /// <exception cref="ArgumentOutOfRangeException">The size is not positive.</exception>
        /// <exception cref="InvalidDataException">The byte count is not width x height x 4.</exception>
        public static byte[] ToPremultipliedBgra(ReadOnlySpan<byte> rgba, int width, int height)
        {
            long expected = ExpectedLength(width, height);
            if (rgba.Length != expected)
            {
                throw new InvalidDataException($"A {width}x{height} RGBA image needs {expected} bytes, got {rgba.Length}.");
            }

            byte[] bgra = new byte[rgba.Length];
            for (int i = 0; i < rgba.Length; i += 4)
            {
                int alpha = rgba[i + 3];
                bgra[i] = Premultiply(rgba[i + 2], alpha);
                bgra[i + 1] = Premultiply(rgba[i + 1], alpha);
                bgra[i + 2] = Premultiply(rgba[i], alpha);
                bgra[i + 3] = (byte)alpha;
            }

            return bgra;
        }

        /// <summary>Reads a raw RGBA file and converts it to premultiplied BGRA.</summary>
        /// <exception cref="FileNotFoundException">The file does not exist.</exception>
        /// <exception cref="InvalidDataException">The file's length is not width x height x 4.</exception>
        public static byte[] LoadPremultipliedBgra(string path, int width, int height)
        {
            ArgumentException.ThrowIfNullOrEmpty(path);
            long expected = ExpectedLength(width, height);
            FileInfo info = new(path);
            if (!info.Exists)
            {
                throw new FileNotFoundException($"The image {path} does not exist.", path);
            }

            if (info.Length != expected)
            {
                throw new InvalidDataException($"{path} has {info.Length} bytes; a {width}x{height} RGBA image needs {expected}.");
            }

            return ToPremultipliedBgra(File.ReadAllBytes(path), width, height);
        }

        /// <summary>Returns the path (relative to the plan) of one of a button's three images.</summary>
        public static string ImagePath(PlanButton button, ButtonImageState state)
        {
            ArgumentNullException.ThrowIfNull(button);
            return state switch
            {
                ButtonImageState.Normal => button.Normal,
                ButtonImageState.Selected => button.Selected,
                ButtonImageState.Activated => button.Activated,
                _ => throw new ArgumentOutOfRangeException(nameof(state), state, "Unknown image state."),
            };
        }

        /// <summary>Loads one of a button's images as premultiplied BGRA (<see cref="PlanButton.Width"/> x <see cref="PlanButton.Height"/>).</summary>
        /// <param name="button">The button.</param>
        /// <param name="state">Which image.</param>
        /// <param name="planDirectory">Directory the plan's relative paths are relative to.</param>
        public static byte[] LoadButtonImage(PlanButton button, ButtonImageState state, string planDirectory)
        {
            ArgumentNullException.ThrowIfNull(button);
            ArgumentNullException.ThrowIfNull(planDirectory);
            return LoadPremultipliedBgra(Path.Combine(planDirectory, ImagePath(button, state)), button.Width, button.Height);
        }

        /// <summary>Loads an in-film menu hint as premultiplied BGRA.</summary>
        public static byte[] LoadHintImage(PlanHint hint, string planDirectory)
        {
            ArgumentNullException.ThrowIfNull(hint);
            ArgumentNullException.ThrowIfNull(planDirectory);
            return LoadPremultipliedBgra(Path.Combine(planDirectory, hint.Image), hint.Width, hint.Height);
        }

        private static long ExpectedLength(int width, int height)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
            long expected = (long)width * height * 4;
            if (expected > int.MaxValue)
            {
                throw new ArgumentOutOfRangeException(nameof(width), $"A {width}x{height} image is too large.");
            }

            return expected;
        }

        private static byte Premultiply(byte channel, int alpha) => (byte)(((channel * alpha) + 127) / 255);
    }
}
