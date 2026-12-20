// Linux and macOS system layer. The window runs as the normal user and only reads;
// changes go through a short elevated run of this same binary ("--apply <file>"),
// started with pkexec (Linux) or the macOS administrator prompt. Nothing stays resident.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;

namespace HappKs {

public interface IRunner {
    /// Runs a program with an argument list (no shell). Returns stdout (+stderr when merge).
    string Run(string file, string[] args, string stdin = null, bool check = true, bool merge = false);
}

public sealed class RealRunner : IRunner {
    public string Run(string file, string[] args, string stdin = null, bool check = true, bool merge = false) {
        var si = new ProcessStartInfo(file) {
            UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true,
            RedirectStandardInput = stdin != null, CreateNoWindow = true
        };
        foreach (var a in args) si.ArgumentList.Add(a);
        si.Environment["LC_ALL"] = "C";
        Process p;
        try { p = Process.Start(si); } catch (Exception) { if (check) throw new KsError(L.T("e_noprog", file)); return ""; }
        using (p) {
            if (stdin != null) { p.StandardInput.Write(stdin); p.StandardInput.Close(); }
            var o = p.StandardOutput.ReadToEndAsync(); var e = p.StandardError.ReadToEndAsync();
            if (!p.WaitForExit(120000)) { try { p.Kill(); } catch (Exception) { } throw new KsError(L.T("e_noanswer", Path.GetFileName(file))); }
            if (check && p.ExitCode != 0) {
                string msg = (e.Result + "\n" + o.Result).Trim().Split('\n')[0].Trim();
                throw new KsError(Path.GetFileName(file) + ": " + (msg.Length > 0 ? msg : "exit " + p.ExitCode));
            }
            return merge ? o.Result + "\n" + e.Result : o.Result;
        }
    }
}

public abstract class UnixBackend : IBackend {
    protected readonly IRunner run;
    protected UnixBackend(IRunner r) { run = r; }
    /// Prefix for every file path; tests point it at a temp folder.
    public string Root = "";
    protected string F(string p) { return Root + p; }
    public abstract string StateDir { get; }
    public string JournalPath { get { return Path.Combine(StateDir, "state.json"); } }
    protected static string[] A(params string[] a) { return a; }

    // ------------------------------------------------------------ read (normal user)

    public void Read(Settings cfg, out Snapshot snap, out Firewall fw) {
        snap = ReadSnapshot(cfg);
        fw = ReadFirewall(File.Exists(JournalPath) ? SafeRead(JournalPath) : null);
    }

    static string SafeRead(string f) { try { return File.ReadAllText(f); } catch (Exception) { return null; } }

    /// Rule tables are root-only; the journal is written only after rules loaded without error.
    public static Firewall ReadFirewall(string journalText) {
        var fw = new Firewall();
        Journal j = null;
        if (journalText != null) try { j = Json.ReadJournal(journalText); } catch (Exception) { }
        foreach (var p in new[] { "Domain", "Private", "Public" }) { fw.Enabled[p] = true; fw.Block[p] = j != null; }
        if (j != null) {
            fw.Journal = j;
            fw.Rules.Add(new FwRule { Id = "firewall", Group = Logic.Group, Active = true, Dir = "Out", Action = "Allow", Name = "Happ Kill Switch" });
        }
        return fw;
    }

    protected abstract Snapshot ReadSnapshot(Settings cfg);

    public static void FindProcesses(Snapshot s, Settings cfg, IEnumerable<Tuple<int, string>> procs) {
        var list = procs.ToList();
        string client = cfg.Client.ToLowerInvariant();
        // The whole path: on macOS the VPN may live in an extension whose own name says nothing.
        // Our own window has "happ" in its name too and must not count.
        s.ClientRunning = list.Select(p => p.Item2.ToLowerInvariant())
            .Any(p => p.Contains(client) && !p.Contains("killswitch") && !p.Contains("kill-switch"));
        s.CorePrograms = list.Where(p => cfg.Cores.Any(c => Path.GetFileName(p.Item2).Equals(c, StringComparison.OrdinalIgnoreCase)))
                             .Select(p => p.Item2).Distinct().ToList();
    }

    // Where the system sends ordinary internet traffic. Reserved test addresses are no good here:
    // VPN clients often route them past the tunnel. Only the route table is asked, nothing is sent.
    protected static readonly string[] Probes = { "93.184.215.14", "151.101.1.140", "142.250.74.46" };
    protected const string Probe6 = "2a00:1450:4001:81b::200e";
    protected static string RouteDev(Func<string, string> dev) {
        return Probes.Select(dev).Where(d => d != null).GroupBy(d => d).OrderByDescending(g => g.Count()).Select(g => g.Key).FirstOrDefault();
    }
    protected static int IndexOf(Snapshot s, string dev) { var a = dev == null ? null : s.ByName(dev); return a == null ? -1 : a.Index; }

