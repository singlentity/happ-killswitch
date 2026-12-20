// JSON for journal, settings and the apply payload. Pure: no I/O.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Globalization;
using System.Text;

namespace HappKs {

// ------------------------------------------------------------ JSON (own tiny reader/writer: runs on every OS)

public static class Json {
    static readonly MiniJson Js = new MiniJson();

    public static Journal ReadJournal(string text) {
        var d = Js.Deserialize<Dictionary<string, object>>(text) ?? new Dictionary<string, object>();
        var j = new Journal();
        j.Rules = Strings(d, "rules"); j.TookOver = Strings(d, "tookOver");
        object o;
        if (d.TryGetValue("tunnel", out o) && o is string && ((string)o).Length > 0) j.Tunnel = (string)o;
        if (d.TryGetValue("outbound", out o) && o is Dictionary<string, object>)
            foreach (var kv in (Dictionary<string, object>)o) j.Outbound[kv.Key] = Convert.ToString(kv.Value);
        j.Endpoints = Endpoints(d, "endpoints");
        j.TunnelAddresses = Strings(d, "tunnelAddrs");
        j.ByAddress = d.TryGetValue("byAddress", out o) && o is bool && (bool)o;
        return j;
    }

    /// tag_name of a GitHub "latest release" answer; null if it is not one.
    public static string ReleaseTag(string text) {
        var d = Js.Deserialize<Dictionary<string, object>>(text); object o;
        if (d == null || !d.TryGetValue("tag_name", out o) || !(o is string)) return null;
        if ((d.TryGetValue("draft", out o) && o is bool && (bool)o) || (d.TryGetValue("prerelease", out o) && o is bool && (bool)o)) return null;
        return (string)d["tag_name"];
    }

    public static Settings ReadSettings(string text) {
        var d = Js.Deserialize<Dictionary<string, object>>(text) ?? new Dictionary<string, object>();
        var s = new Settings(); object o;
        if (d.TryGetValue("client", out o) && o is string) s.Client = (string)o;
        if (d.TryGetValue("cores", out o) && o is System.Collections.IList) s.Cores = Strings(d, "cores").ToArray();
        if (d.TryGetValue("tunnel", out o) && o is string && ((string)o).Length > 0) s.TunnelHint = (string)o;
        if (d.TryGetValue("dhcp", out o) && o is bool) s.Dhcp = (bool)o;
        if (d.TryGetValue("lang", out o) && o is string && ((string)o).Length > 0) s.Lang = L.Norm((string)o);
        s.Servers = Endpoints(d, "servers");
        return s;
    }

    public static string WriteSettings(Settings s) {
        return Js.Serialize(new Dictionary<string, object> {
            { "client", s.Client }, { "cores", s.Cores }, { "tunnel", s.TunnelHint }, { "dhcp", s.Dhcp }, { "lang", s.Lang },
            { "servers", s.Servers.Select(EpDict).ToList() } });
    }

