// Linux / macOS: pure parsing of command output and rule generation.
// No I/O here - the tests run these functions on fake text.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;

namespace HappKs {

public static class UnixParse {
    public const string NftTable = "happ_killswitch";
    public const string PfAnchor = "com.apple/250.HappKillSwitch";
    static readonly Regex IfName = new Regex(@"^[A-Za-z0-9_.\-]{1,15}$");

    // ---------------------------------------------------------------- shared

    public static bool IsPrivate(IPAddress ip) {
        if (ip.IsIPv4MappedToIPv6) ip = ip.MapToIPv4();
        var b = ip.GetAddressBytes();
        if (ip.AddressFamily == AddressFamily.InterNetwork)
            return b[0] == 10 || b[0] == 127 || (b[0] == 172 && b[1] >= 16 && b[1] <= 31) || (b[0] == 192 && b[1] == 168)
                || (b[0] == 169 && b[1] == 254) || (b[0] == 100 && b[1] >= 64 && b[1] <= 127);
        return IPAddress.IsLoopback(ip) || (b[0] & 0xfe) == 0xfc || (b[0] == 0xfe && (b[1] & 0xc0) == 0x80);
    }

    /// Established TCP connections leaving through a non-tunnel address to a public IP.
    public static List<Peer> Peers(IEnumerable<Tuple<string, string>> localRemote, HashSet<string> tunnelAddrs) {
        var counts = new Dictionary<Endpoint, int>();
        foreach (var lr in localRemote) {
            string lip; int lport; string rip; int rport;
            if (!SplitHostPort(lr.Item1, out lip, out lport) || !SplitHostPort(lr.Item2, out rip, out rport)) continue;
            IPAddress r, l;
            if (!IPAddress.TryParse(rip.Split('%')[0], out r) || !IPAddress.TryParse(lip.Split('%')[0], out l)) continue;
            if (tunnelAddrs.Contains(Norm(l)) || IsPrivate(r)) continue;
            Endpoint ep; try { ep = Endpoint.Make(r.ToString(), rport, "tcp"); } catch (KsError) { continue; }
            int n; counts.TryGetValue(ep, out n); counts[ep] = n + 1;
        }
        return counts.Select(kv => new Peer { Ep = kv.Key, Connections = kv.Value }).ToList();
    }

    public static string Norm(IPAddress ip) {
        if (ip.IsIPv4MappedToIPv6) ip = ip.MapToIPv4();
        if (ip.AddressFamily == AddressFamily.InterNetworkV6) ip = new IPAddress(ip.GetAddressBytes());
        return ip.ToString();
    }

    /// "1.2.3.4:443", "[2001:db8::1]:443", "1.2.3.4.443" (macOS netstat), "2001:db8::1.443"
    public static bool SplitHostPort(string s, out string host, out int port) {
        host = null; port = 0; s = (s ?? "").Trim();
        if (s.StartsWith("[")) {
            int e = s.IndexOf("]:"); if (e < 0) return false;
            host = s.Substring(1, e - 1); return int.TryParse(s.Substring(e + 2), out port);
        }
        int cut = s.LastIndexOf(':');
        int dot = s.LastIndexOf('.');
        if (s.Count(c => c == ':') == 1) { host = s.Substring(0, cut); return int.TryParse(s.Substring(cut + 1), out port); }
        if (dot > 0 && dot > cut) { host = s.Substring(0, dot); return int.TryParse(s.Substring(dot + 1), out port); }
        return false;
    }

    // ---------------------------------------------------------------- Linux

    /// `ip -j addr show` -> adapters. physical = names with /sys/class/net/X/device.
    public static List<Adapter> LinuxAdapters(string ipJson, HashSet<string> physical) {
        var list = new List<Adapter>();
        var arr = new MiniJson().Deserialize<List<object>>(ipJson) ?? new List<object>();
        foreach (var o in arr) {
            var d = o as Dictionary<string, object>; if (d == null) continue;
            var a = new Adapter { Name = S(d, "ifname"), Index = (int)N(d, "ifindex") };
            var flags = (d.ContainsKey("flags") ? d["flags"] as List<object> : null) ?? new List<object>();
            a.Up = flags.Contains("UP") && (S(d, "operstate") != "DOWN");
            a.Virtual = !physical.Contains(a.Name);
            var ai = d.ContainsKey("addr_info") ? d["addr_info"] as List<object> : null;
            if (ai != null) foreach (var x in ai) { var e = x as Dictionary<string, object>; if (e != null && e.ContainsKey("local")) a.Addresses.Add(S(e, "local")); }
            list.Add(a);
        }
        return list;
    }

    /// `ip -j route get X` -> device name.
    public static string LinuxRouteDev(string json) {
        var arr = new MiniJson().Deserialize<List<object>>(json);
        var d = arr != null && arr.Count > 0 ? arr[0] as Dictionary<string, object> : null;
        return d == null ? null : S(d, "dev");
    }

