// Renders the window for several fake states and languages into PNG files.
// Built from Core.cs + Lang*.cs + Json.cs + Ui.cs + Tests.cs fakes; no Windows system layer inside.
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;
using HappKs;

sealed class NoSystem : IBackend {
    public void Read(Settings c, out Snapshot s, out Firewall f) { throw new InvalidOperationException("preview"); }
    public void Apply(string a, Policy p) { throw new InvalidOperationException("preview"); }
    public Settings LoadSettings() { return new Settings(); }
    public void SaveSettings(Settings s) { }
}

static class PreviewMain {
    static Snapshot Busy() {
        var s = Fake.Snap(peers: 0);
        s.Peers.Add(new Peer { Ep = Fake.Server, Connections = 79 });
        foreach (var a in new[] { "198.51.100.5", "198.51.100.6", "198.51.100.40" })
            s.Peers.Add(new Peer { Ep = Endpoint.Make(a, 443, "tcp"), Connections = 1 });
        return s;
    }

    static void Render(string dir, string name, HappKs.View v, bool info, string update = null) {
        using (var f = new MainForm(new NoSystem(), false)) {
            f.StartPosition = FormStartPosition.Manual; f.Location = new Point(-3000, -3000); f.ShowInTaskbar = false;
            f.Show(); Application.DoEvents();
            f.ShowInfo = info; f.UpdateTag = update;
            f.Show(v);
            using (var bmp = new Bitmap(f.ClientSize.Width, f.ClientSize.Height)) {
                f.DrawToBitmap(bmp, new Rectangle(Point.Empty, f.ClientSize));
                bmp.Save(Path.Combine(dir, name + ".png"), ImageFormat.Png);
            }
        }
    }

    [STAThread]
    static int Main(string[] args) {
        string dir = args.Length > 0 ? args[0] : ".";
        Directory.CreateDirectory(dir);
        foreach (var old in Directory.GetFiles(dir, "*.png")) File.Delete(old);
        Application.EnableVisualStyles();
        var wrong = new Settings { Servers = { Endpoint.Make("198.51.100.5", 443, "tcp") } };
        foreach (var lang in new[] { "ru", "en", "zh", "ja", "de", "vi" }) {
            L.Lang = lang;
            Render(dir, lang + "-1-pick", Screens.Build(Busy(), Fake.Fw(), new Settings()), false);
            Render(dir, lang + "-2-info", Screens.Build(Busy(), Fake.Fw(), new Settings()), true);
            Render(dir, lang + "-7-update", Screens.Build(Fake.Snap(), Fake.Fw(armed: true), new Settings()), false, "v4.2.0");
            if (lang != "ru" && lang != "en") continue;
            Render(dir, lang + "-3-wrong-server", Screens.Build(Busy(), Fake.Fw(), wrong), false);
            Render(dir, lang + "-4-protected", Screens.Build(Fake.Snap(), Fake.Fw(armed: true), new Settings()), false);
            Render(dir, lang + "-5-vpn-lost", Screens.Build(Fake.Snap(tunUp: false, peers: 0), Fake.Fw(armed: true), new Settings()), false);
            Render(dir, lang + "-6-old-killswitch", Screens.Build(Fake.Snap(), Fake.Fw(oldActive: true), new Settings()), false);
        }
        Console.WriteLine("ok");
        return 0;
    }
}

// The preview has no system layer: these stand in for it and do nothing.
namespace HappKs {
    static class WinUpdates { public static string LatestTag() { return null; } public static void OpenPage() { } }
    static class ErrorLog { public static void Write(string text, string file = null) { } }
}
