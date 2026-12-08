// Windows system layer. Reading is instant (registry + WinAPI, no PowerShell).
// Changing the firewall happens only in Apply(), only on a button press.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Management;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace HappKs {

public sealed class WinSystem : IBackend {
    const string FwRoot = @"SYSTEM\CurrentControlSet\Services\SharedAccess\Parameters\FirewallPolicy";
    const string JournalKey = Logic.JournalKey;
    // WFP sub-layer of the earlier C# "Happ-KillSwitch.exe".
    static readonly Guid OldWfpLayer = new Guid("db633512-47c6-4239-a235-8198a976e66c");

    // ------------------------------------------------------------ read

    public void Read(Settings cfg, out Snapshot snap, out Firewall fw) {
        snap = ReadSnapshot(cfg);
        fw = ReadFirewall();
    }

    static Snapshot ReadSnapshot(Settings cfg) {
        var s = new Snapshot();
        var ips = new Dictionary<int, List<string>>();
        foreach (var ni in NetworkInterface.GetAllNetworkInterfaces()) {
            try {
                var props = ni.GetIPProperties();
                int idx = -1;
                try { idx = props.GetIPv4Properties().Index; } catch (Exception) { }
                if (idx < 0) try { idx = props.GetIPv6Properties().Index; } catch (Exception) { }
                if (idx < 0) continue;
                ips[idx] = props.UnicastAddresses.Select(a => Norm(a.Address)).ToList();
            } catch (NetworkInformationException) { }
        }
        var scope = new ManagementScope(@"root\StandardCimv2");
        var q = new ObjectQuery("SELECT Name,InterfaceDescription,InterfaceIndex,InterfaceGuid,HardwareInterface,InterfaceOperationalStatus FROM MSFT_NetAdapter");
        using (var search = new ManagementObjectSearcher(scope, q))
            foreach (ManagementObject m in search.Get()) {
                var a = new Adapter {
                    Name = (string)m["Name"] ?? "", Description = (string)m["InterfaceDescription"] ?? "",
                    Index = Convert.ToInt32(m["InterfaceIndex"]), Guid = ((string)m["InterfaceGuid"] ?? "").ToUpperInvariant(),
                    Virtual = !(bool)(m["HardwareInterface"] ?? false), Up = Convert.ToInt32(m["InterfaceOperationalStatus"] ?? 0) == 1
                };
                List<string> l; if (ips.TryGetValue(a.Index, out l)) a.Addresses = l;
                s.Adapters.Add(a);
            }
        s.BestV4 = Best(IPAddress.Parse("198.51.100.1"));   // documentation address: route lookup only, nothing is sent
        s.BestV6 = Best(IPAddress.Parse("2001:db8::1"));

        var client = Procs(cfg.Client).FirstOrDefault(p => p.Item2 != null);
        s.ClientRunning = client != null;
        if (client != null) {
            string dir = Path.GetDirectoryName(client.Item2) + "\\";
            var cores = cfg.Cores.SelectMany(n => Procs(n).Select(p => Tuple.Create(p.Item1, p.Item2 ?? Guess(dir, n))))
                .Where(p => p.Item2 != null && p.Item2.StartsWith(dir, StringComparison.OrdinalIgnoreCase)).ToList();
            s.CorePrograms = cores.Select(c => c.Item2).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            var pids = new HashSet<int>(cores.Select(c => c.Item1));
            var virt = new HashSet<string>(s.Adapters.Where(a => a.Virtual).SelectMany(a => a.Addresses));
            var counts = new Dictionary<Endpoint, int>();
            foreach (var c in Tcp.Established()) {
                if (!pids.Contains(c.Pid) || virt.Contains(Norm(c.Local)) || IPAddress.IsLoopback(c.Remote)) continue;
                Endpoint ep; try { ep = Endpoint.Make(c.Remote.ToString(), c.Port, "tcp"); } catch (KsError) { continue; }
                int n; counts.TryGetValue(ep, out n); counts[ep] = n + 1;
            }
            s.Peers = counts.Select(kv => new Peer { Ep = kv.Key, Connections = kv.Value }).ToList();
        }
        using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Internet Settings")) {
            if (k != null) {
                s.ProxyEnabled = Convert.ToInt32(k.GetValue("ProxyEnable", 0)) == 1;
                s.ProxyLoopback = Regex.IsMatch((string)k.GetValue("ProxyServer", "") ?? "",
                    @"(^|[=;])(127\.\d+\.\d+\.\d+|localhost|\[?::1\]?)(:|;|$)", RegexOptions.IgnoreCase);
            }
        }
        return s;
    }

    // Plain text form without IPv6 zone ("%12"); ScopeId must not be touched on IPv4.
    static string Norm(IPAddress ip) {
        if (ip.IsIPv4MappedToIPv6) ip = ip.MapToIPv4();
        if (ip.AddressFamily == AddressFamily.InterNetworkV6) ip = new IPAddress(ip.GetAddressBytes());
        return ip.ToString();
    }

    static Firewall ReadFirewall() {
        var fw = new Firewall();
        using (var k = Registry.LocalMachine.OpenSubKey(FwRoot + @"\FirewallRules"))
            if (k != null) foreach (var id in k.GetValueNames()) fw.Rules.Add(FwRule.Parse(id, k.GetValue(id) as string));
        foreach (var pair in new[] { Tuple.Create("Domain", "DomainProfile"), Tuple.Create("Private", "StandardProfile"), Tuple.Create("Public", "PublicProfile") })
            using (var k = Registry.LocalMachine.OpenSubKey(FwRoot + "\\" + pair.Item2)) {
                fw.Enabled[pair.Item1] = k == null || Convert.ToInt32(k.GetValue("EnableFirewall", 1)) == 1;
                fw.Block[pair.Item1] = k != null && Convert.ToInt32(k.GetValue("DefaultOutboundAction", 0)) == 1;
            }
        using (var k = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Policies\Microsoft\WindowsFirewall\FirewallRules"))
            if (k != null) fw.ManagedRules = k.GetValueNames().Count(n => FwRule.Parse(n, k.GetValue(n) as string).OutboundAllow);
        using (var k = Registry.LocalMachine.OpenSubKey(JournalKey))
            if (k != null && k.GetValue("Journal") is string) fw.Journal = Json.ReadJournal((string)k.GetValue("Journal"));
        try { if (Wfp.HasLayer(OldWfpLayer)) fw.OldWfp.Add("WFP: Happ-KillSwitch.exe (old)"); } catch (Exception) { }
        return fw;
    }

    static int Best(IPAddress ip) {
        byte[] sa;
        if (ip.AddressFamily == AddressFamily.InterNetwork) { sa = new byte[16]; sa[0] = 2; Array.Copy(ip.GetAddressBytes(), 0, sa, 4, 4); }
        else { sa = new byte[28]; sa[0] = 23; Array.Copy(ip.GetAddressBytes(), 0, sa, 8, 16); }
        uint idx; return Native.GetBestInterfaceEx(sa, out idx) == 0 ? (int)idx : -1;
    }

    /// Path of a core whose process cannot be opened: the same name inside the Happ folder.
    static string Guess(string dir, string name) {
        foreach (var sub in new[] { "core", "tun", "tun2", "" }) {
            string f = Path.Combine(Path.Combine(dir, sub), name + ".exe");
            if (File.Exists(f)) return f;
        }
        return null;
    }

    static IEnumerable<Tuple<int, string>> Procs(string name) {
        foreach (var p in Process.GetProcessesByName(name)) {
            string path = null; int pid = p.Id;
            IntPtr h = Native.OpenProcess(0x1000, false, pid);
            if (h != IntPtr.Zero) {
                var sb = new StringBuilder(1024); int len = sb.Capacity;
                if (Native.QueryFullProcessImageName(h, 0, sb, ref len)) path = sb.ToString();
                Native.CloseHandle(h);
            }
            p.Dispose();
            yield return Tuple.Create(pid, path);
        }
    }

    // ------------------------------------------------------------ settings

    static string SettingsPath() {
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "HappKillSwitch", "settings.json");
    }
    public Settings LoadSettings() {
        try { var f = SettingsPath(); return File.Exists(f) ? Json.ReadSettings(File.ReadAllText(f)) : new Settings(); }
        catch (Exception) { return new Settings(); }
    }
    public void SaveSettings(Settings s) {
        var f = SettingsPath(); Directory.CreateDirectory(Path.GetDirectoryName(f));
        File.WriteAllText(f, Json.WriteSettings(s));
    }

    // ------------------------------------------------------------ apply

    public void Apply(string action, Policy policy) {
        var total = Stopwatch.StartNew();
        if (action == "on") { if (policy == null) throw new KsError(L.T("e_nothing")); foreach (var r in policy.Rules) r.Check(); }
        List<string> imported;
        try { imported = OldJournals.Collect(); }
        catch (Exception e) { ErrorLog.Write("old journals: " + e); imported = new List<string>(); }
        // Everything the script needs to know about the firewall is read here, from the registry,
        // in milliseconds: the script then only writes (no slow Get-NetFirewallRule over all rules).
        var fw = ReadFirewall();
        var extra = new Dictionary<string, object> {
            { "ours", fw.Rules.Where(r => r.Group == Logic.Group).Select(r => r.Id).ToList() },
            { "old", fw.Rules.Where(r => Logic.IsOldGroup(r.Group)).Select(r => r.Id).ToList() },
            { "oldGroups", Logic.OldGroups(fw) } };
        var want = new HashSet<string>(imported);
        if (fw.Journal != null) want.UnionWith(fw.Journal.Rules);
        extra["enable"] = fw.Rules.Where(r => want.Contains(r.Id) && !r.Active && r.Action == "Allow").Select(r => r.Id).ToList();
        if (action == "on") {
            List<string> local, remote; Logic.Guard(policy, out local, out remote);
            extra["guard"] = new Dictionary<string, object> { { "local", local }, { "remote", remote } };
        }
        string payload = Json.Payload(action, policy, imported, extra);
        string script;
        using (var s = typeof(WinSystem).Assembly.GetManifestResourceStream("apply.ps1"))
        using (var rd = new StreamReader(s, Encoding.UTF8)) script = rd.ReadToEnd();
        script = script.Replace("__ARGS__", Convert.ToBase64String(Encoding.UTF8.GetBytes(payload)));
        long prep = total.ElapsedMilliseconds;
        string output = PowerShell(script);
        long ps = total.ElapsedMilliseconds - prep;
        string expect = action == "on" ? "ON" : "OFF";
        if (!output.Contains(expect)) throw new KsError(L.T("e_notconfirmed"));
        if (action != "off") Wfp.RemoveLayer(OldWfpLayer);   // after our block is in place: no gap
        var steps = output.Split('\n').Select(l => l.Trim()).Where(l => l.StartsWith("T|")).Select(l => "  " + l.Substring(2).Replace("|", ": ") + " ms");
        ErrorLog.Write(action + ": total " + total.ElapsedMilliseconds + " ms (prepare " + prep + ", powershell " + ps + ")\n" + string.Join("\n", steps), "timing.log");
    }

    // The script goes in through stdin: with hundreds of firewall rules it is longer than the
    // 32 767-character command-line limit ("file name or extension is too long").
    // Errors come back as one plain line on stderr (not CLIXML) and exit code 1.
    const string Boot = "[Console]::OutputEncoding = [Text.Encoding]::UTF8\n" +
        "$ErrorActionPreference = 'Stop'\n" +
        "try {\n" +
        "  $b = (@($input) -join '') -replace '[^A-Za-z0-9+/=]', ''\n" +
        "  $s = [Text.Encoding]::UTF8.GetString([Convert]::FromBase64String($b))\n" +
        "  & ([scriptblock]::Create($s))\n" +
        "} catch {\n" +
        "  [Console]::Error.WriteLine($_.Exception.Message)\n" +
        "  exit 1\n" +
        "}\n";

    static string PowerShell(string script) {
        string root = Environment.GetFolderPath(Environment.SpecialFolder.System);
        var si = new ProcessStartInfo(Path.Combine(root, @"WindowsPowerShell\v1.0\powershell.exe"),
            "-NoLogo -NoProfile -NonInteractive -ExecutionPolicy Bypass -EncodedCommand " + Convert.ToBase64String(Encoding.Unicode.GetBytes(Boot))) {
            UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true, RedirectStandardInput = true,
            StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8, WorkingDirectory = root
        };
        si.EnvironmentVariables["PSModulePath"] = Path.Combine(root, @"WindowsPowerShell\v1.0\Modules");
        using (var p = Process.Start(si)) {
            p.StandardInput.Write(Convert.ToBase64String(Encoding.UTF8.GetBytes(script)));
            p.StandardInput.Close();
            var outT = p.StandardOutput.ReadToEndAsync(); var errT = p.StandardError.ReadToEndAsync();
            if (!p.WaitForExit(300000)) { try { p.Kill(); } catch (Exception) { } throw new KsError(L.T("e_timeout")); }
            if (p.ExitCode != 0) {
                ErrorLog.Write("powershell exit " + p.ExitCode + "\nstderr:\n" + errT.Result + "\nstdout:\n" + outT.Result);
                var line = errT.Result.Split('\n').Select(l => l.Trim()).FirstOrDefault(l => l.Length > 0 && !l.StartsWith("At ") && !l.StartsWith("+") && !l.StartsWith("строка:"));
                if (line != null && line.StartsWith("ROLLBACK|")) line = L.T("e_rollback") + " " + line.Substring(9);
                throw new KsError(line ?? L.T("e_notconfirmed"));
            }
            return outT.Result;
        }
    }
}