    /// `ss -Htn state established`: "0 0 192.168.1.5:51234 203.0.113.10:443"
    public static IEnumerable<Tuple<string, string>> LinuxSs(string text) {
        foreach (var line in Lines(text)) {
            var p = Regex.Split(line.Trim(), @"\s+");
            if (p.Length >= 4) yield return Tuple.Create(p[p.Length - 2], p[p.Length - 1]);
        }
    }

    public static string Nft(Policy p) {
        var sb = new StringBuilder();
        sb.Append("table inet ").Append(NftTable).Append(" {}\n");
        sb.Append("delete table inet ").Append(NftTable).Append("\n");      // atomic replace in one transaction
        sb.Append("table inet ").Append(NftTable).Append(" {\n");
        sb.Append("  chain output {\n    type filter hook output priority 0; policy drop;\n");
        sb.Append("    oifname \"lo\" accept\n");
        if (p.Tunnel != null) sb.Append("    oifname \"").Append(Iface(p.Tunnel)).Append("\" accept\n");
        foreach (var r in p.Rules.Where(r => r.Remote != null)) {
            var ip = IPAddress.Parse(r.Remote);
            sb.Append("    ").Append(ip.AddressFamily == AddressFamily.InterNetwork ? "ip" : "ip6").Append(" daddr ").Append(ip)
              .Append(' ').Append(r.Protocol).Append(" dport ").Append(r.Port).Append(" accept\n");
        }
        if (p.Rules.Any(r => r.Id == "dhcp")) sb.Append("    udp sport 68 udp dport 67 accept\n");
        if (p.Rules.Any(r => r.Id == "ndp")) sb.Append("    icmpv6 type { nd-router-solicit, nd-neighbor-solicit, nd-neighbor-advert } accept\n");
        sb.Append("  }\n}\n");
        return sb.ToString();
    }

    /// Tables of older kill switches in `nft list tables` output.
    public static List<string> OldNftTables(string listTables) {
        var r = new List<string>();
        foreach (var line in Lines(listTables)) {
            var m = Regex.Match(line.Trim(), @"^table\s+(\w+)\s+([\w\-]+)$");
            if (m.Success && m.Groups[2].Value != NftTable && Regex.IsMatch(m.Groups[2].Value, "kill|happ|kernel", RegexOptions.IgnoreCase))
                r.Add(m.Groups[1].Value + " " + m.Groups[2].Value);
        }
        return r;
    }

    public static string SystemdUnit(string nftPath, string rulesPath) {
        return "[Unit]\nDescription=Happ Kill Switch firewall rules\nDefaultDependencies=no\nBefore=network-pre.target\nWants=network-pre.target\n\n" +
               "[Service]\nType=oneshot\nExecStart=" + nftPath + " -f " + rulesPath + "\n\n[Install]\nWantedBy=sysinit.target\n";
    }

    // ---------------------------------------------------------------- macOS

    /// `ifconfig` -> adapters. utun/tun/tap/ipsec/ppp are virtual.
    public static List<Adapter> MacAdapters(string text) {
        var list = new List<Adapter>(); Adapter cur = null; int idx = 0;
        foreach (var line in Lines(text)) {
            var m = Regex.Match(line, @"^([A-Za-z0-9]+):\s+flags=\w+<([^>]*)>");
            if (m.Success) {
                cur = new Adapter { Name = m.Groups[1].Value, Index = ++idx, Up = m.Groups[2].Value.Split(',').Contains("UP") };
                cur.Virtual = Regex.IsMatch(cur.Name, "^(utun|tun|tap|ipsec|ppp|gif|stf|lo)");
                list.Add(cur); continue;
            }
            if (cur == null) continue;
            var a = Regex.Match(line, @"^\s+inet6?\s+([0-9a-fA-F:.]+)");
            if (a.Success) cur.Addresses.Add(a.Groups[1].Value);
            if (Regex.IsMatch(line, @"^\s+status:\s+inactive")) cur.Up = false;
        }
        return list;
    }

    /// `route -n get X` -> "interface: utun4"
    public static string MacRouteDev(string text) {
        var m = Regex.Match(text ?? "", @"^\s*interface:\s*(\S+)\s*$", RegexOptions.Multiline);
        return m.Success ? m.Groups[1].Value : null;
    }

    /// `netstat -an -p tcp`: "tcp4 0 0 192.168.1.5.51234 203.0.113.10.443 ESTABLISHED"
    public static IEnumerable<Tuple<string, string>> MacNetstat(string text) {
        foreach (var line in Lines(text)) {
            var p = Regex.Split(line.Trim(), @"\s+");
            if (p.Length >= 6 && p[0].StartsWith("tcp") && p[5] == "ESTABLISHED") yield return Tuple.Create(p[3], p[4]);
        }
    }