    public static string Payload(string action, Policy p, List<string> imported, Dictionary<string, object> extra = null) {
        var d = new Dictionary<string, object> {
            { "action", action }, { "lang", L.Lang }, { "group", Logic.Group }, { "key", @"HKLM:\" + Logic.JournalKey },
            { "imported", imported ?? new List<string>() },
            { "rules", p == null ? new List<object>() : p.Rules.Select(r => (object)new Dictionary<string, object> {
                { "Id", r.Id }, { "Interface", r.Interface }, { "Program", r.Program }, { "Remote", r.Remote },
                { "Protocol", r.Protocol }, { "Port", r.Port }, { "LocalPort", r.LocalPort } }).ToList() },
            { "tunnel", p == null ? null : p.Tunnel },
            { "tunnelAddrs", p == null ? new List<string>() : p.TunnelAddresses },
            { "endpoints", p == null ? new List<object>() : p.Servers.Select(EpDict).ToList() } };
        if (extra != null) foreach (var kv in extra) d[kv.Key] = kv.Value;
        return Js.Serialize(d);
    }

    /// Root side of Linux/macOS: the payload is re-validated, nothing is trusted as text.
    public static Policy ReadPayload(string text, out string action) {
        var d = Js.Deserialize<Dictionary<string, object>>(text);
        if (d == null) throw new KsError(L.T("e_unknown_action"));
        object o;
        if (d.TryGetValue("lang", out o) && o is string) L.Lang = (string)o;
        action = d.TryGetValue("action", out o) ? Convert.ToString(o) : "";
        if (action != "on" && action != "off" && action != "panic") throw new KsError(L.T("e_unknown_action"));
        var p = new Policy();
        if (d.TryGetValue("tunnel", out o) && o is string && ((string)o).Length > 0) { p.Tunnel = (string)o; p.Mode = Mode.Tun; }
        else p.Mode = Mode.Proxy;
        p.Servers = Endpoints(d, "endpoints");
        foreach (var a in Strings(d, "tunnelAddrs")) {
            System.Net.IPAddress ip;
            if (System.Net.IPAddress.TryParse(a.Split('%')[0], out ip)) p.TunnelAddresses.Add(ip.ToString());
        }
        if (d.TryGetValue("rules", out o) && o is System.Collections.IEnumerable && !(o is string))
            foreach (var x in (System.Collections.IEnumerable)o) {
                var r = x as Dictionary<string, object>; if (r == null) continue;
                var rule = new Rule {
                    Id = Str(r, "Id"), Interface = Str(r, "Interface"), Program = Str(r, "Program"), Remote = Str(r, "Remote"),
                    Protocol = Str(r, "Protocol"), Port = Int(r, "Port"), LocalPort = Int(r, "LocalPort") };
                if (rule.Id == null || !System.Text.RegularExpressions.Regex.IsMatch(rule.Id, @"^[\w\-]{1,32}$")) throw new KsError(L.T("e_invalid", "rule id"));
                if (rule.Protocol != null && rule.Protocol != "tcp" && rule.Protocol != "udp" && rule.Protocol != "icmpv6") throw new KsError(L.T("e_invalid", "protocol"));
                if (rule.Port < 0 || rule.Port > 65535 || rule.LocalPort < 0 || rule.LocalPort > 65535) throw new KsError(L.T("e_invalid", "port"));
                if (rule.Remote != null) {
                    System.Net.IPAddress ip;
                    if (!System.Net.IPAddress.TryParse(rule.Remote, out ip)) throw new KsError(L.T("e_invalid", "address"));
                    rule.Remote = ip.ToString();
                    if (rule.Protocol != "tcp" && rule.Protocol != "udp") throw new KsError(L.T("e_invalid", "protocol"));
                    if (rule.Port < 1) throw new KsError(L.T("e_invalid", "port"));
                }
                p.Rules.Add(rule);
            }
        return p;
    }
    static string Str(Dictionary<string, object> d, string k) {
        object o; return d.TryGetValue(k, out o) && o != null && Convert.ToString(o).Length > 0 ? Convert.ToString(o, CultureInfo.InvariantCulture) : null;
    }
    static int Int(Dictionary<string, object> d, string k) {
        object o; return d.TryGetValue(k, out o) && o is double ? (int)(double)o : 0;
    }

    static object EpDict(Endpoint e) {
        return new Dictionary<string, object> { { "address", e.Address }, { "port", e.Port }, { "protocol", e.Protocol } };
    }
    static List<string> Strings(Dictionary<string, object> d, string k) {
        object o; var l = new List<string>();
        if (!d.TryGetValue(k, out o) || o == null) return l;
        if (o is string) { l.Add((string)o); return l; }   // PowerShell unwraps 1-item arrays
        var seq = o as System.Collections.IEnumerable;
        if (seq != null) foreach (var x in seq) { if (x != null) l.Add(Convert.ToString(x)); }
        return l;
    }
    static List<Endpoint> Endpoints(Dictionary<string, object> d, string k) {
        object o; var l = new List<Endpoint>();
        if (!d.TryGetValue(k, out o) || o == null) return l;
        if (o is Dictionary<string, object>) o = new object[] { o };   // single endpoint unwrapped
        if (o is System.Collections.IEnumerable)
            foreach (var x in (System.Collections.IEnumerable)o) {
                var e = x as Dictionary<string, object>; if (e == null) continue;
                try { l.Add(Endpoint.Make(Convert.ToString(e["address"]), Convert.ToInt32(e["port"]), e.ContainsKey("protocol") ? Convert.ToString(e["protocol"]) : "tcp")); }
                catch (Exception) { }
            }
        return l;
    }
}


/// Minimal JSON: objects -> Dictionary<string,object>, arrays -> List<object>,
/// numbers -> double, plus string/bool/null. Enough for our own small files.
public sealed class MiniJson {
    public T Deserialize<T>(string s) where T : class {
        if (string.IsNullOrWhiteSpace(s)) return null;
        int i = 0; var v = Value(s.TrimStart('\uFEFF'), ref i); Ws(s, ref i);
        return v as T;
    }
    static void Ws(string s, ref int i) { while (i < s.Length && char.IsWhiteSpace(s[i])) i++; }
    static object Value(string s, ref int i) {
        Ws(s, ref i); if (i >= s.Length) throw new FormatException("JSON: unexpected end");
        char c = s[i];
        if (c == '{') {
            var d = new Dictionary<string, object>(); i++; Ws(s, ref i);
            if (s[i] == '}') { i++; return d; }
            while (true) {
                Ws(s, ref i); string k = Str(s, ref i); Ws(s, ref i);
                if (s[i++] != ':') throw new FormatException("JSON: ':' expected");
                d[k] = Value(s, ref i); Ws(s, ref i);
                if (s[i] == ',') { i++; continue; }
                if (s[i++] == '}') return d;
                throw new FormatException("JSON: '}' expected");
            }
        }
        if (c == '[') {
            var l = new List<object>(); i++; Ws(s, ref i);
            if (s[i] == ']') { i++; return l; }
            while (true) {
                l.Add(Value(s, ref i)); Ws(s, ref i);
                if (s[i] == ',') { i++; continue; }
                if (s[i++] == ']') return l;
                throw new FormatException("JSON: ']' expected");
            }
        }
        if (c == '"') return Str(s, ref i);
        if (s.Substring(i).StartsWith("true")) { i += 4; return true; }
        if (s.Substring(i).StartsWith("false")) { i += 5; return false; }
        if (s.Substring(i).StartsWith("null")) { i += 4; return null; }
        int st = i; while (i < s.Length && "+-0123456789.eE".IndexOf(s[i]) >= 0) i++;
        if (st == i) throw new FormatException("JSON: unexpected character");
        return double.Parse(s.Substring(st, i - st), CultureInfo.InvariantCulture);
    }
    static string Str(string s, ref int i) {
        if (s[i] != '"') throw new FormatException("JSON: string expected");
        var sb = new StringBuilder(); i++;
        while (s[i] != '"') {
            char c = s[i++];
            if (c != '\\') { sb.Append(c); continue; }
            char e = s[i++];
            switch (e) {
                case 'n': sb.Append('\n'); break; case 'r': sb.Append('\r'); break; case 't': sb.Append('\t'); break;
                case 'b': sb.Append('\b'); break; case 'f': sb.Append('\f'); break;
                case 'u': sb.Append((char)Convert.ToInt32(s.Substring(i, 4), 16)); i += 4; break;
                default: sb.Append(e); break;
            }
        }
        i++; return sb.ToString();
    }
    public string Serialize(object o) { var sb = new StringBuilder(); Write(sb, o); return sb.ToString(); }
    static void Write(StringBuilder sb, object o) {
        if (o == null) { sb.Append("null"); return; }
        if (o is string) { WriteStr(sb, (string)o); return; }
        if (o is bool) { sb.Append((bool)o ? "true" : "false"); return; }
        if (o is int || o is long || o is double || o is float || o is uint || o is ulong)
            { sb.Append(Convert.ToString(o, CultureInfo.InvariantCulture)); return; }
        var d = o as System.Collections.IDictionary;
        if (d != null) {
            sb.Append('{'); bool first = true;
            foreach (System.Collections.DictionaryEntry kv in d) {
                if (!first) sb.Append(','); first = false;
                WriteStr(sb, Convert.ToString(kv.Key)); sb.Append(':'); Write(sb, kv.Value);
            }
            sb.Append('}'); return;
        }
        var e = o as System.Collections.IEnumerable;
        if (e != null) {
            sb.Append('['); bool first = true;
            foreach (var x in e) { if (!first) sb.Append(','); first = false; Write(sb, x); }
            sb.Append(']'); return;
        }
        WriteStr(sb, o.ToString());
    }
    static void WriteStr(StringBuilder sb, string s) {
        sb.Append('"');
        foreach (char c in s) {
            if (c == '"' || c == '\\') sb.Append('\\').Append(c);
            else if (c < 0x20) sb.Append("\\u").Append(((int)c).ToString("x4"));
            else sb.Append(c);
        }
        sb.Append('"');
    }
}}