// Newest release on GitHub: one GET of public data, nothing about the user is sent.
public static class WinUpdates {
    public static string LatestTag() {
        ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
        var rq = (HttpWebRequest)WebRequest.Create(AppInfo.LatestApi);
        rq.UserAgent = "HappKillSwitch/" + AppInfo.Version; rq.Accept = "application/vnd.github+json";
        rq.Timeout = 8000; rq.ReadWriteTimeout = 8000;
        using (var r = rq.GetResponse()) using (var sr = new StreamReader(r.GetResponseStream(), Encoding.UTF8))
            return Json.ReleaseTag(sr.ReadToEnd());
    }
    /// Through Explorer: the browser opens as the user, not with the admin rights of this window.
    public static void OpenPage() {
        try { Process.Start(new ProcessStartInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"), "\"" + AppInfo.LatestPage + "\"") { UseShellExecute = false }); }
        catch (Exception e) { ErrorLog.Write("open release page: " + e); }
    }
}

// Last errors with full details, for diagnosis: %APPDATA%\HappKillSwitch\error.log (local only).
public static class ErrorLog {
    public static string PathName(string file = "error.log") {
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "HappKillSwitch", file);
    }
    public static void Write(string text, string file = "error.log") {
        try {
            var f = PathName(file); Directory.CreateDirectory(Path.GetDirectoryName(f));
            string old = File.Exists(f) ? File.ReadAllText(f) : "";
            if (old.Length > 60000) old = old.Substring(old.Length - 30000);
            File.WriteAllText(f, old + "==== " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "\n" + text + "\n\n", new UTF8Encoding(false));
        } catch (Exception) { }
    }
}