    // ------------------------------------------------------------ settings (~/.config/happ-killswitch)

    static string SettingsPath() {
        string home = Environment.GetEnvironmentVariable("XDG_CONFIG_HOME");
        if (string.IsNullOrEmpty(home)) home = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".config");
        return Path.Combine(home, "happ-killswitch", "settings.json");
    }
    public Settings LoadSettings() {
        Settings s;
        try { var f = SettingsPath(); s = File.Exists(f) ? Json.ReadSettings(File.ReadAllText(f)) : new Settings(); }
        catch (Exception) { s = new Settings(); }
        s.BindPrograms = false;    // pf / nftables match addresses, not programs
        return s;
    }
    public void SaveSettings(Settings s) {
        var f = SettingsPath(); Directory.CreateDirectory(Path.GetDirectoryName(f));
        File.WriteAllText(f, Json.WriteSettings(s));
    }

    // ------------------------------------------------------------ apply

    public void Apply(string action, Policy policy) {
        if (action == "on" && policy == null) throw new KsError(L.T("e_nothing"));
        string file = Path.Combine(Path.GetTempPath(), "happ-killswitch-" + Guid.NewGuid().ToString("N") + ".json");
        File.WriteAllText(file, Json.Payload(action, policy, null));
        try { Elevate(Environment.ProcessPath, file); }
        finally { try { File.Delete(file); } catch (Exception) { } }
    }

    protected abstract void Elevate(string self, string payloadFile);

    /// Root side. Re-validates the payload, then changes the firewall.
    public void ApplyAsRoot(string payloadText) {
        string action; Policy p = Json.ReadPayload(payloadText, out action);
        if (action == "on") {
            if (p == null || p.Servers.Count == 0) throw new KsError(L.T("e_nothing"));
            foreach (var r in p.Rules) r.Check();
            if (p.Tunnel != null) UnixParse.Iface(p.Tunnel);
        }
        Directory.CreateDirectory(StateDir);
        if (action == "on") On(p);
        else if (action == "off") Off(false);
        else if (action == "panic") Off(true);
        else throw new KsError(L.T("e_unknown_action"));
    }

    protected abstract void On(Policy p);
    protected abstract void Off(bool removeOld);

    protected void WriteJournal(Policy p, Dictionary<string, object> extra) {
        var d = new Dictionary<string, object> {
            { "tunnel", p.Tunnel }, { "rules", new List<object>() }, { "outbound", new Dictionary<string, object>() },
            { "endpoints", p.Servers.Select(e => (object)new Dictionary<string, object> { { "address", e.Address }, { "port", e.Port }, { "protocol", e.Protocol } }).ToList() } };
        if (extra != null) foreach (var kv in extra) d[kv.Key] = kv.Value;
        string tmp = JournalPath + ".tmp";
        File.WriteAllText(tmp, new MiniJson().Serialize(d));
        File.Move(tmp, JournalPath, true);
    }

    protected static string Sh(string s) { return "'" + s.Replace("'", "'\\''") + "'"; }
}

// ================================================================ Linux: nftables

public sealed class LinuxBackend : UnixBackend {
    public LinuxBackend(IRunner r) : base(r) { }
    public override string StateDir { get { return F("/var/lib/happ-killswitch"); } }
    string Unit { get { return F("/etc/systemd/system/happ-killswitch.service"); } }

    protected override Snapshot ReadSnapshot(Settings cfg) {
        var s = new Snapshot();
        var phys = new HashSet<string>(Directory.Exists(F("/sys/class/net"))
            ? Directory.GetDirectories(F("/sys/class/net")).Where(d => Directory.Exists(Path.Combine(d, "device"))).Select(Path.GetFileName)
            : Enumerable.Empty<string>());
        s.Adapters = UnixParse.LinuxAdapters(run.Run("ip", A("-j", "addr", "show")), phys);
        s.BestV4 = IndexOf(s, RouteDev(ip => UnixParse.LinuxRouteDev(run.Run("ip", A("-j", "route", "get", ip), null, false))));
        s.BestV6 = IndexOf(s, UnixParse.LinuxRouteDev(run.Run("ip", A("-j", "-6", "route", "get", Probe6), null, false)));
        FindProcesses(s, cfg, Procs(F("/proc")));
        var tun = new HashSet<string>(s.Adapters.Where(a => a.Virtual && a.Name != "lo").SelectMany(a => a.Addresses));
        s.Peers = UnixParse.Peers(UnixParse.LinuxSs(run.Run("ss", A("-Htn", "state", "established"), null, false)), tun);
        string mode = run.Run("gsettings", A("get", "org.gnome.system.proxy", "mode"), null, false);
        if (mode.Contains("manual")) {
            s.ProxyEnabled = true;
            string host = run.Run("gsettings", A("get", "org.gnome.system.proxy.socks", "host"), null, false)
                        + run.Run("gsettings", A("get", "org.gnome.system.proxy.http", "host"), null, false);
            s.ProxyLoopback = host.Contains("127.0.0.1") || host.Contains("localhost");
        }
        return s;
    }

