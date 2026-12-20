// Platform-independent kill switch logic. No system calls, no I/O.
// Windows-specific code lives in WinSystem.cs; tests run this file alone.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text.RegularExpressions;
using System.Xml;

namespace HappKs {

public class KsError : Exception { public KsError(string m) : base(m) {} }

/// The only door to the operating system. Tests and the preview use fakes.
public interface IBackend {
    void Read(Settings cfg, out Snapshot snap, out Firewall fw);
    void Apply(string action, Policy policy);     // "on" | "off" | "panic"
    Settings LoadSettings();
    void SaveSettings(Settings s);
}

public enum Mode { Unknown, Tun, Proxy }
public enum Look { Neutral, Good, Bad, Warn, Busy }

public sealed class Endpoint {
    public string Address; public int Port; public string Protocol;
    public static Endpoint Make(string address, int port, string protocol) {
        IPAddress ip;
        if (!IPAddress.TryParse((address ?? "").Trim(), out ip)) throw new KsError(L.T("e_invalid", "IP " + address));
        if (ip.IsIPv4MappedToIPv6) ip = ip.MapToIPv4();
        if (IPAddress.IsLoopback(ip) || ip.Equals(IPAddress.Any) || ip.Equals(IPAddress.IPv6Any) || IsMulticast(ip))
            throw new KsError(L.T("e_invalid", "IP " + address));
        protocol = (protocol ?? "tcp").ToLowerInvariant();
        if (protocol != "tcp" && protocol != "udp") throw new KsError(L.T("e_invalid", "protocol " + protocol));
        if (port < 1 || port > 65535) throw new KsError(L.T("e_invalid", "port " + port));
        return new Endpoint { Address = ip.ToString(), Port = port, Protocol = protocol };
    }
    static bool IsMulticast(IPAddress ip) {
        var b = ip.GetAddressBytes();
        return ip.AddressFamily == AddressFamily.InterNetwork ? b[0] >= 224 : b[0] == 0xff;
    }
    public bool V6 { get { return Address.Contains(":"); } }
    public string Masked() {
        string a = V6 ? Address.Split(':')[0] + ":•••" : Address.Split('.')[0] + ".•••.•••." + Address.Split('.')[3];
        return a + ":" + Port;
    }
    public override string ToString() { return (V6 ? "[" + Address + "]" : Address) + ":" + Port + "/" + Protocol; }
    public override bool Equals(object o) { var e = o as Endpoint; return e != null && e.ToString() == ToString(); }
    public override int GetHashCode() { return ToString().GetHashCode(); }
}

public sealed class Adapter {
    public string Name = "", Description = "", Guid = ""; public int Index; public bool Virtual, Up;
    public List<string> Addresses = new List<string>();
}

public sealed class Peer { public Endpoint Ep; public int Connections; }

public sealed class Snapshot {
    public List<Adapter> Adapters = new List<Adapter>();
    public int BestV4 = -1, BestV6 = -1;          // interface the OS would use for the internet now
    public bool ClientRunning;
    public List<string> CorePrograms = new List<string>();
    public List<Peer> Peers = new List<Peer>();   // core TCP connections leaving via a physical adapter
    public bool ProxyEnabled, ProxyLoopback;
    public Adapter ByIndex(int i) { return Adapters.FirstOrDefault(a => a.Index == i); }
    public Adapter ByName(string n) { return Adapters.FirstOrDefault(a => string.Equals(a.Name, n, StringComparison.OrdinalIgnoreCase)); }
}

// ---------------------------------------------------------------- firewall facts

public sealed class FwRule {
    public string Id = "", Group = "", Name = "", Dir = "", Action = ""; public bool Active;
    public List<string> Interfaces = new List<string>();
    // Windows keeps rules as "v2.33|Action=Allow|Active=TRUE|Dir=Out|IF={guid}|Name=..|EmbedCtxt=group|"
    public static FwRule Parse(string id, string data) {
        var r = new FwRule { Id = id };
        foreach (var part in (data ?? "").Split('|')) {
            int eq = part.IndexOf('='); if (eq <= 0) continue;
            string k = part.Substring(0, eq), v = part.Substring(eq + 1);
            if (k == "Action") r.Action = v;
            else if (k == "Active") r.Active = v.Equals("TRUE", StringComparison.OrdinalIgnoreCase);
            else if (k == "Dir") r.Dir = v;
            else if (k == "Name") r.Name = v;
            else if (k == "EmbedCtxt") r.Group = v;
            else if (k == "IF") r.Interfaces.Add(v.ToUpperInvariant());
        }
        return r;
    }
    public bool OutboundAllow { get { return Active && Dir == "Out" && Action == "Allow"; } }
}

public sealed class Firewall {
    public List<FwRule> Rules = new List<FwRule>();
    public Dictionary<string, bool> Enabled = new Dictionary<string, bool>();   // Domain/Private/Public
    public Dictionary<string, bool> Block = new Dictionary<string, bool>();
    public Journal Journal;            // ours, null if off
    public int ManagedRules;           // group-policy rules: we refuse to fight them
    public List<string> OldWfp = new List<string>();
    public List<string> OldJournals = new List<string>();
}

public sealed class Journal {
    public List<string> Rules = new List<string>();          // rule ids to re-enable on Off
    public Dictionary<string, string> Outbound = new Dictionary<string, string>();  // profile -> Allow/Block/NotConfigured
    public string Tunnel; public List<Endpoint> Endpoints = new List<Endpoint>();
    public List<string> TunnelAddresses = new List<string>();  // the guard lets these local addresses out
    public List<string> TookOver = new List<string>();
    public bool ByAddress;             // macOS: the tunnel is also recognised by its address (utunN gets renumbered)
}

// ---------------------------------------------------------------- detection

public sealed class Detection {
    public Mode Mode = Mode.Unknown; public string Tunnel;
    public List<string> Missing = new List<string>(); public List<string> Notes = new List<string>();
}

public sealed class Settings {
    public string Client = "Happ";
    public string[] Cores = { "xray", "sing-box" };
    public string TunnelHint;                         // null = take what the routes say
    public List<Endpoint> Servers = new List<Endpoint>();
    public bool Dhcp = true;
    public bool BindPrograms = true;                  // Windows can tie a rule to an .exe; pf/nftables cannot
    public string Lang;                               // null = system language
}

public static class Logic {
    public const string Group = "Happ-KillSwitch";
    public const string JournalKey = @"SOFTWARE\HappKillSwitch";
    static readonly Regex OldGroup = new Regex(@"kill\s*-?switch|^kernel[\s-]happ", RegexOptions.IgnoreCase);