// Journals of older kill switches: tell us which rules were enabled before them.
static class OldJournals {
    static readonly string[] Files = { "disabled-by-app.xml", "legacy-allow.xml", "enabled-allow-rules.xml" };
    static readonly HashSet<string> Skip = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        { "node_modules", ".git", "AppData", "$Recycle.Bin", "Windows", "Program Files", "Program Files (x86)", "__pycache__" };

    public static List<string> Collect() {
        var names = new List<string>();
        foreach (var dir in FindStateDirs())
            foreach (var f in Files) {
                var path = Path.Combine(dir, f);
                try { if (File.Exists(path)) names.AddRange(Logic.ParseClixmlStrings(File.ReadAllText(path))); } catch (Exception) { }
            }
        foreach (var key in new[] { @"SOFTWARE\KernelHappPortableV1", @"SOFTWARE\HappKillSwitchV3" })
            using (var k = Registry.LocalMachine.OpenSubKey(key))
                if (k != null && k.GetValue("Journal") is string)
                    try { names.AddRange(Json.ReadJournal((string)k.GetValue("Journal")).Rules); } catch (Exception) { }
        return names.Distinct().ToList();
    }

    static IEnumerable<string> FindStateDirs() {
        var roots = new[] { Environment.SpecialFolder.Desktop, Environment.SpecialFolder.MyDocuments, Environment.SpecialFolder.MyVideos }
            .Select(Environment.GetFolderPath).ToList();
        roots.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads"));
        var sw = Stopwatch.StartNew();
        var queue = new Queue<Tuple<string, int>>(roots.Where(Directory.Exists).Distinct().Select(r => Tuple.Create(r, 0)));
        while (queue.Count > 0 && sw.ElapsedMilliseconds < 4000) {
            var cur = queue.Dequeue();
            bool found = false;
            try { found = File.Exists(Path.Combine(cur.Item1, "backup-complete.txt")); } catch (Exception) { }
            if (found) yield return cur.Item1;
            if (cur.Item2 >= 7) continue;
            string[] subs; try { subs = Directory.GetDirectories(cur.Item1); } catch (Exception) { continue; }
            foreach (var d in subs) {
                try { if ((File.GetAttributes(d) & FileAttributes.ReparsePoint) != 0) continue; } catch (Exception) { continue; }
                string leaf; try { leaf = Path.GetFileName(d); } catch (Exception) { continue; }
                if (!Skip.Contains(leaf)) queue.Enqueue(Tuple.Create(d, cur.Item2 + 1));
            }
        }
    }
}

