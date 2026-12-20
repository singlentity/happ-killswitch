// Linux / macOS tests on fake command output. Every system call goes to FakeRunner,
// which throws on anything it does not know; every file path is moved into a temp folder.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using HappKs;

sealed class FakeRunner : IRunner {
    public readonly List<string> Log = new List<string>();
    public readonly Dictionary<string, string> Out = new Dictionary<string, string>();
    public Func<string, string[], string> Root;          // simulates the elevated run
    public string LastStdin;
    public string Run(string file, string[] args, string stdin = null, bool check = true, bool merge = false) {
        string cmd = Path.GetFileName(file) + " " + string.Join(" ", args);
        Log.Add(cmd);
        if (stdin != null) LastStdin = stdin;
        if ((file.EndsWith("pkexec") || file.EndsWith("osascript")) && Root != null) return Root(file, args);
        foreach (var kv in Out) if (cmd.StartsWith(kv.Key)) return kv.Value;
        if (Regex.IsMatch(cmd, @"^(nft|pfctl|systemctl|launchctl) ")) return "";      // state changes: recorded only
        throw new InvalidOperationException("unexpected command: " + cmd);
    }
}

static class T {
    public static int Pass, Fail;
    public static void Group(string g) { Console.WriteLine("\n== " + g); }
    public static void Ok(bool c, string name) { if (c) Pass++; else Fail++; Console.WriteLine((c ? "  ok   " : "  FAIL ") + name); }
    public static void Throws(Action a, string name) { try { a(); Ok(false, name); } catch (KsError) { Ok(true, name); } catch (Exception e) { Ok(false, name + " (" + e.GetType().Name + ")"); } }
}

static class UnixTests {
    const string Server = "203.0.113.10", Server6 = "2001:db8:10::5";

    static string IpAddr(bool tunUp) {
        return "[{\"ifindex\":1,\"ifname\":\"lo\",\"flags\":[\"LOOPBACK\",\"UP\"],\"operstate\":\"UNKNOWN\",\"addr_info\":[{\"local\":\"127.0.0.1\"}]}," +
               "{\"ifindex\":2,\"ifname\":\"eth0\",\"flags\":[\"BROADCAST\",\"UP\"],\"operstate\":\"UP\",\"addr_info\":[{\"local\":\"192.168.1.50\"},{\"local\":\"fe80::1\"}]}" +
               (tunUp ? ",{\"ifindex\":7,\"ifname\":\"happ-tun\",\"flags\":[\"POINTOPOINT\",\"UP\"],\"operstate\":\"UNKNOWN\",\"addr_info\":[{\"local\":\"172.19.0.1\"}]}" : "") + "]";
    }

    static void LinuxNet(FakeRunner r, bool tunUp) {
        r.Out["ip -j addr show"] = IpAddr(tunUp);
        r.Out["ip -j route get"] = "[{\"dst\":\"198.51.100.1\",\"dev\":\"" + (tunUp ? "happ-tun" : "eth0") + "\"}]";
        r.Out["ip -j -6 route get"] = "[]";
        r.Out["ss -Htn"] = tunUp
            ? "0 0 192.168.1.50:51000 " + Server + ":443\n0 0 172.19.0.1:40000 198.51.100.77:443\n0 0 192.168.1.50:52000 192.168.1.1:80\n"
            : "";
        r.Out["gsettings"] = "'none'";
    }

