using System;
using System.Threading;
using System.Windows.Forms;

namespace HappKs {
static class Program {
    [STAThread]
    static int Main() {
        bool first;
        using (var one = new Mutex(true, @"Local\HappKillSwitchWindow", out first)) {
            if (!first) return 0;                       // already open
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            var backend = new WinSystem();
            L.Lang = backend.LoadSettings().Lang ?? System.Globalization.CultureInfo.CurrentUICulture.Name;
            Application.Run(new MainForm(backend, true));
            return 0;                                   // window closed = process gone
        }
    }
}
}