// ------------------------------------------------------------ TCP table

static class Tcp {
    public struct Conn { public IPAddress Local, Remote; public int Port, Pid; }
    public static List<Conn> Established() {
        var list = new List<Conn>();
        Read(2, 24, list); Read(23, 56, list);
        return list;
    }
    static void Read(int af, int rowSize, List<Conn> list) {
        int size = 0;
        Native.GetExtendedTcpTable(IntPtr.Zero, ref size, false, af, 4, 0);
        IntPtr buf = Marshal.AllocHGlobal(size + 4096); size += 4096;
        try {
            if (Native.GetExtendedTcpTable(buf, ref size, false, af, 4, 0) != 0) return;
            int n = Marshal.ReadInt32(buf);
            for (int i = 0; i < n; i++) {
                IntPtr row = IntPtr.Add(buf, 4 + i * rowSize);
                var c = new Conn();
                int state;
                if (af == 2) {
                    state = Marshal.ReadInt32(row);
                    c.Local = new IPAddress(BitConverter.GetBytes(Marshal.ReadInt32(row, 4)));
                    c.Remote = new IPAddress(BitConverter.GetBytes(Marshal.ReadInt32(row, 12)));
                    c.Port = Swap(Marshal.ReadInt32(row, 16)); c.Pid = Marshal.ReadInt32(row, 20);
                } else {
                    var la = new byte[16]; var ra = new byte[16];
                    Marshal.Copy(row, la, 0, 16); Marshal.Copy(IntPtr.Add(row, 24), ra, 0, 16);
                    c.Local = new IPAddress(la); c.Remote = new IPAddress(ra);
                    c.Port = Swap(Marshal.ReadInt32(row, 44)); state = Marshal.ReadInt32(row, 48); c.Pid = Marshal.ReadInt32(row, 52);
                }
                if (state == 5) list.Add(c);   // ESTABLISHED
            }
        } finally { Marshal.FreeHGlobal(buf); }
    }
    static int Swap(int p) { return ((p & 0xff) << 8) | ((p >> 8) & 0xff); }
}

