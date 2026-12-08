// Tests on fictional data. This assembly is built from Core.cs + Json.cs only:
// the Windows layer is not even compiled in, so nothing here can touch the system.
// Addresses come from documentation ranges (RFC 5737 / RFC 3849).
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HappKs;

static class Fake {
    public const string Tun = "vpn-tun", Nic = "Ethernet", TunGuid = "{11111111-2222-3333-4444-555555555555}";
    public const string Xray = @"C:\Apps\VpnClient\core\xray.exe", SingBox = @"C:\Apps\VpnClient\core\sing-box.exe";
    public static readonly Endpoint Server = Endpoint.Make("203.0.113.10", 443, "tcp");

    public static Snapshot Snap(bool tunUp = true, bool client = true, bool proxy = false, int peers = 1) {
        var s = new Snapshot { ClientRunning = client, ProxyEnabled = proxy, ProxyLoopback = proxy };
        s.Adapters.Add(new Adapter { Name = Nic, Index = 8, Up = true, Virtual = false, Addresses = { "192.168.1.50" } });
        s.Adapters.Add(new Adapter { Name = Tun, Index = 12, Up = tunUp, Virtual = true, Guid = TunGuid, Addresses = { "172.19.0.1" } });
        s.BestV4 = s.BestV6 = tunUp ? 12 : 8;
        if (client) {
            s.CorePrograms.AddRange(new[] { Xray, SingBox });
            if (peers >= 1) s.Peers.Add(new Peer { Ep = Server, Connections = 3 });
            if (peers >= 2) s.Peers.Add(new Peer { Ep = Endpoint.Make("198.51.100.7", 443, "tcp"), Connections = 2 });
        }
        return s;
    }

    public static Firewall Fw(bool armed = false, bool oldActive = false, bool block = false) {
        var fw = new Firewall();
        foreach (var p in new[] { "Domain", "Private", "Public" }) { fw.Enabled[p] = true; fw.Block[p] = block || armed || oldActive; }
        if (!armed && !oldActive) fw.Rules.Add(FwRule.Parse("CoreNet-DHCP-Out", "v2.33|Action=Allow|Active=TRUE|Dir=Out|Name=Core Networking - DHCP|"));
        else fw.Rules.Add(FwRule.Parse("CoreNet-DHCP-Out", "v2.33|Action=Allow|Active=FALSE|Dir=Out|Name=Core Networking - DHCP|"));
        if (oldActive) {
            fw.Rules.Add(FwRule.Parse("Old-Tunnel", "v2.33|Action=Allow|Active=TRUE|Dir=Out|IF={AAAA}|Name=old tunnel|EmbedCtxt=Kernel-Happ-Strict-KillSwitch-v1|"));
            fw.Rules.Add(FwRule.Parse("Old-Prep", "v2.33|Action=Allow|Active=FALSE|Dir=Out|Name=prep|EmbedCtxt=Kernel Happ KillSwitch Prepared|"));
        }
        if (armed) {
            fw.Rules.Add(FwRule.Parse("Happ-KillSwitch-tunnel-1", "v2.33|Action=Allow|Active=TRUE|Dir=Out|IF=" + TunGuid + "|Name=Happ Kill Switch: tunnel|EmbedCtxt=Happ-KillSwitch|"));
            fw.Rules.Add(FwRule.Parse("Happ-KillSwitch-server0-0-1", "v2.33|Action=Allow|Active=TRUE|Dir=Out|Protocol=6|RPort=443|RA4=203.0.113.10|App=" + Xray + "|Name=Happ Kill Switch: server|EmbedCtxt=Happ-KillSwitch|"));
            fw.Journal = new Journal { Tunnel = Tun, Endpoints = { Server }, Rules = { "CoreNet-DHCP-Out" } };
        }
        return fw;
    }
}

static class T {
    static int pass, fail; static string group = "";
    public static void Group(string g) { group = g; Console.WriteLine("\n" + g); }
    public static void Ok(bool cond, string name) {
        if (cond) { pass++; Console.WriteLine("  ok    " + name); }
        else { fail++; Console.WriteLine("  FAIL  " + name); }
    }
    public static void Throws(Action a, string name) {
        try { a(); Ok(false, name); } catch (KsError) { Ok(true, name); }
    }
    public static int Done() { Console.WriteLine("\n" + pass + " passed, " + fail + " failed"); return fail == 0 ? 0 : 1; }
}

