// Renders the Linux/macOS window for fake states into PNG files.
// Uses the fakes from tests/Tests.cs; no system layer is compiled in.
using System;
using System.IO;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using HappKs;

sealed class NoSystem : IBackend {
    public void Read(Settings c, out Snapshot s, out Firewall f) { throw new InvalidOperationException("preview"); }
    public void Apply(string a, Policy p) { throw new InvalidOperationException("preview"); }
    public Settings LoadSettings() { return new Settings(); }
    public void SaveSettings(Settings s) { }
}

static class UnixPreview {
    [STAThread]
    static int Main(string[] args) {
        string dir = args.Length > 0 ? args[0] : ".";
        Directory.CreateDirectory(dir);
        var busy = Fake.Snap(peers: 0);
        busy.Peers.Add(new Peer { Ep = Fake.Server, Connections = 79 });
        foreach (var a in new[] { "198.51.100.5", "198.51.100.6" }) busy.Peers.Add(new Peer { Ep = Endpoint.Make(a, 443, "tcp"), Connections = 1 });
        KsApp.Backend = new NoSystem();
        KsApp.AfterShow = async w => {
            foreach (var lang in new[] { "ru", "en", "zh" }) {
                L.Lang = lang;
                var cases = new[] {
                    Tuple.Create("1-pick", Screens.Build(busy, Fake.Fw(), new Settings()), false),
                    Tuple.Create("2-info", Screens.Build(busy, Fake.Fw(), new Settings()), true),
                    Tuple.Create("3-protected", Screens.Build(Fake.Snap(), Fake.Fw(armed: true), new Settings()), false),
                    Tuple.Create("5-vpn-lost", Screens.Build(Fake.Snap(tunUp: false, peers: 0), Fake.Fw(armed: true), new Settings()), false),
                    Tuple.Create("4-update", Screens.Build(Fake.Snap(), Fake.Fw(armed: true), new Settings()), false),
                };
                foreach (var c in cases) {
                    w.Show(c.Item2); w.Preview(c.Item3); w.PreviewUpdate(c.Item1 == "4-update" ? "v4.2.0" : null);
                    await Task.Delay(150);
                    var size = new PixelSize((int)w.ClientSize.Width, (int)w.ClientSize.Height);
                    using (var bmp = new RenderTargetBitmap(size)) { bmp.Render(w); bmp.Save(Path.Combine(dir, "unix-" + lang + "-" + c.Item1 + ".png")); }
                }
            }
            Console.WriteLine("ok");
            w.Close();
        };
        AppBuilder.Configure<KsApp>().UsePlatformDetect().WithInterFont().StartWithClassicDesktopLifetime(args);
        return 0;
    }
}

// The preview has no system layer: this stands in for it and does nothing.
namespace HappKs {
    static class UnixUpdates { public static string LatestTag() { return null; } public static void OpenPage() { } }
}