// ------------------------------------------------------------ WFP (old C# version cleanup)

static class Wfp {
    public static bool HasLayer(Guid key) {
        IntPtr eng; if (Native.FwpmEngineOpen0(null, 10, IntPtr.Zero, IntPtr.Zero, out eng) != 0) return false;
        try { IntPtr p; uint rc = Native.FwpmSubLayerGetByKey0(eng, ref key, out p); if (rc == 0) Native.FwpmFreeMemory0(ref p); return rc == 0; }
        finally { Native.FwpmEngineClose0(eng); }
    }
    public static void RemoveLayer(Guid key) {
        if (!HasLayer(key)) return;
        IntPtr eng; Check(Native.FwpmEngineOpen0(null, 10, IntPtr.Zero, IntPtr.Zero, out eng), "WFP");
        try {
            Check(Native.FwpmTransactionBegin0(eng, 0), "WFP");
            bool done = false;
            try {
                IntPtr h; Check(Native.FwpmFilterCreateEnumHandle0(eng, IntPtr.Zero, out h), "WFP");
                var ids = new List<ulong>();
                try {
                    while (true) {
                        IntPtr entries; uint n;
                        Check(Native.FwpmFilterEnum0(eng, h, 500, out entries, out n), "WFP");
                        for (int i = 0; i < n; i++) {
                            var f = (Native.Filter)Marshal.PtrToStructure(Marshal.ReadIntPtr(entries, i * IntPtr.Size), typeof(Native.Filter));
                            if (f.sub == key) ids.Add(f.id);
                        }
                        Native.FwpmFreeMemory0(ref entries);
                        if (n < 500) break;
                    }
                } finally { Native.FwpmFilterDestroyEnumHandle0(eng, h); }
                foreach (var id in ids) Check(Native.FwpmFilterDeleteById0(eng, id), "WFP");
                Check(Native.FwpmSubLayerDeleteByKey0(eng, ref key), "WFP");
                Check(Native.FwpmTransactionCommit0(eng), "WFP"); done = true;
            } finally { if (!done) Native.FwpmTransactionAbort0(eng); }
        } finally { Native.FwpmEngineClose0(eng); }
    }
    static void Check(uint rc, string where) { if (rc != 0) throw new KsError(where + ": ошибка 0x" + rc.ToString("X8")); }
}

