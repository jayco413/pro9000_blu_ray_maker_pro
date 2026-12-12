using BluRayMakerPro9000.Authoring.Graphics;

namespace BluRayMakerPro9000.IntegrationPoc
{
    /// <summary>Loads the raw RGBA button artwork written by make-test-media.sh (buttons/manifest.txt).</summary>
    public sealed class ButtonImageLibrary
    {
        private readonly Dictionary<string, (int Width, int Height)> _sizes = [];
        private readonly string _directory;

        /// <summary>Reads the manifest in <paramref name="directory"/>.</summary>
        public ButtonImageLibrary(string directory)
        {
            _directory = directory;
            foreach (string line in File.ReadAllLines(Path.Combine(directory, "manifest.txt")))
            {
                string[] parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                _sizes[parts[0]] = (int.Parse(parts[1]), int.Parse(parts[2]));
            }
        }

        /// <summary>Loads one state image of a button ("normal", "selected" or "activated").</summary>
        public RgbaImage Load(string name, string state)
        {
            (int width, int height) = _sizes[name];
            return new RgbaImage(width, height, File.ReadAllBytes(Path.Combine(_directory, $"{name}_{state}.rgba")));
        }
    }
}