    /// `ps -axo pid=,comm=`: "  412 /Applications/Happ.app/Contents/MacOS/Happ"
    public static IEnumerable<Tuple<int, string>> MacPs(string text) {
        foreach (var line in Lines(text)) {
            var m = Regex.Match(line, @"^\s*(\d+)\s+(.+?)\s*$");
            if (m.Success) yield return Tuple.Create(int.Parse(m.Groups[1].Value), m.Groups[2].Value);
        }
    }

    /// `scutil --proxy`: any of HTTP/HTTPS/SOCKS enabled and pointing at localhost.
    public static void MacProxy(string text, out bool enabled, out bool loopback) {
        enabled = loopback = false;
        foreach (var kind in new[] { "HTTP", "HTTPS", "SOCKS" }) {
            if (!Regex.IsMatch(text ?? "", @"\b" + kind + @"Enable\s*:\s*1")) continue;
            enabled = true;
            var h = Regex.Match(text, @"\b" + kind + @"Proxy\s*:\s*(\S+)");
            if (h.Success && Regex.IsMatch(h.Groups[1].Value, @"^(127\.|localhost$|::1$)")) loopback = true;
        }
    }

    /// "no state": a stateful pass rule matches only a connection's first packet, so switching
    /// protection on would cut Happ's live connection to the server. Incoming traffic is not filtered.
    public static string Pf(Policy p) {
        var sb = new StringBuilder();
        sb.Append("pass out quick on lo0 all no state\n");
        if (p.Tunnel != null) {
            sb.Append("pass out quick on ").Append(Iface(p.Tunnel)).Append(" all no state\n");
            // utunN can be renumbered on reconnect; its own addresses stay the same
            foreach (var a in p.TunnelAddresses) {
                IPAddress ip; if (!IPAddress.TryParse(a.Split('%')[0], out ip) || IsLinkLocal(ip)) continue;
                sb.Append("pass out quick ").Append(ip.AddressFamily == AddressFamily.InterNetwork ? "inet" : "inet6").Append(" from ").Append(Norm(ip)).Append(" to any no state\n");
            }
        }
        foreach (var r in p.Rules.Where(r => r.Remote != null)) {
            var ip = IPAddress.Parse(r.Remote);
            sb.Append("pass out quick ").Append(ip.AddressFamily == AddressFamily.InterNetwork ? "inet" : "inet6")
              .Append(" proto ").Append(r.Protocol).Append(" from any to ").Append(ip).Append(" port ").Append(r.Port).Append(" no state\n");
        }
        if (p.Rules.Any(r => r.Id == "dhcp")) sb.Append("pass out quick inet proto udp from any port 68 to any port 67 no state\n");
        if (p.Rules.Any(r => r.Id == "ndp")) sb.Append("pass out quick inet6 proto icmp6 all no state\n");
        sb.Append("block drop out quick all\n");
        return sb.ToString();
    }

    public static string PfToken(string pfctlE) {
        var m = Regex.Match(pfctlE ?? "", @"Token\s*:\s*(\d+)");
        return m.Success ? m.Groups[1].Value : null;
    }

    public static string LaunchDaemon(string rulesPath) {
        string cmd = "/sbin/pfctl -E; /sbin/pfctl -a " + PfAnchor + " -f '" + rulesPath + "'";
        return "<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n<!DOCTYPE plist PUBLIC \"-//Apple//DTD PLIST 1.0//EN\" \"http://www.apple.com/DTDs/PropertyList-1.0.dtd\">\n" +
               "<plist version=\"1.0\"><dict>\n<key>Label</key><string>com.happ.killswitch</string>\n" +
               "<key>ProgramArguments</key><array><string>/bin/sh</string><string>-c</string><string>" + System.Security.SecurityElement.Escape(cmd) + "</string></array>\n" +
               "<key>RunAtLoad</key><true/>\n</dict></plist>\n";
    }

    // ---------------------------------------------------------------- helpers

    public static string Iface(string name) {
        if (!IfName.IsMatch(name ?? "")) throw new KsError(L.T("e_invalid", name));
        return name;
    }
    static bool IsLinkLocal(IPAddress ip) { return ip.AddressFamily == AddressFamily.InterNetworkV6 && ip.IsIPv6LinkLocal; }
    static IEnumerable<string> Lines(string t) { return (t ?? "").Split('\n').Select(l => l.TrimEnd('\r')).Where(l => l.Trim().Length > 0); }
    static string S(Dictionary<string, object> d, string k) { object o; return d.TryGetValue(k, out o) && o != null ? Convert.ToString(o, CultureInfo.InvariantCulture) : ""; }
    static double N(Dictionary<string, object> d, string k) { object o; return d.TryGetValue(k, out o) && o is double ? (double)o : 0; }
}
}
