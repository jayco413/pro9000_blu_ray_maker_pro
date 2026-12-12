using BluRayMakerPro9000.Authoring.Production;
using BluRayMakerPro9000.Authoring.Simulation;

namespace BluRayMakerPro9000.Authoring.Tests.Simulation
{
    /// <summary>RGBA to premultiplied BGRA conversion.</summary>
    public sealed class PlanImagesTests
    {
        [Fact]
        public void ConvertsToPremultipliedBgra()
        {
            byte[] rgba =
            [
                255, 128, 0, 255, // opaque orange
                255, 255, 255, 0, // transparent white
                200, 100, 50, 128, // half transparent
            ];

            byte[] bgra = PlanImages.ToPremultipliedBgra(rgba, 3, 1);

            Assert.Equal(new byte[] { 0, 128, 255, 255, 0, 0, 0, 0, 25, 50, 100, 128 }, bgra);
        }

        [Fact]
        public void RejectsAWrongByteCount()
        {
            InvalidDataException error = Assert.Throws<InvalidDataException>(() => PlanImages.ToPremultipliedBgra(new byte[10], 2, 2));

            Assert.Contains("16 bytes", error.Message, StringComparison.Ordinal);
        }

        [Fact]
        public void RejectsANonPositiveSize()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => PlanImages.ToPremultipliedBgra([], 0, 1));
        }

        [Fact]
        public void LoadsAButtonImageRelativeToThePlanAndChecksTheFileLength()
        {
            string directory = Directory.CreateTempSubdirectory("bdmaker-images-").FullName;
            try
            {
                Directory.CreateDirectory(Path.Combine(directory, "img"));
                File.WriteAllBytes(Path.Combine(directory, "img", "n.rgba"), [10, 20, 30, 255, 10, 20, 30, 255]);
                File.WriteAllBytes(Path.Combine(directory, "img", "s.rgba"), [1, 2, 3]);
                PlanButton button = new(1, "b", 0, 0, 2, 1, "img/n.rgba", "img/s.rgba", "img/missing.rgba", 1, 1, 1, 1, new PlanAction("none"));

                byte[] normal = PlanImages.LoadButtonImage(button, ButtonImageState.Normal, directory);

                Assert.Equal(new byte[] { 30, 20, 10, 255, 30, 20, 10, 255 }, normal);
                Assert.Throws<InvalidDataException>(() => PlanImages.LoadButtonImage(button, ButtonImageState.Selected, directory));
                Assert.Throws<FileNotFoundException>(() => PlanImages.LoadButtonImage(button, ButtonImageState.Activated, directory));
                Assert.Equal("img/s.rgba", PlanImages.ImagePath(button, ButtonImageState.Selected));
            }
            finally
            {
                Directory.Delete(directory, recursive: true);
            }
        }
    }
}