    static IEnumerable<Tuple<int, string>> Procs(string root) {
        if (!Directory.Exists(root)) yield break;
        foreach (var dir in Directory.GetDirectories(root)) {
            int pid; if (!int.TryParse(Path.GetFileName(dir), out pid)) continue;
            string exe = null;
            try { exe = new FileInfo(Path.Combine(dir, "exe")).LinkTarget; } catch (Exception) { }
            if (exe == null) try { exe = File.ReadAllText(Path.Combine(dir, "comm")).Trim(); } catch (Exception) { }
            if (exe != null) yield return Tuple.Create(pid, exe);
        }
    }

    protected override void Elevate(string self, string payloadFile) {
        if (!File.Exists(F("/usr/bin/pkexec")))
            throw new KsError(L.T("e_nopkexec", "sudo " + Sh(self) + " --apply " + Sh(payloadFile)));
        run.Run("/usr/bin/pkexec", A(self, "--apply", payloadFile));
    }

    string NftPath() {
        foreach (var p in new[] { "/usr/sbin/nft", "/sbin/nft", "/usr/bin/nft" }) if (File.Exists(F(p))) return p;
        throw new KsError(L.T("e_nonft"));
    }

    protected override void On(Policy p) {
        string nft = NftPath(), rules = Path.Combine(StateDir, "rules.nft");
        string text = UnixParse.Nft(p);
        run.Run(nft, A("-c", "-f", "-"), text);              // dry run first
        File.WriteAllText(rules, text);
        run.Run(nft, A("-f", rules));                        // atomic replace of our table
        foreach (var t in UnixParse.OldNftTables(run.Run(nft, A("list", "tables"))))
            run.Run(nft, ("delete table " + t).Split(' '), null, false);   // older kill switches, after ours is live
        if (File.Exists(F("/bin/systemctl")) || File.Exists(F("/usr/bin/systemctl"))) {
            File.WriteAllText(Unit, UnixParse.SystemdUnit(nft, rules));
            run.Run("systemctl", A("daemon-reload"), null, false);
            run.Run("systemctl", A("enable", "happ-killswitch.service"), null, false);
        }
        WriteJournal(p, null);
    }

    protected override void Off(bool removeOld) {
        string nft = NftPath();
        run.Run(nft, A("delete", "table", "inet", UnixParse.NftTable), null, false);
        if (removeOld) foreach (var t in UnixParse.OldNftTables(run.Run(nft, A("list", "tables"), null, false)))
            run.Run(nft, ("delete table " + t).Split(' '), null, false);
        if (File.Exists(Unit)) {
            run.Run("systemctl", A("disable", "happ-killswitch.service"), null, false);
            File.Delete(Unit);
            run.Run("systemctl", A("daemon-reload"), null, false);
        }
        foreach (var f in new[] { JournalPath, Path.Combine(StateDir, "rules.nft") }) if (File.Exists(f)) File.Delete(f);
    }
}

// ================================================================ macOS: pf

public sealed class MacBackend : UnixBackend {
    public MacBackend(IRunner r) : base(r) { }
    public override string StateDir { get { return F("/Library/Application Support/HappKillSwitch"); } }
    string Plist { get { return F("/Library/LaunchDaemons/com.happ.killswitch.plist"); } }
    const string OldAnchor = "com.apple/000.kernel_happ_portable_v1";