    public static Detection Detect(Snapshot s, string hint) {
        var d = new Detection();
        if (!s.ClientRunning) { d.Missing.Add(L.T("m_notrunning")); return d; }
        Adapter best = s.ByIndex(s.BestV4);
        if (hint != null) {
            var h = s.ByName(hint);
            if (h == null) { d.Missing.Add(L.T("m_hint_missing", hint)); return d; }
            if (best == null || best.Index != h.Index) { d.Missing.Add(L.T("m_hint_notbest", hint)); return d; }
        }
        if (best != null && best.Virtual && best.Up) {
            d.Mode = Mode.Tun; d.Tunnel = best.Name;
            var b6 = s.ByIndex(s.BestV6);
            if (b6 != null && b6.Index != best.Index) d.Notes.Add(L.T("n_v6"));
            if (s.ProxyEnabled) d.Notes.Add(L.T("n_proxy_too"));
            return d;
        }
        if (s.ProxyEnabled && s.ProxyLoopback) {
            d.Mode = Mode.Proxy;
            d.Notes.Add(L.T("n_proxy"));
            return d;
        }
        d.Missing.Add(best == null ? L.T("m_noroute") : L.T("m_direct", best.Name));
        return d;
    }

    /// Server candidates, most-used first. Exactly one, or the user picks.
    /// Direct connections of the Happ core, busiest first. The VPN server is normally far ahead:
    /// the rest are sites that Happ routes around the VPN.
    public static List<Peer> Ranked(Snapshot s) {
        return s.Peers.OrderByDescending(p => p.Connections).ThenBy(p => p.Ep.ToString()).ToList();
    }
    public static List<Endpoint> Candidates(Snapshot s) { return Ranked(s).Select(p => p.Ep).ToList(); }

    /// The busiest address clearly stands out: safe to take it without asking.
    public static bool Dominant(List<Peer> r) {
        return r.Count > 0 && r[0].Connections >= 3 && (r.Count == 1 || r[0].Connections >= 3 * r[1].Connections);
    }