    static int Main() {
        L.Lang = "ru";
        string root = Path.Combine(Path.GetTempPath(), "hks-unix-test-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        Environment.SetEnvironmentVariable("XDG_CONFIG_HOME", Path.Combine(root, "config"));
        try { Run(root); }
        finally { try { Directory.Delete(root, true); } catch (Exception) { } }
        Console.WriteLine("\n" + T.Pass + " passed, " + T.Fail + " failed");
        return T.Fail == 0 ? 0 : 1;
    }

    static void Run(string root) {
        // ------------------------------------------------------------------ parsing
        T.Group("Разбор вывода команд");
        string h; int p;
        T.Ok(UnixParse.SplitHostPort("203.0.113.10:443", out h, out p) && h == "203.0.113.10" && p == 443, "ipv4:port");
        T.Ok(UnixParse.SplitHostPort("[2001:db8::1]:8443", out h, out p) && h == "2001:db8::1" && p == 8443, "[ipv6]:port");
        T.Ok(UnixParse.SplitHostPort("203.0.113.10.443", out h, out p) && h == "203.0.113.10" && p == 443, "macOS a.b.c.d.port");
        T.Ok(UnixParse.SplitHostPort("2001:db8::1.443", out h, out p) && h == "2001:db8::1" && p == 443, "macOS ipv6.port");
        T.Ok(!UnixParse.SplitHostPort("*.*", out h, out p), "мусор отбрасывается");

        var ad = UnixParse.LinuxAdapters(IpAddr(true), new HashSet<string> { "eth0" });
        T.Ok(ad.Count == 3 && ad.Single(a => a.Name == "happ-tun").Virtual && !ad.Single(a => a.Name == "eth0").Virtual, "Linux: адаптеры и физический eth0");
        T.Ok(UnixParse.LinuxRouteDev("[{\"dev\":\"happ-tun\"}]") == "happ-tun", "Linux: маршрут по умолчанию");
        var peers = UnixParse.Peers(UnixParse.LinuxSs("0 0 192.168.1.50:51000 203.0.113.10:443\n0 0 172.19.0.1:4000 198.51.100.7:443\n0 0 192.168.1.50:5 10.0.0.1:22\n0 0 [::ffff:192.168.1.50]:6 [2001:db8:10::5]:443"),
                                    new HashSet<string> { "172.19.0.1" });
        T.Ok(peers.Count == 2 && peers.Any(x => x.Ep.Address == Server) && peers.Any(x => x.Ep.Address == Server6), "Linux ss: сервер виден, туннель и LAN отброшены");

        string ifc = "lo0: flags=8049<UP,LOOPBACK,RUNNING,MULTICAST> mtu 16384\n\tinet 127.0.0.1 netmask 0xff000000\n" +
                     "en0: flags=8863<UP,BROADCAST,SMART,RUNNING> mtu 1500\n\tinet6 fe80::1%en0 prefixlen 64\n\tinet 192.168.1.50 netmask 0xffffff00\n\tstatus: active\n" +
                     "en1: flags=8863<UP,BROADCAST> mtu 1500\n\tstatus: inactive\n" +
                     "utun4: flags=8051<UP,POINTOPOINT,RUNNING,MULTICAST> mtu 1500\n\tinet 172.19.0.1 --> 172.19.0.1 netmask 0xffffffff\n";
        var mad = UnixParse.MacAdapters(ifc);
        T.Ok(mad.Count == 4 && mad.Single(a => a.Name == "utun4").Virtual && !mad.Single(a => a.Name == "en0").Virtual && !mad.Single(a => a.Name == "en1").Up, "macOS: ifconfig");
        T.Ok(UnixParse.MacRouteDev("   route to: 198.51.100.1\n  interface: utun4\n") == "utun4", "macOS: route get");
        var mp = UnixParse.Peers(UnixParse.MacNetstat("tcp4  0 0  192.168.1.50.51000  203.0.113.10.443  ESTABLISHED\ntcp4 0 0 172.19.0.1.4000 198.51.100.7.443 ESTABLISHED\ntcp4 0 0 *.22 *.* LISTEN"),
                                 new HashSet<string> { "172.19.0.1" });
        T.Ok(mp.Count == 1 && mp[0].Ep.Address == Server, "macOS: netstat");
        bool en, lb;
        UnixParse.MacProxy("<dictionary> {\n  SOCKSEnable : 1\n  SOCKSProxy : 127.0.0.1\n  SOCKSPort : 10808\n}", out en, out lb);
        T.Ok(en && lb, "macOS: системный прокси на localhost");
        UnixParse.MacProxy("<dictionary> {\n  HTTPEnable : 0\n}", out en, out lb);
        T.Ok(!en && !lb, "macOS: прокси выключен");
        var ps = UnixParse.MacPs("  1 /sbin/launchd\n412 /Applications/Happ.app/Contents/MacOS/Happ\n 413 /Applications/Happ.app/Contents/Frameworks/core/xray\n").ToList();
        T.Ok(ps.Count == 3 && ps[2].Item1 == 413 && ps[2].Item2.EndsWith("xray"), "macOS: ps");
        T.Ok(UnixParse.PfToken("pf enabled\nToken : 1234567890\n") == "1234567890", "macOS: токен pfctl -E");
        T.Ok(UnixParse.OldNftTables("table inet filter\ntable inet happ_killswitch\ntable inet kernel_killswitch\ntable ip KillSwitch\n")
                 .SequenceEqual(new[] { "inet kernel_killswitch", "ip KillSwitch" }), "Linux: старые таблицы kill switch найдены, наша и чужие не тронуты");

        // ------------------------------------------------------------------ rule text
        T.Group("Правила nftables и pf");
        var d = new Detection { Mode = Mode.Tun, Tunnel = "happ-tun" };
        var pol = Logic.BuildPolicy(d, new List<Endpoint> { Endpoint.Make(Server, 443, "tcp"), Endpoint.Make(Server6, 443, "udp") },
                                    new List<string> { "/opt/happ/core/xray" }, true, false);
        pol.TunnelAddresses.Add("172.19.0.1");
        string nft = UnixParse.Nft(pol);
        T.Ok(nft.Contains("policy drop;"), "nft: всё исходящее по умолчанию запрещено (IPv4 и IPv6: таблица inet)");
        T.Ok(nft.Contains("table inet happ_killswitch") && nft.Contains("delete table inet happ_killswitch"), "nft: атомарная замена своей таблицы");
        T.Ok(nft.Contains("oifname \"happ-tun\" accept") && nft.Contains("oifname \"lo\" accept"), "nft: туннель и loopback разрешены");
        T.Ok(nft.Contains("ip daddr 203.0.113.10 tcp dport 443 accept") && nft.Contains("ip6 daddr 2001:db8:10::5 udp dport 443 accept"), "nft: только адрес и порт сервера");
        T.Ok(!nft.Contains("dport 53") && !nft.Contains("eth0"), "nft: DNS и физический адаптер напрямую не разрешены");
        T.Ok(nft.Contains("udp sport 68 udp dport 67 accept") && nft.Contains("nd-neighbor-solicit"), "nft: DHCP и NDP для восстановления туннеля");
        string pf = UnixParse.Pf(pol);
        var pfl = pf.Trim().Split('\n');
        T.Ok(pfl.Last() == "block drop out quick all", "pf: последнее правило блокирует всё");
        T.Ok(pf.Contains("pass out quick on happ-tun all") && pf.Contains("from 172.19.0.1 to any"), "pf: туннель по имени и по адресу (utun может смениться)");
        T.Ok(pf.Contains("inet proto tcp from any to 203.0.113.10 port 443") && pf.Contains("inet6 proto udp from any to 2001:db8:10::5 port 443"), "pf: сервер");
        T.Ok(!pf.Contains("port 53"), "pf: DNS мимо туннеля закрыт");
        T.Ok(pfl.Take(pfl.Length - 1).All(l => l.StartsWith("pass out quick ") && l.EndsWith(" no state")), "pf: уже открытые соединения Happ не обрываются при включении");
        T.Throws(() => UnixParse.Iface("tun0\" accept"), "имя адаптера с кавычкой отклонено");
        T.Throws(() => UnixParse.Iface("tun0; flush ruleset"), "имя адаптера с командой отклонено");
        T.Ok(UnixParse.LaunchDaemon("/Library/Application Support/HappKillSwitch/pf.rules").Contains("RunAtLoad"), "macOS: правила возвращаются после перезагрузки");
        T.Ok(UnixParse.SystemdUnit("/usr/sbin/nft", "/var/lib/happ-killswitch/rules.nft").Contains("Before=network-pre.target"), "Linux: правила грузятся до сети");

        // ------------------------------------------------------------------ payload validation
        T.Group("Проверка команды на стороне root");
        string act;
        var back = Json.ReadPayload(Json.Payload("on", pol, null), out act);
        T.Ok(act == "on" && back.Tunnel == "happ-tun" && back.Servers.Count == 2 && back.Rules.Count == pol.Rules.Count && back.TunnelAddresses.SequenceEqual(new[] { "172.19.0.1" }), "команда переживает JSON без потерь");
        T.Ok(UnixParse.Nft(back) == nft, "правила из команды совпадают с исходными");
        T.Throws(() => Json.ReadPayload("{\"action\":\"rm -rf\"}", out act), "неизвестное действие отклонено");
        T.Throws(() => Json.ReadPayload("{\"action\":\"on\",\"rules\":[{\"Id\":\"server0\",\"Remote\":\"1.2.3.4 accept; flush\",\"Protocol\":\"tcp\",\"Port\":443}]}", out act), "адрес с командой отклонён");
        T.Throws(() => Json.ReadPayload("{\"action\":\"on\",\"rules\":[{\"Id\":\"server0\",\"Remote\":\"1.2.3.4\",\"Protocol\":\"tcp } accept\",\"Port\":443}]}", out act), "протокол с командой отклонён");
        T.Throws(() => Json.ReadPayload("{\"action\":\"on\",\"rules\":[{\"Id\":\"server0\",\"Remote\":\"1.2.3.4\",\"Protocol\":\"tcp\",\"Port\":70000}]}", out act), "порт вне диапазона отклонён");

        // ------------------------------------------------------------------ Linux: three states, through the real backend
        T.Group("Linux: подключён → туннель потерян → восстановлен");
        string lr = Path.Combine(root, "linux");
        Directory.CreateDirectory(Path.Combine(lr, "sys/class/net/eth0/device"));
        Directory.CreateDirectory(Path.Combine(lr, "sys/class/net/happ-tun"));
        foreach (var x in new[] { "100:Happ", "101:xray" }) {
            var parts = x.Split(':'); var pd = Path.Combine(lr, "proc", parts[0]); Directory.CreateDirectory(pd);
            File.WriteAllText(Path.Combine(pd, "comm"), parts[1] + "\n");
        }
        Directory.CreateDirectory(Path.Combine(lr, "usr/sbin")); File.WriteAllText(Path.Combine(lr, "usr/sbin/nft"), "");
        Directory.CreateDirectory(Path.Combine(lr, "usr/bin")); File.WriteAllText(Path.Combine(lr, "usr/bin/pkexec"), ""); File.WriteAllText(Path.Combine(lr, "usr/bin/systemctl"), "");
        Directory.CreateDirectory(Path.Combine(lr, "etc/systemd/system"));

        var fr = new FakeRunner();
        var lin = new LinuxBackend(fr) { Root = lr };
        fr.Root = (file, args) => { lin.ApplyAsRoot(File.ReadAllText(args[2])); return ""; };   // what pkexec would run
        var cfg = lin.LoadSettings();
        T.Ok(!cfg.BindPrograms, "Linux: правила по адресу сервера, не по программе");

        LinuxNet(fr, true);
        Snapshot s; Firewall fw; lin.Read(cfg, out s, out fw);
        var v = Screens.Build(s, fw, cfg);
        T.Ok(v.Title == "Защита выключена" && v.CanOn && v.Policy != null && v.Policy.Tunnel == "happ-tun", "до включения: найден TUN happ-tun и сервер");
        T.Ok(v.Policy.Servers.Single().Address == Server, "сервер определён по соединению через eth0");

        fr.Log.Clear();
        lin.Apply("on", v.Policy);
        T.Ok(fr.Log[0].StartsWith("pkexec ") && fr.Log[0].Contains("--apply"), "включение идёт через pkexec одной короткой командой");
        int dry = fr.Log.FindIndex(c => c.StartsWith("nft -c -f -")), load = fr.Log.FindIndex(c => Regex.IsMatch(c, @"^nft -f .*rules\.nft$"));
        T.Ok(dry > 0 && load > dry, "nft: сначала проверка, потом загрузка");
        T.Ok(fr.LastStdin.Contains("policy drop;"), "в nft ушёл запрет по умолчанию");
        T.Ok(fr.Log.Any(c => c == "systemctl enable happ-killswitch.service") && File.Exists(Path.Combine(lr, "etc/systemd/system/happ-killswitch.service")), "systemd-юнит для перезагрузки");
        T.Ok(File.Exists(lin.JournalPath), "журнал записан после загрузки правил");

        lin.Read(cfg, out s, out fw); v = Screens.Build(s, fw, cfg);
        T.Ok(v.Title == "Защищено" && v.Look == Look.Good && Screens.Word(v) == "ON", "1) VPN подключён → «Защищено», ON.");

        LinuxNet(fr, false);
        lin.Read(cfg, out s, out fw); v = Screens.Build(s, fw, cfg);
        T.Ok(v.Title == "VPN отключился" && v.Armed, "2) туннель потерян → «VPN отключился», блокировка держится");
        T.Ok(Logic.Allows(Json.ReadPayload(Json.Payload("on", lin_Policy(lin), null), out act), new Packet("eth0", "198.51.100.77", 443)) == false, "2) прямой трафик через eth0 не пропускается");

        LinuxNet(fr, true);
        lin.Read(cfg, out s, out fw); v = Screens.Build(s, fw, cfg);
        T.Ok(v.Title == "Защищено", "3) туннель восстановлен → снова «Защищено»");

        fr.Log.Clear();
        fr.Out["nft list tables"] = "table inet happ_killswitch\ntable inet kernel_killswitch\n";
        lin.Apply("panic", null);
        T.Ok(fr.Log.Contains("nft delete table inet happ_killswitch") && fr.Log.Contains("nft delete table inet kernel_killswitch"), "аварийно: удаляются наша и старые таблицы");
        T.Ok(!File.Exists(lin.JournalPath) && !File.Exists(Path.Combine(lr, "etc/systemd/system/happ-killswitch.service")), "аварийно: журнал и юнит удалены");
        lin.Read(cfg, out s, out fw);
        T.Ok(Screens.Build(s, fw, cfg).Title == "Защита выключена", "после выключения окно снова «Защита выключена»");

        // ------------------------------------------------------------------ macOS
        T.Group("macOS: pf");
        string mr = Path.Combine(root, "mac");
        Directory.CreateDirectory(Path.Combine(mr, "Library/LaunchDaemons"));
        var fm = new FakeRunner();
        var mac = new MacBackend(fm) { Root = mr };
        fm.Root = (file, args) => {
            var m = Regex.Match(args[1], @"--apply '([^']+)'");
            mac.ApplyAsRoot(File.ReadAllText(m.Groups[1].Value)); return "";
        };
        fm.Out["ifconfig"] = ifc;
        fm.Out["route -n get -inet6"] = "";
        fm.Out["route -n get"] = "interface: utun4\n";
        fm.Out["ps -axo"] = "100 /Applications/Happ.app/Contents/MacOS/Happ\n101 /Applications/Happ.app/Contents/Frameworks/xray\n";
        fm.Out["netstat"] = "tcp4 0 0 192.168.1.50.51000 203.0.113.10.443 ESTABLISHED\n";
        fm.Out["scutil"] = "<dictionary> {\n}";
        fm.Out["pfctl -E"] = "pf enabled\nToken : 99887766\n";
        var mcfg = mac.LoadSettings();
        mac.Read(mcfg, out s, out fw); v = Screens.Build(s, fw, mcfg);
        T.Ok(v.CanOn && v.Policy.Tunnel == "utun4", "macOS: найден utun4 и сервер");
        fm.Log.Clear();
        mac.Apply("on", v.Policy);
        T.Ok(fm.Log[0].StartsWith("osascript -e do shell script") && fm.Log[0].Contains("with administrator privileges"), "macOS: один запрос пароля администратора");
        int chk = fm.Log.FindIndex(c => c.StartsWith("pfctl -n -a " + UnixParse.PfAnchor)), ld = fm.Log.FindIndex(c => c.StartsWith("pfctl -a " + UnixParse.PfAnchor + " -f"));
        T.Ok(chk > 0 && ld > chk, "pf: сначала проверка синтаксиса, потом загрузка");
        T.Ok(File.Exists(Path.Combine(mr, "Library/LaunchDaemons/com.happ.killswitch.plist")), "LaunchDaemon для перезагрузки");
        mac.Read(mcfg, out s, out fw);
        T.Ok(Screens.Build(s, fw, mcfg).Title == "Защищено", "macOS: «Защищено»");
        fm.Out["route -n get"] = "interface: en0\n"; fm.Out["netstat"] = "";
        mac.Read(mcfg, out s, out fw);
        T.Ok(Screens.Build(s, fw, mcfg).Title == "VPN отключился", "macOS: туннель потерян → «VPN отключился»");
        fm.Out["ifconfig"] = ifc.Replace("utun4", "utun9"); fm.Out["route -n get"] = "interface: utun9\n";
        mac.Read(mcfg, out s, out fw);
        T.Ok(Screens.Build(s, fw, mcfg).Title == "Защищено", "macOS: после переподключения utun сменил номер → снова «Защищено»");
        fm.Log.Clear();
        mac.Apply("off", null);
        T.Ok(fm.Log.Contains("pfctl -a " + UnixParse.PfAnchor + " -F rules") && fm.Log.Contains("pfctl -X 99887766"), "macOS: выключение снимает якорь и отпускает свой токен pf");
        T.Ok(!File.Exists(mac.JournalPath), "macOS: журнал удалён");
        fm.Out["ifconfig"] = ifc; fm.Out["route -n get"] = "interface: utun4\n"; fm.Out["netstat"] = "tcp4 0 0 192.168.1.50.51000 203.0.113.10.443 ESTABLISHED\n";
        fm.Out["ps -axo"] = "100 /Applications/Happ.app/Contents/PlugIns/Tunnel.appex/Contents/MacOS/Tunnel\n";
        mac.Read(mcfg, out s, out fw); v = Screens.Build(s, fw, mcfg);
        T.Ok(v.CanOn, "macOS: Happ из App Store (ядро внутри расширения, без отдельного xray)");
        Directory.CreateDirectory(Path.Combine(mr, "Library/LaunchDaemons/com.happ.killswitch.plist"));   // the write will fail
        fm.Log.Clear(); bool failed = false;
        try { mac.Apply("on", v.Policy); } catch (Exception) { failed = true; }
        T.Ok(failed && fm.Log.Contains("pfctl -a " + UnixParse.PfAnchor + " -F rules") && fm.Log.Contains("pfctl -X 99887766") && !File.Exists(mac.JournalPath), "macOS: сбой при включении → правила сняты, интернет не остаётся закрытым");
        fm.Out["ps -axo"] = "100 /Applications/HappKillSwitch.app/Contents/MacOS/happ-killswitch\n";
        mac.Read(mcfg, out s, out fw);
        T.Ok(!s.ClientRunning, "собственное окно не принимается за Happ");

        // ------------------------------------------------------------------ static checks
        T.Group("Статические проверки");
        string src = Path.Combine(AppContext.BaseDirectory, "src");
        string prog = File.ReadAllText(Path.Combine(src, "Program.cs"));
        int none = prog.IndexOf("backend == null"), apply = prog.IndexOf("ApplyAsRoot"), ui = prog.IndexOf("StartWithClassicDesktopLifetime");
        T.Ok(none > 0 && none < apply && none < ui, "неподдерживаемая ОС: выход до любых действий");
        T.Ok(prog.Contains("GetEuid() != 0"), "--apply без root отказывается");
        string sys = File.ReadAllText(Path.Combine(src, "UnixSystem.cs"));
        T.Ok(!sys.Contains("\"/bin/sh\"") && !sys.Contains("bash"), "команды запускаются без shell (нет подстановки строк)");
        T.Ok(!File.ReadAllText(Path.Combine(src, "UnixParse.cs")).Contains("Process"), "UnixParse не запускает программы");
    }

    static Policy lin_Policy(LinuxBackend b) {
        var j = Json.ReadJournal(File.ReadAllText(b.JournalPath));
        return Logic.BuildPolicy(new Detection { Mode = Mode.Tun, Tunnel = j.Tunnel }, j.Endpoints, new List<string> { "/x" }, true, false);
    }
}