    protected override Snapshot ReadSnapshot(Settings cfg) {
        var s = new Snapshot();
        s.Adapters = UnixParse.MacAdapters(run.Run("/sbin/ifconfig", A()));
        s.BestV4 = IndexOf(s, RouteDev(ip => UnixParse.MacRouteDev(run.Run("/sbin/route", A("-n", "get", ip), null, false))));
        s.BestV6 = IndexOf(s, UnixParse.MacRouteDev(run.Run("/sbin/route", A("-n", "get", "-inet6", Probe6), null, false)));
        FindProcesses(s, cfg, UnixParse.MacPs(run.Run("/bin/ps", A("-axo", "pid=,comm="))));
        var tun = new HashSet<string>(s.Adapters.Where(a => a.Virtual).SelectMany(a => a.Addresses));
        s.Peers = UnixParse.Peers(UnixParse.MacNetstat(run.Run("/usr/sbin/netstat", A("-an", "-p", "tcp"), null, false)), tun);
        bool en, lb; UnixParse.MacProxy(run.Run("/usr/sbin/scutil", A("--proxy"), null, false), out en, out lb);
        s.ProxyEnabled = en; s.ProxyLoopback = lb;
        return s;
    }

    protected override void Elevate(string self, string payloadFile) {
        string sh = Sh(self) + " --apply " + Sh(payloadFile);
        string apple = "do shell script \"" + sh.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\" with administrator privileges";
        run.Run("/usr/bin/osascript", A("-e", apple));
    }

    string Token() {
        try {
            if (!File.Exists(JournalPath)) return null;
            var d = new MiniJson().Deserialize<Dictionary<string, object>>(File.ReadAllText(JournalPath));
            object t; return d != null && d.TryGetValue("token", out t) && t is string ? (string)t : null;
        } catch (Exception) { return null; }
    }

    protected override void On(Policy p) {
        string rules = Path.Combine(StateDir, "pf.rules");
        File.WriteAllText(rules, UnixParse.Pf(p));
        run.Run("/sbin/pfctl", A("-n", "-a", UnixParse.PfAnchor, "-f", rules));          // syntax check only
        // pf reference: kept across re-apply, released on Off
        string token = Token() ?? UnixParse.PfToken(run.Run("/sbin/pfctl", A("-E"), null, false, true));
        bool fresh = !File.Exists(JournalPath);
        try {
            run.Run("/sbin/pfctl", A("-a", UnixParse.PfAnchor, "-f", rules));
            run.Run("/sbin/pfctl", A("-a", OldAnchor, "-F", "rules"), null, false);       // older portable version
            File.WriteAllText(Plist, UnixParse.LaunchDaemon(rules));
            WriteJournal(p, new Dictionary<string, object> { { "token", token }, { "tunnelAddrs", p.TunnelAddresses }, { "byAddress", true } });
        } catch (Exception) {
            // Never leave the internet blocked while the window says OFF.
            if (fresh) {
                run.Run("/sbin/pfctl", A("-a", UnixParse.PfAnchor, "-F", "rules"), null, false);
                if (token != null) run.Run("/sbin/pfctl", A("-X", token), null, false);
                foreach (var f in new[] { Plist, rules }) try { File.Delete(f); } catch (Exception) { }
            }
            throw;
        }
    }

    protected override void Off(bool removeOld) {
        run.Run("/sbin/pfctl", A("-a", UnixParse.PfAnchor, "-F", "rules"), null, false);
        string token = Token();
        if (token != null) run.Run("/sbin/pfctl", A("-X", token), null, false);
        if (removeOld) run.Run("/sbin/pfctl", A("-a", OldAnchor, "-F", "rules"), null, false);
        if (File.Exists(Plist)) { run.Run("/bin/launchctl", A("bootout", "system/com.happ.killswitch"), null, false); File.Delete(Plist); }
        foreach (var f in new[] { JournalPath, Path.Combine(StateDir, "pf.rules") }) if (File.Exists(f)) File.Delete(f);
    }
}

// Newest release on GitHub: one GET of public data, nothing about the user is sent.
public static class UnixUpdates {
    public static string LatestTag() {
        using (var http = new System.Net.Http.HttpClient { Timeout = TimeSpan.FromSeconds(8) }) {
            http.DefaultRequestHeaders.UserAgent.ParseAdd("HappKillSwitch/" + AppInfo.Version);
            http.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
            return Json.ReleaseTag(http.GetStringAsync(AppInfo.LatestApi).GetAwaiter().GetResult());
        }
    }
    public static void OpenPage() {
        try {
            var psi = new System.Diagnostics.ProcessStartInfo(OperatingSystem.IsMacOS() ? "/usr/bin/open" : "xdg-open") { UseShellExecute = false };
            psi.ArgumentList.Add(AppInfo.LatestPage);
            System.Diagnostics.Process.Start(psi);
        } catch (Exception) { }
    }
}
}