    public static List<Endpoint> ChooseServers(Snapshot s, Settings cfg) {
        var ranked = Ranked(s);
        var cands = ranked.Select(p => p.Ep).ToList();
        // A saved choice counts while Happ still talks to it (or while nothing is visible at all).
        if (cfg.Servers.Count > 0) {
            if (cands.Count == 0) return cfg.Servers.ToList();
            var still = cfg.Servers.Where(cands.Contains).ToList();
            if (still.Count > 0) return still;
        }
        if (cands.Count == 1 || Dominant(ranked)) return new List<Endpoint> { cands[0] };
        if (cands.Count == 0) throw new KsError(L.T("e_noconn"));
        throw new KsError(L.T("d_pick"));
    }

    // ---------------------------------------------------------------- policy

    public static Policy BuildPolicy(Detection d, List<Endpoint> servers, List<string> programs, bool dhcp, bool bindPrograms = true) {
        if (d.Mode == Mode.Unknown) throw new KsError(L.T("d_cantdetect", string.Join("; ", d.Missing)));
        if (servers == null || servers.Count == 0) throw new KsError(L.T("e_noserver"));
        if (bindPrograms && (programs == null || programs.Count == 0)) throw new KsError(L.T("e_nocore"));
        var p = new Policy { Mode = d.Mode, Tunnel = d.Tunnel, Servers = servers.Distinct().ToList() };
        if (d.Tunnel != null) p.Rules.Add(new Rule { Id = "tunnel", Interface = d.Tunnel });
        int i = 0;
        foreach (var ep in p.Servers) {
            int j = 0;
            if (!bindPrograms) { p.Rules.Add(new Rule { Id = "server" + i, Remote = ep.Address, Port = ep.Port, Protocol = ep.Protocol }); i++; continue; }
            foreach (var prog in programs.Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
                p.Rules.Add(new Rule { Id = "server" + i + "-" + (j++), Program = prog, Remote = ep.Address, Port = ep.Port, Protocol = ep.Protocol });
            i++;
        }
        if (dhcp) p.Rules.Add(new Rule { Id = "dhcp", Protocol = "udp", LocalPort = 68, Port = 67 });
        if (p.Servers.Any(e => e.V6)) p.Rules.Add(new Rule { Id = "ndp", Protocol = "icmpv6" });
        foreach (var r in p.Rules) r.Check();
        return p;
    }

    /// Reference evaluator: what the firewall must let out once protection is on.
    public static bool Allows(Policy p, Packet k) {
        IPAddress ip = IPAddress.Parse(k.Remote);
        if (IPAddress.IsLoopback(ip)) return true;          // Windows never filters loopback
        // The guard block rule beats every allow rule, ours and other programs' alike.
        bool viaTunnel = p.Tunnel != null && p.Tunnel.Equals(k.Interface, StringComparison.OrdinalIgnoreCase);
        if (!viaTunnel && !GuardKeeps(p, ip)) return false;
        if (k.OwnRule) return true;                          // a program with its own allow rule
        foreach (var r in p.Rules) {
            if (r.Interface != null && !r.Interface.Equals(k.Interface, StringComparison.OrdinalIgnoreCase)) continue;
            if (r.Program != null && !r.Program.Equals(k.Program, StringComparison.OrdinalIgnoreCase)) continue;
            if (r.Remote != null && !IPAddress.Parse(r.Remote).Equals(ip)) continue;
            if (r.Port != 0 && r.Port != k.Port) continue;
            if (r.Protocol != null && r.Protocol != k.Protocol) continue;
            if (r.LocalPort != 0 && r.LocalPort != k.LocalPort) continue;
            return true;
        }
        return false;   // default deny for IPv4, IPv6, DNS and everything else
    }

    // ---------------------------------------------------------------- guard
    // One block rule instead of switching off every other allow rule (that took seconds and made
    // Windows rebuild its filters hundreds of times). Block beats allow in Windows Firewall, so the
    // guard blocks all outbound traffic except: from the tunnel's own addresses, to the VPN servers,
    // DHCP broadcast and, with an IPv6 server, link-local/multicast for neighbour discovery.

    static IEnumerable<IPAddress[]> Kept(Policy p) {
        foreach (var e in p.Servers) { var a = IPAddress.Parse(e.Address); yield return new[] { a, a }; }
        yield return new[] { IPAddress.Broadcast, IPAddress.Broadcast };
        if (p.Servers.Any(e => e.V6)) {
            yield return new[] { IPAddress.Parse("fe80::"), IPAddress.Parse("febf:ffff:ffff:ffff:ffff:ffff:ffff:ffff") };
            yield return new[] { IPAddress.Parse("ff00::"), IPAddress.Parse("ffff:ffff:ffff:ffff:ffff:ffff:ffff:ffff") };
        }
    }
    static bool GuardKeeps(Policy p, IPAddress ip) {
        if (ip.IsIPv4MappedToIPv6) ip = ip.MapToIPv4();
        var b = ip.GetAddressBytes();
        return Kept(p).Any(r => r[0].AddressFamily == ip.AddressFamily && Cmp(r[0].GetAddressBytes(), b) <= 0 && Cmp(b, r[1].GetAddressBytes()) <= 0);
    }

    /// Address lists of the guard rule: what it blocks. Local null = any local address.
    public static void Guard(Policy p, out List<string> local, out List<string> remote) {
        remote = Complement(Kept(p));
        local = null;
        if (p.Tunnel != null) {
            var own = p.TunnelAddresses.Select(a => { IPAddress ip; return IPAddress.TryParse(a.Split('%')[0], out ip) ? ip : null; })
                .Where(ip => ip != null).ToList();
            if (own.Count == 0) throw new KsError(L.T("e_invalid", "tunnel address"));
            local = Complement(own.Select(ip => new[] { ip, ip }));
        }
    }

    /// Every address of both families except the given ranges, as Windows Firewall ranges "a-b".
    public static List<string> Complement(IEnumerable<IPAddress[]> keep) {
        var list = new List<string>();
        foreach (int len in new[] { 4, 16 }) {
            var rs = keep.Select(r => new[] { r[0].GetAddressBytes(), r[1].GetAddressBytes() }).Where(r => r[0].Length == len)
                .OrderBy(r => r[0], Comparer<byte[]>.Create(Cmp)).ToList();
            byte[] next = new byte[len];                // first address not yet covered
            bool done = false;
            foreach (var r in rs) {
                if (Cmp(r[0], next) > 0) list.Add(Range(next, Step(r[0], -1)));
                if (Cmp(r[1], next) >= 0) { if (r[1].All(x => x == 255)) { done = true; break; } next = Step(r[1], 1); }
            }
            if (!done) list.Add(Range(next, Enumerable.Repeat((byte)255, len).ToArray()));
        }
        return list;
    }
    static string Range(byte[] a, byte[] b) {
        string x = new IPAddress(a).ToString(), y = new IPAddress(b).ToString();
        return Cmp(a, b) == 0 ? x : x + "-" + y;
    }
    static int Cmp(byte[] a, byte[] b) {
        for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return a[i].CompareTo(b[i]);
        return 0;
    }
    static byte[] Step(byte[] a, int d) {
        var r = (byte[])a.Clone();
        for (int i = r.Length - 1; i >= 0; i--) {
            int v = r[i] + d;
            if (v >= 0 && v <= 255) { r[i] = (byte)v; break; }
            r[i] = (byte)(d > 0 ? 0 : 255);
        }
        return r;
    }

    // ---------------------------------------------------------------- firewall state

    public static bool IsOldGroup(string g) {
        return !string.IsNullOrEmpty(g) && g != Group && OldGroup.IsMatch(g);
    }

    public static List<string> OldGroups(Firewall fw) {
        return fw.Rules.Where(r => IsOldGroup(r.Group)).Select(r => r.Group).Distinct().OrderBy(g => g).ToList();
    }

    public static bool OldActive(Firewall fw) {
        return fw.Rules.Any(r => r.Active && IsOldGroup(r.Group)) || fw.OldWfp.Count > 0;
    }

    public static bool TunnelUp(Snapshot s, Journal j) {
        if (j.Tunnel != null) {
            var a = s.ByName(j.Tunnel);
            if (a != null && a.Up && s.BestV4 == a.Index) return true;
            var best = j.ByAddress ? s.ByIndex(s.BestV4) : null;
            return best != null && best.Up && best.Virtual
                && best.Addresses.Any(x => !x.StartsWith("fe80", StringComparison.OrdinalIgnoreCase) && j.TunnelAddresses.Contains(x));
        }
        return s.ClientRunning && s.Peers.Any(p => j.Endpoints.Contains(p.Ep));
    }

    public static List<string> Problems(Snapshot s, Firewall fw) {
        var list = new List<string>();
        var ours = fw.Rules.Where(r => r.Group == Group).ToList();
        if (fw.Journal == null) { list.Add(L.T("p_nojournal")); return list; }
        if (ours.Count == 0) { list.Add(L.T("p_removed")); return list; }
        if (ours.Any(r => !r.Active)) list.Add(L.T("p_disabled"));
        var bad = new[] { "Domain", "Private", "Public" }.Where(p => !Get(fw.Enabled, p) || !Get(fw.Block, p)).ToList();
        if (bad.Count > 0) list.Add(L.T("p_profiles", string.Join(", ", bad)));
        // With the guard, other allow rules cannot leak. Without it (older version): none may be on.
        bool guarded = ours.Any(r => r.Action == "Block" && r.Dir == "Out");
        var leaks = guarded ? new List<FwRule>() : fw.Rules.Where(r => r.OutboundAllow && r.Group != Group).ToList();
        if (leaks.Count > 0) list.Add(L.T("p_leak", (leaks[0].Name.StartsWith("@") ? leaks[0].Id : leaks[0].Name) + (leaks.Count > 1 ? " (+" + (leaks.Count - 1) + ")" : "")));
        var tun = s.ByName(fw.Journal.Tunnel ?? "");
        var tunRule = ours.FirstOrDefault(r => r.Interfaces.Count > 0);
        bool newAddr = guarded && tun != null && tun.Up && fw.Journal.TunnelAddresses.Count > 0
            && tun.Addresses.Any(a => !fw.Journal.TunnelAddresses.Contains(a));
        if ((tun != null && tunRule != null && tun.Guid != "" && !tunRule.Interfaces.Contains(tun.Guid.ToUpperInvariant())) || newAddr)
            list.Add(L.T("p_newguid"));
        return list;
    }

    static bool Get(Dictionary<string, bool> d, string k) { bool v; return d.TryGetValue(k, out v) && v; }

    // ---------------------------------------------------------------- old journals

    /// Rule names from PowerShell Export-Clixml string lists (older kill switches).
    public static List<string> ParseClixmlStrings(string xml) {
        var doc = new XmlDocument { XmlResolver = null };
        doc.LoadXml(xml);
        var list = new List<string>();
        foreach (XmlNode n in doc.GetElementsByTagName("S")) {
            string v = Regex.Replace(n.InnerText, "_x([0-9A-Fa-f]{4})_", m => ((char)Convert.ToInt32(m.Groups[1].Value, 16)).ToString());
            if (v.Length > 0 && v.Length < 300) list.Add(v);
        }
        return list;
    }
}

public sealed class Rule {
    public string Id, Interface, Program, Remote, Protocol; public int Port, LocalPort;
    static readonly Regex Safe = new Regex(@"^[\w .()\-]{1,64}$");
    static readonly Regex Exe = new Regex(@"^[A-Za-z]:\\[^""*?<>|]+\.exe$", RegexOptions.IgnoreCase);
    public void Check() {
        if (Interface != null && !Safe.IsMatch(Interface)) throw new KsError(L.T("e_invalid", Interface));
        if (Program != null && !Exe.IsMatch(Program)) throw new KsError(L.T("e_invalid", Program));
    }
}

public sealed class Policy {
    public Mode Mode; public string Tunnel; public List<Endpoint> Servers = new List<Endpoint>();
    public List<string> TunnelAddresses = new List<string>();
    public List<Rule> Rules = new List<Rule>();
}

public sealed class Packet {
    public string Interface, Remote, Protocol = "tcp", Program = @"C:\Apps\browser.exe"; public int Port, LocalPort = 50000;
    public bool OwnRule;   // the program has its own allow rule in Windows Firewall
    public Packet(string iface, string remote, int port) { Interface = iface; Remote = remote; Port = port; }
}

// ---------------------------------------------------------------- what the window shows

public sealed class View {
    public Look Look; public string Title, Detail, Button, Action;   // Action: on | off | retry | null
    public bool Armed, CanOn, CanOff;
    public bool NeedsPick;                                          // show the server list
    public int Chosen = -1, Star = -1;                              // index in Candidates: current choice, the server (when sure)
    public List<string[]> Facts = new List<string[]>();           // { label, value, "warn"? }
    public List<Endpoint> Candidates = new List<Endpoint>();
    public List<int> Counts = new List<int>();                    // connections per candidate
    public List<string> Old = new List<string>();
    public Policy Policy;
    public void Fact(string label, string value, bool warn = false) { Facts.Add(new[] { label, value, warn ? "warn" : "" }); }
    public string Item(int i) {
        var e = Candidates[i];
        string a = (e.V6 ? "[" + e.Address + "]" : e.Address) + ":" + e.Port + "   —   ";
        if (Star >= 0) return a + (i == Star ? L.T("item_server") : L.T("item_site"));
        return a + L.T("item_conns", Counts[i]);
    }
}

public static class Screens {
    public static View Build(Snapshot s, Firewall fw, Settings cfg) {
        var v = new View();
        v.Old = Logic.OldGroups(fw).Concat(fw.OldWfp).ToList();
        bool armed = fw.Journal != null || fw.Rules.Any(r => r.Group == Logic.Group);
        v.Armed = armed;
        v.CanOff = armed || Logic.OldActive(fw);

        if (fw.ManagedRules > 0) {
            Set(v, Look.Warn, L.T("t_cant"), L.T("d_gpo"), null, null);
            return v;
        }

        Detection d = Logic.Detect(s, cfg.TunnelHint);
        if (armed) {
            var probs = Logic.Problems(s, fw);
            bool up = fw.Journal != null && Logic.TunnelUp(s, fw.Journal);
            var j = fw.Journal;
            if (j != null) {
                v.Fact(L.T("f_mode"), j.Tunnel != null ? "TUN, " + j.Tunnel : L.T("v_proxy"));
                v.Fact(L.T("f_server"), string.Join(", ", j.Endpoints.Select(e => e.Masked())));
            }
            v.Fact(L.T("f_tunnel"), up ? L.T("v_works") : L.T("v_nolink"), !up);
            v.Fact(L.T("f_firewall"), probs.Count == 0 ? L.T("v_onlyvpn") : L.T("v_changed"), probs.Count > 0);
            if (probs.Count > 0) {
                Set(v, Look.Warn, L.T("t_broken"), string.Join("\n", probs), L.T("b_update"), "on");
                TryPlan(v, s, cfg, d, false);
                if (v.Policy == null) { v.Button = null; v.Action = null; }
                return v;
            }
            if (up) Set(v, Look.Good, L.T("t_protected"), L.T("d_protected"), L.T("b_off"), "off");
            else Set(v, Look.Bad, L.T("t_lost"), L.T("d_lost"), L.T("b_off"), "off");
            return v;
        }

        bool old = Logic.OldActive(fw);
        Set(v, old ? Look.Warn : Look.Neutral, old ? L.T("t_old") : L.T("t_off"), "", L.T("b_on"), "on");
        TryPlan(v, s, cfg, d, true);
        if (v.Old.Count > 0) v.Fact(L.T("f_old"), L.T("v_old", v.Old.Count), true);
        if (v.Policy == null) { v.Button = null; v.Action = null; }
        return v;
    }

