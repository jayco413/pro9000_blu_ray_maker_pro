using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using BluRayMakerPro9000.Authoring.Production;

namespace BluRayMakerPro9000.Ui.Tests
{
    /// <summary>
    /// A small synthetic disc plan written to a temporary folder with generated images: a still main menu with two
    /// buttons (Film plays title 1, Extra plays title 2) and a label, two titles, and the in-film menu with its hint.
    /// Every image is one solid color so tests can check pixels.
    /// </summary>
    internal sealed class PlanTestFiles : IDisposable
    {
        public const int Film = 1;
        public const int Extra = 2;
        public const int Label = 3;
        public const int Idle = 4001;
        public const int InFilmMenu = 4002;

        public static readonly (byte R, byte G, byte B) BackgroundColor = (0, 100, 0);
        public static readonly (byte R, byte G, byte B) NormalColor = (40, 80, 200);
        public static readonly (byte R, byte G, byte B) SelectedColor = (240, 200, 0);
        public static readonly (byte R, byte G, byte B) ActivatedColor = (220, 30, 30);
        public static readonly (byte R, byte G, byte B) LabelColor = (250, 250, 250);
        public static readonly (byte R, byte G, byte B) HintColor = (200, 0, 200);

        public PlanTestFiles(Func<AuthoringPlan, AuthoringPlan>? change = null)
        {
            Root = Path.Combine(Path.GetTempPath(), "BluRayMakerPro9000.Ui.Tests", Guid.NewGuid().ToString("N"));
            PlanDirectory = Path.Combine(Root, "plan");
            Directory.CreateDirectory(Path.Combine(PlanDirectory, "img"));
            Directory.CreateDirectory(Path.Combine(PlanDirectory, "bg"));
            Plan = (change ?? (p => p))(CreatePlan());
            PlanPath = Path.Combine(PlanDirectory, "disc-plan.json");
            File.WriteAllText(PlanPath, Plan.ToJson());

            SolidPng(Path.Combine(PlanDirectory, "bg", "main.png"), 1920, 1080, BackgroundColor);
            foreach (PlanButton button in Plan.Menus.SelectMany(m => m.Pages).SelectMany(p => p.Buttons))
            {
                bool label = button.Id == Label;
                SolidRgba(Path.Combine(PlanDirectory, button.Normal), button.Width, button.Height, label ? LabelColor : NormalColor);
                SolidRgba(Path.Combine(PlanDirectory, button.Selected), button.Width, button.Height, label ? LabelColor : SelectedColor);
                SolidRgba(Path.Combine(PlanDirectory, button.Activated), button.Width, button.Height, label ? LabelColor : ActivatedColor);
            }

            foreach (PlanHint hint in Plan.InFilmMenu?.Hints ?? [])
            {
                SolidRgba(Path.Combine(PlanDirectory, hint.Image), hint.Width, hint.Height, HintColor);
            }

            foreach (PlanMenu menu in Plan.Menus)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(PlanDirectory, menu.Video))!);
                File.WriteAllBytes(Path.Combine(PlanDirectory, menu.Video), new byte[200_000]);
                File.WriteAllBytes(Path.Combine(PlanDirectory, menu.Audio), new byte[100_000]);
            }
        }

        public string Root { get; }

        public string PlanDirectory { get; }

        public string PlanPath { get; }

        public AuthoringPlan Plan { get; }

        /// <summary>Creates a clips folder <c>&lt;Root&gt;/&lt;name&gt;</c> holding each title's <c>&lt;clip&gt;_bd/BDMV/STREAM/00000.m2ts</c> of the given sizes.</summary>
        public string CreateClips(string name, params long[] titleBytes)
        {
            string clips = Path.Combine(Root, name);
            for (int t = 0; t < Plan.Titles.Count && t < titleBytes.Length; t++)
            {
                string stream = Path.Combine(clips, Plan.Titles[t].Clip + "_bd", "BDMV", "STREAM");
                Directory.CreateDirectory(stream);
                using FileStream file = File.Create(Path.Combine(stream, "00000.m2ts"));
                file.SetLength(titleBytes[t]);
            }

            return clips;
        }

        public void Dispose()
        {
            try
            {
                Directory.Delete(Root, recursive: true);
            }
            catch (IOException)
            {
                // A test host may still hold an image; the temp folder is cleaned up by the system later.
            }
            catch (UnauthorizedAccessException)
            {
            }
        }

        private static AuthoringPlan CreatePlan()
        {
            return new AuthoringPlan(
                AuthoringPlan.FormatName,
                1,
                "Test Disc",
                "TEST_DISC",
                0,
                [
                    new PlanTitle("film", "The Film", "film", 2, 1, [new PlanChapter(1, 0, "Start"), new PlanChapter(2, 60, "Middle")]),
                    new PlanTitle("x-extra", "The Extra", "x-extra", 1, 0, [new PlanChapter(1, 0, "Start")]),
                ],
                [
                    new PlanMenu("main", "media/main.264", "media/main.ac3", true,
                    [
                        new PlanPage(0, 0xFFFF,
                        [
                            Button(Film, "Film", 200, 800, 300, 100, new PlanAction("playTitle", Title: 1), Extra),
                            Button(Extra, "Extra", 1000, 800, 300, 100, new PlanAction("playTitle", Title: 2), Film),
                            Button(Label, "Disc title", 200, 100, 600, 80, new PlanAction("none"), Label),
                        ]),
                    ]),
                ],
                new PlanInFilmMenu(Idle, InFilmMenu, 5.0, [new PlanHint(1920, 1080, "16:9", "img/hint.rgba", 200, 60, 1600, 50)]));
        }

        private static PlanButton Button(int id, string name, int x, int y, int width, int height, PlanAction action, int neighbor)
        {
            return new PlanButton(id, name, x, y, width, height, $"img/{id}n.rgba", $"img/{id}s.rgba", $"img/{id}a.rgba",
                id, id, neighbor, neighbor, action);
        }

        private static void SolidRgba(string path, int width, int height, (byte R, byte G, byte B) color)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            byte[] bytes = new byte[width * height * 4];
            for (int i = 0; i < bytes.Length; i += 4)
            {
                bytes[i] = color.R;
                bytes[i + 1] = color.G;
                bytes[i + 2] = color.B;
                bytes[i + 3] = 255;
            }

            File.WriteAllBytes(path, bytes);
        }

        private static void SolidPng(string path, int width, int height, (byte R, byte G, byte B) color)
        {
            byte[] bgra = new byte[width * height * 4];
            for (int i = 0; i < bgra.Length; i += 4)
            {
                bgra[i] = color.B;
                bgra[i + 1] = color.G;
                bgra[i + 2] = color.R;
                bgra[i + 3] = 255;
            }

            using WriteableBitmap bitmap = new(new PixelSize(width, height), new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Premul);
            using (ILockedFramebuffer buffer = bitmap.Lock())
            {
                for (int y = 0; y < height; y++)
                {
                    System.Runtime.InteropServices.Marshal.Copy(bgra, y * width * 4, buffer.Address + (y * buffer.RowBytes), width * 4);
                }
            }

            bitmap.Save(path, PngBitmapEncoderOptions.Default);
        }
    }
}