static class Native {
    [StructLayout(LayoutKind.Sequential)] public struct Display { public IntPtr name, description; }
    [StructLayout(LayoutKind.Sequential)] public struct Blob { public uint size; public IntPtr data; }
    [StructLayout(LayoutKind.Sequential)] public struct Value { public uint type; public IntPtr data; }
    [StructLayout(LayoutKind.Sequential)] public struct ActionType { public uint type; public Guid extra; }
    [StructLayout(LayoutKind.Sequential)] public struct Filter {
        public Guid key; public Display display; public uint flags; public IntPtr provider;
        public Blob providerData; public Guid layer, sub; public Value weight;
        public uint count; public IntPtr conditions; public ActionType action;
        public ulong context1, context2; public IntPtr reserved; public ulong id; public Value effective;
    }
    const string W = "fwpuclnt.dll";
    [DllImport(W, CharSet = CharSet.Unicode)] public static extern uint FwpmEngineOpen0(string host, uint auth, IntPtr identity, IntPtr session, out IntPtr engine);
    [DllImport(W)] public static extern uint FwpmEngineClose0(IntPtr engine);
    [DllImport(W)] public static extern uint FwpmTransactionBegin0(IntPtr engine, uint flags);
    [DllImport(W)] public static extern uint FwpmTransactionCommit0(IntPtr engine);
    [DllImport(W)] public static extern uint FwpmTransactionAbort0(IntPtr engine);
    [DllImport(W)] public static extern uint FwpmSubLayerGetByKey0(IntPtr engine, ref Guid key, out IntPtr sub);
    [DllImport(W)] public static extern uint FwpmSubLayerDeleteByKey0(IntPtr engine, ref Guid key);
    [DllImport(W)] public static extern uint FwpmFilterCreateEnumHandle0(IntPtr engine, IntPtr template, out IntPtr handle);
    [DllImport(W)] public static extern uint FwpmFilterEnum0(IntPtr engine, IntPtr handle, uint want, out IntPtr entries, out uint got);
    [DllImport(W)] public static extern uint FwpmFilterDestroyEnumHandle0(IntPtr engine, IntPtr handle);
    [DllImport(W)] public static extern uint FwpmFilterDeleteById0(IntPtr engine, ulong id);
    [DllImport(W)] public static extern void FwpmFreeMemory0(ref IntPtr p);
    [DllImport("iphlpapi.dll")] public static extern uint GetBestInterfaceEx(byte[] addr, out uint index);
    [DllImport("iphlpapi.dll")] public static extern uint GetExtendedTcpTable(IntPtr table, ref int size, bool order, int af, int cls, uint reserved);
    [DllImport("kernel32.dll")] public static extern IntPtr OpenProcess(uint access, bool inherit, int pid);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] public static extern bool QueryFullProcessImageName(IntPtr h, uint flags, StringBuilder sb, ref int size);
    [DllImport("kernel32.dll")] public static extern bool CloseHandle(IntPtr h);
}
}