    static void TryPlan(View v, Snapshot s, Settings cfg, Detection d, bool facts) {
        try {
            if (d.Mode == Mode.Unknown) {
                if (facts) v.Fact(L.T("f_mode"), L.T("v_unknown"), true);
                throw new KsError(L.T("d_cantdetect", string.Join("; ", d.Missing)));
            }
            if (facts) v.Fact(L.T("f_mode"), d.Mode == Mode.Tun ? "TUN, " + d.Tunnel : L.T("v_proxy"));
            var ranked = Logic.Ranked(s);
            v.Candidates = ranked.Select(p => p.Ep).ToList();
            v.Counts = ranked.Select(p => p.Connections).ToList();
            if (ranked.Count > 1 && Logic.Dominant(ranked)) v.Star = 0;     // clearly the server: say so in words
            bool list = !v.Armed && v.Candidates.Count > 1;      // the choice can always be changed while off
            List<Endpoint> servers;
            try { servers = Logic.ChooseServers(s, cfg); }
            catch (KsError) {
                if (list) {
                    v.NeedsPick = true;
                    if (facts) v.Fact(L.T("f_server"), L.T("v_pick"), true);
                    v.Detail = Join(v.Detail, L.T("d_pick"));
                    return;
                }
                if (facts) v.Fact(L.T("f_server"), L.T("v_noconn"), true);
                throw;
            }
            if (list) { v.NeedsPick = true; v.Chosen = v.Candidates.IndexOf(servers[0]); }
            bool suspicious = v.Star == 0 && v.Chosen > 0 && v.Counts[v.Chosen] * 3 <= v.Counts[0];
            if (facts) v.Fact(L.T("f_server"), string.Join(", ", servers.Select(e => e.Masked())), suspicious);
            v.Policy = Logic.BuildPolicy(d, servers, s.CorePrograms, cfg.Dhcp, cfg.BindPrograms);
            var ta = d.Tunnel == null ? null : s.ByName(d.Tunnel);
            if (ta != null) v.Policy.TunnelAddresses = ta.Addresses.ToList();
            v.CanOn = true;
            if (suspicious) v.Detail = Join(v.Detail, L.T("w_notserver"));
            else if (!v.Armed) v.Detail = Join(v.Detail, v.Old.Count > 0 ? L.T("d_takeover") : L.T("d_rules"));
        } catch (KsError e) {
            v.Detail = Join(v.Detail, e.Message);
        }
    }