static class Tests {
    static Policy PolicyFor(Snapshot s) {
        var d = Logic.Detect(s, null);
        return Logic.BuildPolicy(d, Logic.ChooseServers(s, new Settings()), s.CorePrograms, true);
    }
    static Packet P(string iface, string ip, int port, string proto = "tcp", string prog = null, int lport = 50000) {
        var p = new Packet(iface, ip, port) { Protocol = proto, LocalPort = lport };
        if (prog != null) p.Program = prog;
        return p;
    }

    static int Main(string[] args) {
        string ps1 = args.Length > 0 ? args[0] : null;
        L.Lang = "ru";

        T.Group("Безопасность сборки");
        T.Ok(typeof(Logic).Assembly.GetTypes().All(t => t.Name != "WinSystem" && t.Name != "Native" && t.Name != "Wfp"),
             "в тестовой сборке нет системного слоя Windows");

        T.Group("Определение режима Happ");
        var d = Logic.Detect(Fake.Snap(), null);
        T.Ok(d.Mode == Mode.Tun && d.Tunnel == Fake.Tun, "TUN по фактическому маршруту");
        d = Logic.Detect(Fake.Snap(proxy: true), null);
        T.Ok(d.Mode == Mode.Tun && d.Notes.Any(n => n.Contains("прокси")), "TUN важнее системного прокси");
        d = Logic.Detect(Fake.Snap(tunUp: false, proxy: true), null);
        T.Ok(d.Mode == Mode.Proxy, "только системный прокси");
        d = Logic.Detect(Fake.Snap(tunUp: false), null);
        T.Ok(d.Mode == Mode.Unknown && d.Missing[0].Contains(Fake.Nic), "неизвестно → объясняет, чего не хватает");
        d = Logic.Detect(Fake.Snap(client: false), null);
        T.Ok(d.Mode == Mode.Unknown && d.Missing[0].Contains("не запущен"), "Happ не запущен");
        d = Logic.Detect(Fake.Snap(), "other-tun");
        T.Ok(d.Mode == Mode.Unknown, "адаптер из настроек не найден → не угадываем");

        T.Group("Выбор сервера (без угадывания)");
        T.Ok(Logic.ChooseServers(Fake.Snap(), new Settings())[0].Equals(Fake.Server), "одно соединение → сервер известен");
        T.Throws(() => Logic.ChooseServers(Fake.Snap(peers: 2), new Settings()), "два соединения → нужен выбор");
        T.Throws(() => Logic.ChooseServers(Fake.Snap(peers: 0), new Settings()), "нет соединений → отказ");
        var cfg = new Settings { Servers = { Fake.Server } };
        T.Ok(Logic.ChooseServers(Fake.Snap(peers: 2), cfg)[0].Equals(Fake.Server), "сохранённый выбор используется");
        var stale = new Settings { Servers = { Endpoint.Make("192.0.2.99", 443, "tcp") } };
        T.Throws(() => Logic.ChooseServers(Fake.Snap(peers: 2), stale), "устаревший выбор не используется");
        var v = Screens.Build(Fake.Snap(peers: 2), Fake.Fw(), new Settings());
        T.Ok(v.NeedsPick && v.Candidates.Count == 2 && v.Candidates[0].Equals(Fake.Server) && v.Action == null && !v.CanOn && v.Facts.Any(x => x[1] == "выберите ниже"), "окно предлагает выбрать сервер, кнопка ждёт выбора");
        T.Throws(() => Endpoint.Make("vpn.example.com", 443, "tcp"), "домен вместо IP отклоняется");
        T.Throws(() => Endpoint.Make("127.0.0.1", 443, "tcp"), "loopback как сервер отклоняется");
        T.Ok(!Fake.Server.Masked().Contains("113.10"), "адрес в окне скрыт");

        T.Group("Список серверов (ошибка «нельзя выбрать другой»)");
        var busy = Fake.Snap(peers: 0);
        busy.Peers.Add(new Peer { Ep = Fake.Server, Connections = 79 });
        busy.Peers.Add(new Peer { Ep = Endpoint.Make("198.51.100.5", 443, "tcp"), Connections = 1 });
        busy.Peers.Add(new Peer { Ep = Endpoint.Make("198.51.100.6", 443, "tcp"), Connections = 1 });
        T.Ok(Logic.ChooseServers(busy, new Settings())[0].Equals(Fake.Server), "явный лидер по соединениям выбирается сам");
        v = Screens.Build(busy, Fake.Fw(), new Settings());
        T.Ok(v.NeedsPick && v.CanOn && v.Chosen == 0 && v.Star == 0 && v.Item(0).Contains("VPN-сервер") && v.Item(1).Contains("сайт без VPN"), "список виден, сервер подписан словами и уже выбран");
        var picked = new Settings { Servers = { Endpoint.Make("198.51.100.5", 443, "tcp") } };
        v = Screens.Build(busy, Fake.Fw(), picked);
        T.Ok(v.NeedsPick && v.Chosen == 1, "после выбора адреса список не пропадает: можно выбрать другой");
        T.Ok(v.Facts.Any(x => x[0] == "Сервер" && x[2] == "warn") && v.Detail.Contains("VPN-сервер"), "выбран почти пустой адрес → предупреждение «это не сервер»");
        v = Screens.Build(busy, Fake.Fw(armed: true), picked);
        T.Ok(!v.NeedsPick, "при включённой защите список скрыт: сервер меняют выключив защиту");

        T.Group("Обновления");
        T.Ok(Updates.Newer("4.1.0", "v4.2.0") && Updates.Newer("4.1.0", "v4.1.1") && Updates.Newer("4.1.0", "5.0"), "новая версия на GitHub замечена");
        T.Ok(!Updates.Newer("4.1.0", "v4.1.0") && !Updates.Newer("4.1.0", "v4.0.9") && !Updates.Newer("4.10.0", "v4.9.0"), "та же или старая — плашки нет");
        T.Ok(!Updates.Newer("4.1.0", "latest") && !Updates.Newer("4.1.0", null) && !Updates.Newer("4.1.0", "v4.2.0.1.5"), "непонятный тег — плашки нет");
        T.Ok(Json.ReleaseTag("{\"tag_name\":\"v4.2.0\",\"draft\":false,\"prerelease\":false,\"assets\":[]}") == "v4.2.0"
             && Json.ReleaseTag("{\"tag_name\":\"v5.0.0\",\"prerelease\":true}") == null && Json.ReleaseTag("{\"message\":\"Not Found\"}") == null, "ответ GitHub разбирается, черновики и бета пропускаются");
        T.Ok(Updates.Pretty("v4.2.0") == "4.2.0" && L.T("upd_banner", "4.2.0").Contains("4.2.0"), "текст плашки с номером версии");

        T.Group("Языки");
        string miss; T.Ok(L.Complete(out miss), "все строки переведены на все " + L.Codes.Length + " языков" + (miss == null ? "" : " (нет: " + miss + ")"));
        T.Ok(L.Norm("zh-CN") == "zh" && L.Norm("be-BY") == "ru" && L.Norm("pt_BR.UTF-8") == "pt" && L.Norm("xx") == "en" && L.Norm(null) == "en", "язык системы определяется");
        L.Lang = "en"; var ve = Screens.Build(Fake.Snap(), Fake.Fw(armed: true), new Settings());
        L.Lang = "zh"; var vz = Screens.Build(Fake.Snap(), Fake.Fw(armed: true), new Settings());
        L.Lang = "ru";
        T.Ok(ve.Title == "Protected" && vz.Title == "已保护" && L.T("info_body").Contains("IP"), "окно переключается на английский и китайский");
        T.Ok(Json.ReadSettings(Json.WriteSettings(new Settings { Lang = "de" })).Lang == "de", "выбранный язык сохраняется");

        T.Group("Утечки при включённой защите");
        var pol = PolicyFor(Fake.Snap());
        T.Ok(Logic.Allows(pol, P(Fake.Tun, "93.184.216.34", 443)), "через туннель — проходит");
        T.Ok(Logic.Allows(pol, P(Fake.Tun, "2001:db8::1", 443)), "IPv6 через туннель — проходит");
        T.Ok(!Logic.Allows(pol, P(Fake.Nic, "93.184.216.34", 443)), "IPv4 напрямую — блок");
        T.Ok(!Logic.Allows(pol, P(Fake.Nic, "2001:db8::1", 443)), "IPv6 напрямую — блок");
        T.Ok(!Logic.Allows(pol, P(Fake.Nic, "192.0.2.53", 53, "udp")), "DNS UDP напрямую — блок");
        T.Ok(!Logic.Allows(pol, P(Fake.Nic, "2001:db8::53", 53, "tcp")), "DNS TCP/IPv6 напрямую — блок");
        T.Ok(Logic.Allows(pol, P(Fake.Nic, Fake.Server.Address, 443, prog: Fake.Xray)), "ядро → сервер (для переподключения)");
        T.Ok(Logic.Allows(pol, P(Fake.Nic, Fake.Server.Address, 443, prog: Fake.SingBox)), "sing-box → сервер");
        T.Ok(!Logic.Allows(pol, P(Fake.Nic, Fake.Server.Address, 443)), "браузер → сервер напрямую — блок");
        T.Ok(!Logic.Allows(pol, P(Fake.Nic, Fake.Server.Address, 80, prog: Fake.Xray)), "ядро → другой порт — блок");
        T.Ok(!Logic.Allows(pol, P(Fake.Nic, "198.51.100.7", 443, prog: Fake.Xray)), "ядро → другой IP — блок");
        T.Ok(Logic.Allows(pol, P(Fake.Nic, "255.255.255.255", 67, "udp", lport: 68)), "DHCP — проходит");
        T.Ok(Logic.Allows(pol, P("Loopback", "127.0.0.1", 10808)), "локальный прокси — проходит");
        var pol6 = Logic.BuildPolicy(Logic.Detect(Fake.Snap(), null), new List<Endpoint> { Endpoint.Make("2001:db8::10", 443, "tcp") }, Fake.Snap().CorePrograms, true);
        T.Ok(pol6.Rules.Any(r => r.Id == "ndp") && !pol.Rules.Any(r => r.Id == "ndp"), "IPv6-сервер → NDP только тогда");
        T.Throws(() => Logic.BuildPolicy(Logic.Detect(Fake.Snap(), null), new List<Endpoint> { Fake.Server }, new List<string>(), true), "без ядра Happ не включается");
        T.Throws(() => new Rule { Interface = "x'; Remove-Item C:\\" }.Check(), "опасное имя адаптера отклоняется");
        T.Throws(() => new Rule { Program = "evil.exe" }.Check(), "путь ядра без диска отклоняется");

        T.Group("Общее блокирующее правило (вместо отключения чужих правил)");
        Func<Packet, Packet> own = k => { k.OwnRule = true; return k; };
        T.Ok(!Logic.Allows(pol, own(P(Fake.Nic, "93.184.216.34", 443))), "программа со своим разрешением → напрямую всё равно блок");
        T.Ok(!Logic.Allows(pol, own(P(Fake.Nic, "192.0.2.53", 53, "udp"))) && !Logic.Allows(pol, own(P(Fake.Nic, "2001:db8::53", 53, "udp"))), "DNS мимо VPN — блок, даже с чужим разрешением");
        T.Ok(Logic.Allows(pol, own(P(Fake.Tun, "93.184.216.34", 443))), "с чужим разрешением через туннель — проходит");
        T.Ok(!Logic.Allows(pol, P(Fake.Nic, "192.168.1.1", 67, "udp", lport: 68)), "DHCP напрямую на роутер — блок (продление идёт широковещательно)");
        pol.TunnelAddresses = new List<string> { "172.19.0.1", "fe80::1%12" };
        List<string> gl, gr; Logic.Guard(pol, out gl, out gr);
        T.Ok(gr.SequenceEqual(new[] { "0.0.0.0-203.0.113.9", "203.0.113.11-255.255.255.254", "::-ffff:ffff:ffff:ffff:ffff:ffff:ffff:ffff" }),
             "блокирует все адреса, кроме сервера и широковещательного: " + string.Join(", ", gr));
        T.Ok(gl.SequenceEqual(new[] { "0.0.0.0-172.19.0.0", "172.19.0.2-255.255.255.255", "::-fe80::", "fe80::2-ffff:ffff:ffff:ffff:ffff:ffff:ffff:ffff" }),
             "кроме адресов самого туннеля: " + string.Join(", ", gl));
        List<string> gl6, gr6; pol6.TunnelAddresses = new List<string> { "172.19.0.1" }; Logic.Guard(pol6, out gl6, out gr6);
        T.Ok(gr6.Contains("::-2001:db8::f") && gr6.Contains("2001:db8::11-fe7f:ffff:ffff:ffff:ffff:ffff:ffff:ffff") && gr6.Contains("fec0::-feff:ffff:ffff:ffff:ffff:ffff:ffff:ffff")
             && gr6.Contains("0.0.0.0-255.255.255.254"), "IPv6-сервер: открыт он и служебные адреса соседей: " + string.Join(", ", gr6));
        var polNoAddr = PolicyFor(Fake.Snap()); polNoAddr.TunnelAddresses.Clear();
        T.Throws(() => { List<string> a, b; Logic.Guard(polNoAddr, out a, out b); }, "TUN без адреса → не включаем (иначе закрыли бы и туннель)");
        var fwG = Fake.Fw(armed: true);
        fwG.Rules.Add(FwRule.Parse("Happ-KillSwitch-guard-1", "v2.33|Action=Block|Active=TRUE|Dir=Out|Name=Happ Kill Switch: guard|EmbedCtxt=Happ-KillSwitch|"));
        fwG.Rules.Add(FwRule.Parse("NewApp", "v2.33|Action=Allow|Active=TRUE|Dir=Out|Name=Some App|"));
        fwG.Journal.TunnelAddresses = new List<string> { "172.19.0.1" };
        T.Ok(Screens.Build(Fake.Snap(), fwG, new Settings()).Look == Look.Good, "с общим правилом чужие разрешения не считаются нарушением");
        var sAddr = Fake.Snap(); sAddr.Adapters[1].Addresses = new List<string> { "172.19.0.5" };
        T.Ok(Screens.Build(sAddr, fwG, new Settings()).Detail.Contains("пересоздал"), "сменился адрес туннеля → просим обновить правила");
        var fwGOff = Fake.Fw(armed: true); fwGOff.Rules.Add(FwRule.Parse("Happ-KillSwitch-guard-1", "v2.33|Action=Block|Active=FALSE|Dir=Out|Name=g|EmbedCtxt=Happ-KillSwitch|"));
        T.Ok(Screens.Build(Fake.Snap(), fwGOff, new Settings()).Title == "Защита нарушена", "выключенное общее правило замечено");
        var jr = Json.ReadJournal("{\"tunnelAddrs\":[\"172.19.0.1\"]}");
        T.Ok(jr.TunnelAddresses.Count == 1, "адреса туннеля сохраняются в журнале");

        T.Group("Три состояния: подключён → потерян → восстановлен");
        var states = new[] { Fake.Snap(), Fake.Snap(tunUp: false, peers: 0), Fake.Snap() }
            .Select(s => Screens.Build(s, Fake.Fw(armed: true), new Settings())).ToList();
        T.Ok(states[0].Look == Look.Good && states[0].Title == "Защищено" && states[0].Facts.Any(x => x[0] == "Туннель" && x[1] == "работает"), "VPN подключён → ЗАЩИЩЕНО");
        T.Ok(states[1].Look == Look.Bad && states[1].Title == "VPN отключился" && states[1].Detail.Contains("Интернет перекрыт") && states[1].Facts.Any(x => x[0] == "Туннель" && x[1] == "нет связи" && x[2] == "warn"), "туннель потерян → интернет закрыт");
        T.Ok(states[2].Look == Look.Good, "туннель восстановлен → снова ЗАЩИЩЕНО");
        T.Ok(states.All(x => x.Armed && x.Action == "off"), "защита всё время включена, кнопка — выключить");
        foreach (var pk in new[] { P(Fake.Nic, "93.184.216.34", 443), P(Fake.Nic, "2001:db8::1", 443), P(Fake.Nic, "192.0.2.53", 53, "udp") })
            T.Ok(!Logic.Allows(pol, pk), "во время обрыва не уходит: " + pk.Remote + ":" + pk.Port + "/" + pk.Protocol);
        T.Ok(Logic.Allows(pol, P(Fake.Nic, Fake.Server.Address, 443, prog: Fake.Xray)), "во время обрыва ядро может восстановить туннель");

        T.Group("Старые Kill Switch");
        T.Ok(Logic.IsOldGroup("Kernel-Happ-Strict-KillSwitch-v1") && Logic.IsOldGroup("Kernel Happ KillSwitch Prepared")
             && Logic.IsOldGroup("Kernel-Happ-Portable-v1") && Logic.IsOldGroup("Happ-KillSwitch-v3"), "старые группы распознаются");
        T.Ok(!Logic.IsOldGroup(Logic.Group) && !Logic.IsOldGroup("Core Networking") && !Logic.IsOldGroup(""), "свои и системные — нет");
        v = Screens.Build(Fake.Snap(), Fake.Fw(oldActive: true), new Settings());
        T.Ok(v.Title == "Работает старый Kill Switch" && v.CanOn && v.CanOff && v.Action == "on", "старый виден, можно включить поверх и снять");
        T.Ok(v.Old.Count == 2 && v.Detail.Contains("Связь не прерывается") && v.Facts.Any(x => x[0] == "Старые версии"), "в окне сказано, что старый будет снят без разрыва");
        var fwOldOnly = Fake.Fw(); fwOldOnly.OldWfp.Add("wfp");
        T.Ok(Logic.OldActive(fwOldOnly), "старые WFP-фильтры тоже считаются");

        T.Group("Нарушения защиты");
        var fwLeak = Fake.Fw(armed: true);
        fwLeak.Rules.Add(FwRule.Parse("NewApp", "v2.33|Action=Allow|Active=TRUE|Dir=Out|Name=Some App|"));
        v = Screens.Build(Fake.Snap(), fwLeak, new Settings());
        T.Ok(v.Title == "Защита нарушена" && v.Detail.Contains("Some App") && v.Action == "on", "новое разрешающее правило замечено");
        var fwProf = Fake.Fw(armed: true); fwProf.Block["Public"] = false;
        T.Ok(Screens.Build(Fake.Snap(), fwProf, new Settings()).Detail.Contains("Public"), "снятая блокировка профиля замечена");
        var sGuid = Fake.Snap(); sGuid.Adapters[1].Guid = "{99999999-0000-0000-0000-000000000000}";
        T.Ok(Screens.Build(sGuid, Fake.Fw(armed: true), new Settings()).Detail.Contains("пересоздал"), "новый GUID адаптера замечен");
        var fwNoJ = Fake.Fw(armed: true); fwNoJ.Journal = null;
        T.Ok(Screens.Build(Fake.Snap(), fwNoJ, new Settings()).Look == Look.Warn, "правила без журнала → предупреждение");
        var fwGpo = Fake.Fw(); fwGpo.ManagedRules = 3;
        v = Screens.Build(Fake.Snap(), fwGpo, new Settings());
        T.Ok(!v.CanOn && v.Title == "Нельзя включить", "групповая политика → не включаем");

        T.Group("Форматы Windows и журналы");
        var fr = FwRule.Parse("X", "v2.33|Action=Allow|Active=TRUE|Dir=Out|IF={abc}|Name=n|EmbedCtxt=G|");
        T.Ok(fr.OutboundAllow && fr.Group == "G" && fr.Interfaces[0] == "{ABC}", "строка правила из реестра разбирается");
        var xml = "<Objs Version=\"1.1.0.1\" xmlns=\"http://schemas.microsoft.com/powershell/2004/04\"><Obj RefId=\"0\"><LST><S>CoreNet-DHCP-Out</S><S>Rule_x0020_A</S></LST></Obj></Objs>";
        var names = Logic.ParseClixmlStrings(xml);
        T.Ok(names.Count == 2 && names[1] == "Rule A", "журнал Export-Clixml старой версии читается");
        var j = Json.ReadJournal("{\"rules\":\"OnlyOne\",\"outbound\":{\"Domain\":\"Allow\"},\"tunnel\":\"vpn-tun\",\"endpoints\":{\"address\":\"203.0.113.10\",\"port\":443,\"protocol\":\"tcp\"}}");
        T.Ok(j.Rules.Count == 1 && j.Endpoints.Count == 1 && j.Tunnel == "vpn-tun" && j.Outbound["Domain"] == "Allow", "журнал с «развёрнутыми» массивами PowerShell");
        var set = Json.ReadSettings(Json.WriteSettings(new Settings { Servers = { Fake.Server } }));
        T.Ok(set.Servers.Count == 1 && set.Servers[0].Equals(Fake.Server) && set.Client == "Happ", "настройки сохраняются и читаются");
        string payload = Json.Payload("on", pol, new List<string> { "CoreNet-DHCP-Out" });
        T.Ok(payload.Contains("\"tunnel\":\"vpn-tun\"") && payload.Contains("server0-0") && payload.Contains("CoreNet-DHCP-Out"), "команда для Windows собрана");

        if (ps1 != null) {
            T.Group("Скрипт применения (статически)");
            string s = File.ReadAllText(ps1);
            string on = s.Substring(s.IndexOf("if ($p.action -eq 'on')"), s.IndexOf("elseif ($p.action -eq 'off'") - s.IndexOf("if ($p.action -eq 'on')"));
            int iNew = on.IndexOf("New-NetFirewallRule @a"), iGuard = on.IndexOf("Action = 'Block'"), iJ = on.IndexOf("Save-Journal $j"),
                iBlock = on.IndexOf("-DefaultOutboundAction Block"), iOld = on.IndexOf("Remove-NetFirewallRule @st -Name $old");
            T.Ok(iNew > 0 && iNew < iGuard && iGuard < iJ && iJ < iBlock && iBlock < iOld,
                 "порядок: свои правила → общий блок → журнал → блок по умолчанию → снятие старых");
            T.Ok(!s.Contains("Disable-NetFirewallRule") && !s.Contains("Get-NetFirewallRule @st"), "чужие правила не выключаются и не перечитываются (быстро, без лагов)");
            T.Ok(on.Contains("catch") && on.Contains("ROLLBACK|"), "при ошибке откат к состоянию до нажатия");
            T.Ok(s.Contains("FromBase64String('__ARGS__')") && !s.Contains("Invoke-Expression"), "аргументы только данными, без eval");
            string win = File.ReadAllText(Path.Combine(Path.GetDirectoryName(ps1), "WinSystem.cs"));
            T.Ok(win.Contains("RedirectStandardInput = true") && win.Contains("Unicode.GetBytes(Boot)") && !win.Contains("Unicode.GetBytes(script)"), "скрипт идёт через stdin: нет ошибки «слишком длинное имя» при сотнях правил");
            string ui = File.ReadAllText(Path.Combine(Path.GetDirectoryName(ps1), "Ui.cs"));
            int run = ui.IndexOf("void Run(string action"), take = ui.IndexOf("var policy = view.Policy", run), busyAt = ui.IndexOf("SetBusy(busyText)", run);
            T.Ok(run > 0 && take > run && busyAt > take, "кнопка берёт план до экрана «Включаю…» (нет ошибки «Нечего включать»)");
            string app = File.ReadAllText(Path.Combine(Path.GetDirectoryName(ps1), "..", "unix", "App.cs"));
            run = app.IndexOf("void Run(string action"); take = app.IndexOf("var policy = face.View.Policy", run); busyAt = app.IndexOf("face.SetBusy(text)", run);
            T.Ok(run > 0 && take > run && busyAt > take, "то же в версии для Linux/macOS");
            T.Ok(!s.Contains("Disable-NetAdapter") && !s.Contains("Restart-") && !s.Contains("Set-DnsClient"), "адаптеры, DNS и службы не трогаются");
        }
        return T.Done();
    }
}
