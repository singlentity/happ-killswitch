// Read-only diagnostics: calls WinSystem.Read() and prints where it fails.
// Never calls Apply(). Prints no server addresses.
using System;
using HappKs;

static class Diag {
    static int Main() {
        try {
            if (Environment.GetCommandLineArgs().Length > 1 && Environment.GetCommandLineArgs()[1] == "update") {
                string tag = WinUpdates.LatestTag();
                Console.WriteLine("latest=" + tag + " newerThan4.0.0=" + Updates.Newer("4.0.0", tag) + " newerThanThis=" + Updates.Newer(AppInfo.Version, tag));
                return 0;
            }
            var b = new WinSystem(); Snapshot s; Firewall fw;
            b.Read(b.LoadSettings(), out s, out fw);
            Console.WriteLine("read ok: adapters=" + s.Adapters.Count + " bestV4=" + s.BestV4 + " client=" + s.ClientRunning
                + " cores=" + s.CorePrograms.Count + " peers=" + s.Peers.Count + " rules=" + fw.Rules.Count + " oldWfp=" + fw.OldWfp.Count);
            var v = Screens.Build(s, fw, b.LoadSettings());
            Console.WriteLine("view: " + v.Title + " | " + v.Detail);
            foreach (var f in v.Facts) Console.WriteLine("  " + f[0] + ": " + (f[0] == "Сервер" ? "(скрыто)" : f[1]));
            var sw0 = System.Diagnostics.Stopwatch.StartNew(); var oj = OldJournals.Collect();
            Console.WriteLine("old journals: " + oj.Count + " in " + sw0.ElapsedMilliseconds + " ms");
            if (v.Policy == null) { Console.WriteLine("no policy"); return 0; }
            var names = new System.Collections.Generic.HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var n in System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces()) names.Add(n.Name);
            foreach (var r in v.Policy.Rules)
                Console.WriteLine("  rule " + r.Id + " iface=" + (r.Interface ?? "-") + (r.Interface != null && !names.Contains(r.Interface) ? " (NO SUCH IFACE)" : "")
                    + " prog=" + (r.Program ?? "-") + (r.Program != null && !System.IO.File.Exists(r.Program) ? " (NO FILE)" : "")
                    + " remote=" + (r.Remote == null ? "-" : "set") + " proto=" + (r.Protocol ?? "-") + " port=" + r.Port + " lport=" + r.LocalPort);
            v.Policy.TunnelAddresses = s.ByName(v.Policy.Tunnel ?? "") == null ? new System.Collections.Generic.List<string>() : s.ByName(v.Policy.Tunnel).Addresses;
            System.Collections.Generic.List<string> gl, gr; Logic.Guard(v.Policy, out gl, out gr);
            Console.WriteLine("guard local (blocked): " + (gl == null ? "any" : string.Join(", ", gl)));
            Console.WriteLine("guard remote ranges: " + gr.Count);
            var imported = OldJournals.Collect();
            var payload = Json.Payload("on", v.Policy, imported);
            Console.WriteLine("imported=" + imported.Count + " payload chars=" + payload.Length);
            return 0;
        } catch (Exception e) { Console.WriteLine(e.ToString()); return 1; }
    }
}
