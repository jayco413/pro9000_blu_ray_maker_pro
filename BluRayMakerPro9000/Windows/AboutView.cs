using System.Reflection;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace BluRayMakerPro9000.Windows
{
    /// <summary>Program name, version and the system it runs on.</summary>
    internal sealed class AboutView : UserControl
    {
        /// <summary>Initializes a new instance of the <see cref="AboutView"/> class.</summary>
        public AboutView()
        {
            Assembly assembly = typeof(AboutView).Assembly;
            string version = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "unknown";
            string company = assembly.GetCustomAttribute<AssemblyCompanyAttribute>()?.Company ?? string.Empty;
            using Stream logoStream = AssetLoader.Open(new Uri("avares://BluRayMakerPro9000/Assets/AppIcon-1024.png"));

            Content = new StackPanel
            {
                Margin = new Thickness(20),
                Spacing = 8,
                HorizontalAlignment = HorizontalAlignment.Center,
                Children =
                {
                    new Image { Source = new Bitmap(logoStream), Width = 128, Height = 128 },
                    ViewParts.Heading("Blu Ray Maker Pro 9000"),
                    new TextBlock { Name = "AboutVersion", Text = $"Version {version}", HorizontalAlignment = HorizontalAlignment.Center },
                    new TextBlock { Text = company, HorizontalAlignment = HorizontalAlignment.Center },
                    ViewParts.Hint($"{RuntimeInformation.OSDescription} · {RuntimeInformation.FrameworkDescription} · {RuntimeInformation.ProcessArchitecture}"),
                },
            };
        }
    }
}
