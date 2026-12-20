// Linux / macOS entry point.
//   happ-killswitch              -> window (normal user, reads only)
//   happ-killswitch --apply F    -> short root run started by the window via pkexec / osascript
// Any other OS stops here, before anything touches the network.
using System;
using System.IO;
using System.Runtime.InteropServices;
using Avalonia;

namespace HappKs {

static class UnixMain {
    [DllImport("libc", EntryPoint = "geteuid")] static extern uint GetEuid();

    /// InvariantGlobalization hides the culture: read the usual locale variables instead.
    static string SystemLanguage() {
        foreach (var v in new[] { "LC_ALL", "LC_MESSAGES", "LANGUAGE", "LANG" }) {
            string s = Environment.GetEnvironmentVariable(v);
            if (!string.IsNullOrEmpty(s) && s != "C" && s != "POSIX") return s;
        }
        if (OperatingSystem.IsMacOS()) {
            try {   // GUI apps on macOS start without LANG
                string s = new RealRunner().Run("/usr/bin/defaults", new[] { "read", "-g", "AppleLocale" }, null, false);
                if (!string.IsNullOrWhiteSpace(s)) return s.Trim();
            } catch (Exception) { }
        }
        return "en";
    }

    static UnixBackend Backend() {
        if (OperatingSystem.IsLinux()) return new LinuxBackend(new RealRunner());
        if (OperatingSystem.IsMacOS()) return new MacBackend(new RealRunner());
        return null;
    }

    /// What the program sees, for bug reports: reads only, server addresses are masked.
    static void Diag(UnixBackend backend) {
        var cfg = backend.LoadSettings(); L.Lang = cfg.Lang ?? SystemLanguage();
        Snapshot s; Firewall fw; backend.Read(cfg, out s, out fw);
        Console.WriteLine("version " + AppInfo.Version + " | " + RuntimeInformation.OSDescription);
        Console.WriteLine("happ running: " + s.ClientRunning + " | cores: " + s.CorePrograms.Count + " | proxy: " + s.ProxyEnabled + "/" + s.ProxyLoopback);
        foreach (var a in s.Adapters)
            if (a.Addresses.Count > 0) Console.WriteLine("  " + a.Name + (a.Up ? " up" : " down") + (a.Virtual ? " virtual" : "") + (a.Index == s.BestV4 ? " <- internet" : "") + (a.Index == s.BestV6 ? " <- ipv6" : ""));
        foreach (var p in Logic.Ranked(s)) Console.WriteLine("  direct: " + p.Ep.Masked() + " x" + p.Connections);
        var v = Screens.Build(s, fw, cfg);
        Console.WriteLine(Screens.Word(v) + " | " + v.Title + " | " + v.Detail);
    }

    [STAThread]
    static int Main(string[] args) {
        var backend = Backend();
        if (backend == null) {
            Console.Error.WriteLine("This build is for Linux and macOS (Windows: HappKillSwitch.exe). Nothing was changed.");
            return 2;
        }
        if (args.Length == 2 && args[0] == "--apply") {
            if (GetEuid() != 0) { Console.Error.WriteLine(L.T("e_needroot")); return 3; }
            try { backend.ApplyAsRoot(File.ReadAllText(args[1])); return 0; }
            catch (Exception e) { Console.Error.WriteLine(e is KsError ? e.Message : e.Message); return 1; }
        }
        if (args.Length == 1 && args[0] == "--diag") { Diag(backend); return 0; }
        L.Lang = backend.LoadSettings().Lang ?? SystemLanguage();
        KsApp.Backend = backend;
        AppBuilder.Configure<KsApp>().UsePlatformDetect().WithInterFont().StartWithClassicDesktopLifetime(args);
        return 0;
    }
}
}