    // ---- shared wording for every window (Windows, Linux, macOS)
    public static string AskOff { get { return L.T("ask_off"); } }
    public static string AskPanic { get { return L.T("ask_panic"); } }
    public static string Word(View v) { return v.Armed ? "ON" : v.Action == "retry" ? "ERR" : "OFF"; }
    public static View Error(string message) {
        return new View { Look = Look.Warn, Title = L.T("t_error"), Detail = message, Button = L.T("b_retry"), Action = "retry" };
    }
    public static string Secondary(View v, bool busy) {
        if (busy) return null;
        if (v.Armed && v.Action != "off") return L.T("l_off");
        if (!v.Armed && v.CanOff) return L.T("l_panic");
        if (v.Action == "retry") return L.T("l_emergency");
        return null;
    }

    /// Help card as (heading, text) pairs: the first phrase of each paragraph is its heading.
    public static List<string[]> InfoParagraphs() {
        var list = new List<string[]>();
        foreach (var p in L.T("info_body").Split(new[] { "\n\n" }, StringSplitOptions.RemoveEmptyEntries)) {
            int cut = -1;
            foreach (var m in new[] { ". ", "? ", "：", "？", ": " }) {
                int i = p.IndexOf(m, StringComparison.Ordinal);
                if (i > 0 && (cut < 0 || i + m.Length < cut)) cut = i + m.Length;
            }
            if (cut < 0 || cut > 60) list.Add(new[] { "", p });
            else list.Add(new[] { p.Substring(0, cut).Trim().TrimEnd('.', ':', '：'), p.Substring(cut).Trim() });
        }
        return list;
    }

    static string Join(string a, string b) { return string.IsNullOrEmpty(a) ? b : a + "\n" + b; }
    static void Set(View v, Look l, string title, string detail, string button, string action) {
        v.Look = l; v.Title = title; v.Detail = detail; v.Button = button; v.Action = action;
    }
}

// ---------------------------------------------------------------- updates

public static class AppInfo {
    public const string Version = "4.1.0";
    public const string Repo = "singlentity/happ-killswitch";
    public const string LatestApi = "https://api.github.com/repos/" + Repo + "/releases/latest";
    public const string LatestPage = "https://github.com/" + Repo + "/releases/latest";
}

/// Compares this build with the newest GitHub release. Only the tag is read; nothing is sent.
public static class Updates {
    public static int[] Parse(string v) {
        if (string.IsNullOrWhiteSpace(v)) return null;
        v = v.Trim().TrimStart('v', 'V').Split('-', '+')[0];
        var parts = v.Split('.');
        if (parts.Length == 0 || parts.Length > 4) return null;
        var n = new int[4];
        for (int i = 0; i < parts.Length; i++) if (!int.TryParse(parts[i], NumberStyles.None, CultureInfo.InvariantCulture, out n[i])) return null;
        return n;
    }
    /// The tag is a newer version than the one running. Unreadable tags never count.
    public static bool Newer(string current, string tag) {
        int[] a = Parse(current), b = Parse(tag);
        if (a == null || b == null) return false;
        for (int i = 0; i < 4; i++) if (a[i] != b[i]) return b[i] > a[i];
        return false;
    }
    public static string Pretty(string tag) { return (tag ?? "").Trim().TrimStart('v', 'V'); }
}
}
