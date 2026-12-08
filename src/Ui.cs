// Windows window in the kernel style: near-black, thin circle with a dot grid,
// heavy white word with a rectangular full stop ("ON." / "OFF."), facts, one button.
// Top right: language and an "i" that explains everything on hover.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace HappKs {

public sealed class MainForm : Form {
    const int W = 400, H = 640, Pad = 28, Cx = 200, Cy = 168, R = 116;

    readonly IBackend backend;
    Settings cfg;
    View view = new View { Look = Look.Busy, Title = L.T("checking") };
    bool busy = true, hoverBtn, hoverLink, hoverLang, hoverUpd;
    public string UpdateTag;                    // newer release on GitHub, shown as a banner
    Rectangle updRect;
    public bool ShowInfo;                       // the help card is open (hover on "i")
    int tick;
    readonly Timer anim = new Timer { Interval = 33 }, poll = new Timer { Interval = 3000 };
    readonly ComboBox picker = new ComboBox();
    readonly ContextMenuStrip langMenu = new ContextMenuStrip();
    Font fBadge, fLabel, fWord, fTitle, fBody, fRowL, fRowV, fBtn, fLink, fInfoT, fInfoH, fInfo;
    readonly Rectangle btnRect = new Rectangle(Pad, H - 100, W - 2 * Pad, 48);
    readonly Rectangle infoRect = new Rectangle(W - Pad - 18, 19, 18, 18);
    Rectangle linkRect, langRect;
    Bitmap grid; string lastWord = "OFF", fontLang;
    float k = 1f;
    bool filling;

    public MainForm(IBackend backend, bool autoload) {
        this.backend = backend;
        Text = "Kill Switch";
        FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Style.Bg; DoubleBuffered = true; KeyPreview = true;
        try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        k = DeviceDpi / 96f;
        ClientSize = new Size((int)(W * k), (int)(H * k));
        MakeFonts();

        picker.DropDownStyle = ComboBoxStyle.DropDownList; picker.FlatStyle = FlatStyle.Flat;
        picker.BackColor = Style.Line; picker.ForeColor = Style.White;
        picker.Visible = false;
        picker.DrawMode = DrawMode.OwnerDrawFixed; picker.ItemHeight = (int)(22 * k);
        picker.DrawItem += (s, e) => {
            if (e.Index < 0) return;
            bool sel = (e.State & DrawItemState.Selected) != 0 && (e.State & DrawItemState.ComboBoxEdit) == 0;
            using (var b = new SolidBrush(sel ? Style.Ring : Style.Line)) e.Graphics.FillRectangle(b, e.Bounds);
            bool star = e.Index == view.Star;
            TextRenderer.DrawText(e.Graphics, (string)picker.Items[e.Index], picker.Font, e.Bounds, star || sel ? Style.White : Style.Soft,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPrefix);
        };
        picker.SelectedIndexChanged += delegate { PickServer(); };
        Controls.Add(picker);

        langMenu.ShowImageMargin = false; langMenu.ShowCheckMargin = true;
        langMenu.Renderer = new DarkMenu();
        for (int i = 0; i < L.Codes.Length; i++) {
            var code = L.Codes[i];
            var item = new ToolStripMenuItem(L.Names[i]) { Tag = code, ForeColor = Style.White };
            item.Click += delegate { SetLanguage(code); };
            langMenu.Items.Add(item);
        }

        anim.Tick += delegate { tick++; Invalidate(new Rectangle((int)((Cx - R - 4) * k), (int)((Cy - R - 4) * k), (int)((2 * R + 8) * k), (int)((2 * R + 8) * k))); };
        poll.Tick += delegate { if (!busy && !ShowInfo && !picker.DroppedDown) Reload(true); };
        MouseMove += OnMove; MouseClick += OnClick;
        MouseLeave += delegate { hoverBtn = hoverLink = hoverLang = hoverUpd = false; SetInfo(false); Invalidate(); };
        KeyDown += (s, e) => { if (e.KeyCode == Keys.F5) Reload(false); };
        if (autoload) { anim.Start(); Shown += delegate { DarkTitle(); Reload(false); poll.Start(); CheckUpdate(); }; }
    }

    void CheckUpdate() {
        Task.Run(() => WinUpdates.LatestTag()).ContinueWith(t => {
            if (t.IsFaulted || !Updates.Newer(AppInfo.Version, t.Result)) return;   // offline or up to date: no banner
            BeginInvoke(new Action(() => { UpdateTag = t.Result; Invalidate(); }));
        });
    }

    // ------------------------------------------------------------ fonts (CJK needs its own family)

    void MakeFonts() {
        fontLang = L.Lang;
        string cjk = L.Lang == "zh" ? Family("Microsoft YaHei UI", "Microsoft YaHei") : L.Lang == "ja" ? Family("Yu Gothic UI", "Meiryo UI", "Meiryo")
                   : L.Lang == "ko" ? Family("Malgun Gothic") : null;
        string heavy = Family("Gotham Black", "Montserrat Black", "Segoe UI Black", "Arial Black");
        string ui = cjk ?? Family("Segoe UI Variable Text", "Segoe UI"), semi = cjk ?? "Segoe UI Semibold";
        string mono = cjk ?? Family("Cascadia Mono", "Consolas");
        fLabel = Px(heavy, 11); fBadge = Px(semi, 12.5f, cjk != null); fWord = Px(heavy, 78); fTitle = Px(semi, 20, cjk != null);
        fBody = Px(ui, 13.5f); fRowL = Px(ui, 13); fRowV = Px(mono, 13);
        fBtn = Px(cjk ?? Family("Segoe UI Black", "Arial Black"), 14, cjk != null); fLink = Px(ui, 13);
        fInfoT = Px(semi, 16, cjk != null); fInfoH = Px(semi, 13.5f, cjk != null); fInfo = Px(ui, 13);
        picker.Font = new Font(Family("Cascadia Mono", "Consolas"), 9.5f);
    }

    static string Family(params string[] names) {
        using (var fonts = new InstalledFontCollection()) {
            var have = new HashSet<string>(fonts.Families.Select(f => f.Name), StringComparer.OrdinalIgnoreCase);
            return names.FirstOrDefault(have.Contains) ?? "Segoe UI";
        }
    }
    static Font Px(string fam, float px, bool bold = false) { return new Font(fam, px, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel); }

    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int attr, ref int val, int size);
    void DarkTitle() {
        int on = 1; try { DwmSetWindowAttribute(Handle, 20, ref on, 4); } catch (Exception) { }
        int cap = 0x000D0B0B; try { DwmSetWindowAttribute(Handle, 35, ref cap, 4); } catch (Exception) { }   // caption = background
    }

    // ------------------------------------------------------------ data

    void Reload(bool quiet) {
        if (!quiet) SetBusy(L.T("checking"));
        Task.Run(() => {
            if (cfg == null) cfg = backend.LoadSettings();
            Snapshot s; Firewall fw; backend.Read(cfg, out s, out fw);
            return Screens.Build(s, fw, cfg);
        }).ContinueWith(t => BeginInvoke(new Action(() => {
            if (t.IsFaulted) Fail("read", t.Exception);
            else if (!quiet || !busy) Show(t.Result);
        })));
    }

    void Run(string action, string busyText) {
        var policy = view.Policy;   // before SetBusy: it replaces the view with a busy screen
        SetBusy(busyText);
        Task.Run(() => backend.Apply(action, policy)).ContinueWith(t => BeginInvoke(new Action(() => {
            if (t.IsFaulted) Fail(action, t.Exception); else Reload(false);
        })));
    }

    void Fail(string what, AggregateException e) {
        var inner = e.Flatten().InnerExceptions.First();
        ErrorLog.Write(what + ": " + inner);
        Show(Screens.Error(inner.Message));
    }

    void PickServer() {
        if (filling || busy || cfg == null || picker.SelectedIndex < 0 || picker.SelectedIndex >= view.Candidates.Count) return;
        if (picker.SelectedIndex == view.Chosen) return;
        cfg.Servers = new List<Endpoint> { view.Candidates[picker.SelectedIndex] };
        try { backend.SaveSettings(cfg); } catch (Exception) { }
        Reload(false);
    }

    void SetLanguage(string code) {
        L.Lang = code;
        if (cfg != null) { cfg.Lang = code; try { backend.SaveSettings(cfg); } catch (Exception) { } }
        MakeFonts();
        Reload(false);
    }

    void SetBusy(string text) {
        busy = true;
        view = new View { Look = Look.Busy, Title = text, Facts = view.Facts };
        picker.Visible = false; anim.Start(); Invalidate();
    }

    public void Show(View v) {
        busy = false; anim.Stop(); view = v;
        if (fontLang != L.Lang) MakeFonts();
        if (v.NeedsPick) {
            filling = true;
            picker.SetBounds((int)(Pad * k), (int)((Style.FactsTop + v.Facts.Count * Style.RowH + 12) * k), (int)((W - 2 * Pad) * k), 28);
            picker.BeginUpdate(); picker.Items.Clear();
            for (int i = 0; i < v.Candidates.Count; i++) picker.Items.Add(v.Item(i));
            picker.SelectedIndex = v.Chosen;
            picker.EndUpdate();
            filling = false;
        }
        picker.Visible = v.NeedsPick && !ShowInfo;
        Invalidate();
    }

    void SetInfo(bool on) {
        if (ShowInfo == on) return;
        ShowInfo = on;
        picker.Visible = !on && !busy && view.NeedsPick;
        Invalidate();
    }

    // ------------------------------------------------------------ input

    Point Unscale(Point p) { return new Point((int)(p.X / k), (int)(p.Y / k)); }

    void OnMove(object s, MouseEventArgs e) {
        var pt = Unscale(e.Location);
        var hot = infoRect; hot.Inflate(6, 6);
        SetInfo(hot.Contains(pt) || (ShowInfo && InfoCard().Contains(pt)));
        bool b = !ShowInfo && !busy && view.Button != null && btnRect.Contains(pt);
        bool l = !ShowInfo && Screens.Secondary(view, busy) != null && linkRect.Contains(pt);
        bool g = !ShowInfo && langRect.Contains(pt);
        bool u = !ShowInfo && UpdateTag != null && updRect.Contains(pt);
        if (b != hoverBtn || l != hoverLink || g != hoverLang || u != hoverUpd) { hoverBtn = b; hoverLink = l; hoverLang = g; hoverUpd = u; Invalidate(); }
        Cursor = b || l || g || u ? Cursors.Hand : Cursors.Default;
    }

    void OnClick(object s, MouseEventArgs e) {
        var pt = Unscale(e.Location);
        if (!ShowInfo && UpdateTag != null && updRect.Contains(pt)) { WinUpdates.OpenPage(); return; }
        if (!ShowInfo && langRect.Contains(pt)) {
            foreach (ToolStripMenuItem it in langMenu.Items) it.Checked = (string)it.Tag == L.Lang;
            langMenu.Show(this, new Point((int)((W - Pad - 120) * k), (int)(40 * k)));
            return;
        }
        if (busy || ShowInfo) return;
        if (view.Button != null && btnRect.Contains(pt)) {
            if (view.Action == "off") { if (Ask(Screens.AskOff)) Run("off", L.T("turning_off")); }
            else if (view.Action == "retry") Reload(false);
            else if (view.Action == "on" && view.CanOn) Run("on", L.T(view.Armed ? "updating" : "turning_on"));
        } else if (Screens.Secondary(view, busy) != null && linkRect.Contains(pt)) {
            if (view.Armed) { if (Ask(Screens.AskOff)) Run("off", L.T("turning_off")); }
            else if (Ask(Screens.AskPanic)) Run("panic", L.T("restoring"));
        }
    }

    bool Ask(string text) {
        return MessageBox.Show(this, text, "Kill Switch", MessageBoxButtons.OKCancel, MessageBoxIcon.None) == DialogResult.OK;
    }

    // ------------------------------------------------------------ drawing

    protected override void OnPaint(PaintEventArgs e) {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        g.Clear(Style.Bg); g.ScaleTransform(k, k);

        // language code + "i"
        string code = L.Lang.ToUpperInvariant();
        float cw = g.MeasureString(code, fLabel).Width;
        langRect = new Rectangle((int)(infoRect.X - 14 - cw), 18, (int)cw + 4, 20);

        // "KILL SWITCH", or a white banner in its place when a new version is out
        if (UpdateTag == null) { updRect = Rectangle.Empty; Txt(g, "KILL SWITCH", fLabel, new RectangleF(Pad, 20, 200, 16), Style.Grey, StringAlignment.Near); }
        else {
            string up = L.T("upd_banner", Updates.Pretty(UpdateTag)) + "  →";
            float room = langRect.X - 12 - Pad - 22;
            var f = Fit(g, up, fBadge, room);
            float tw = g.MeasureString(up, f).Width;
            updRect = new Rectangle(Pad - 6, 15, (int)Math.Ceiling(tw) + 22, 26);
            using (var b = new SolidBrush(hoverUpd ? Style.HoverWhite : Style.White)) g.FillRectangle(b, updRect);
            using (var b = new SolidBrush(Style.Bg)) g.FillRectangle(b, updRect.X + 9, updRect.Y + 11, 4, 4);   // the logo's square dot
            Txt(g, up, f, new RectangleF(updRect.X + 18, updRect.Y, updRect.Width - 18, updRect.Height), Style.Bg, StringAlignment.Near);
        }
        Txt(g, code, fLabel, langRect, hoverLang ? Style.White : Style.Grey, StringAlignment.Far);
        using (var p = new Pen(ShowInfo ? Style.White : Style.Grey, 1.4f)) g.DrawEllipse(p, infoRect);
        using (var f = new Font("Georgia", 11f, FontStyle.Bold | FontStyle.Italic, GraphicsUnit.Pixel))
            Txt(g, "i", f, new RectangleF(infoRect.X, infoRect.Y + 0.5f, infoRect.Width, infoRect.Height), ShowInfo ? Style.White : Style.Grey, StringAlignment.Center);

        // circle + dot grid, exactly like the logo
        if (grid == null) grid = DotGrid();
        g.DrawImage(grid, Cx - R, Cy - R, 2 * R, 2 * R);
        using (var p = new Pen(Style.Ring, 1.6f)) g.DrawEllipse(p, Cx - R, Cy - R, 2 * R, 2 * R);
        if (busy) using (var p = new Pen(Style.White, 1.6f)) g.DrawArc(p, Cx - R, Cy - R, 2 * R, 2 * R, tick * 9 % 360, 50);

        // big word + rectangular full stop
        string word = busy ? lastWord : (lastWord = Screens.Word(view));
        var ws = g.MeasureString(word, fWord, 1000, StringFormat.GenericTypographic);
        float dotW = 0.27f * fWord.Size, dotH = 0.155f * fWord.Size, gap = 0.06f * fWord.Size;
        float x = Cx - (ws.Width + gap + dotW) / 2f, top = Cy - ws.Height / 2f;
        using (var b = new SolidBrush(busy ? Style.Dim : Style.White))
            g.DrawString(word, fWord, b, x, top, StringFormat.GenericTypographic);
        float baseY = top + fWord.FontFamily.GetCellAscent(fWord.Style) * fWord.Size / fWord.FontFamily.GetEmHeight(fWord.Style);
        var dot = new RectangleF(x + ws.Width + gap, baseY - dotH, dotW, dotH);
        Color dc = Style.DotColor(view.Look, busy, tick);
        if (dc == Color.Empty) using (var p = new Pen(view.Look == Look.Warn ? Style.White : Style.Grey, 2f)) g.DrawRectangle(p, dot.X + 1, dot.Y + 1, dot.Width - 2, dot.Height - 2);
        else using (var b = new SolidBrush(dc)) g.FillRectangle(b, dot);

        // status text
        Txt(g, view.Title ?? "", Fit(g, view.Title ?? "", fTitle, W - 2 * Pad), new RectangleF(Pad, 300, W - 2 * Pad, 30), Style.White, StringAlignment.Near);
        if (!busy && !string.IsNullOrEmpty(view.Detail))
            Txt(g, view.Detail, fBody, new RectangleF(Pad, 332, W - 2 * Pad, 60), Style.Grey, StringAlignment.Near, StringAlignment.Near);

        // facts
        int y = Style.FactsTop;
        using (var pen = new Pen(Style.Line, 1)) {
            foreach (var f in view.Facts) {
                g.DrawLine(pen, Pad, y, W - Pad, y);
                Txt(g, f[0], fRowL, new RectangleF(Pad, y, 140, Style.RowH), Style.Grey, StringAlignment.Near);
                Color vc = busy ? Style.Dim : f[2] == "warn" ? Style.Warn : Style.White;
                Txt(g, f[1], fRowV, new RectangleF(Pad + 120, y, W - 2 * Pad - 120, Style.RowH), vc, StringAlignment.Far);
                y += Style.RowH;
            }
            if (view.Facts.Count > 0) g.DrawLine(pen, Pad, y, W - Pad, y);
        }

        // button: white slab or outline, square corners like the logo
        if (!busy && view.Button != null) {
            bool solid = view.Action != "off";
            if (solid) using (var b = new SolidBrush(hoverBtn ? Style.HoverWhite : Style.White)) g.FillRectangle(b, btnRect);
            else {
                if (hoverBtn) using (var b = new SolidBrush(Style.Line)) g.FillRectangle(b, btnRect);
                using (var p = new Pen(hoverBtn ? Style.Grey : Style.Ring, 1.5f)) g.DrawRectangle(p, btnRect);
            }
            Txt(g, view.Button.ToUpperInvariant(), Fit(g, view.Button.ToUpperInvariant(), fBtn, btnRect.Width - 24), btnRect, solid ? Style.Bg : Style.White, StringAlignment.Center);
        }

        string link = Screens.Secondary(view, busy);
        if (link != null) {
            var sz = Size.Ceiling(g.MeasureString(link, fLink));
            linkRect = new Rectangle(Pad, H - 40, Math.Min(sz.Width, W - 2 * Pad), sz.Height);
            using (var f = new Font(fLink, hoverLink ? FontStyle.Underline : FontStyle.Regular))
                Txt(g, link, f, linkRect, hoverLink ? Style.White : Style.Grey, StringAlignment.Near);
        } else linkRect = Rectangle.Empty;

        if (ShowInfo) DrawInfo(g);
    }

    // ------------------------------------------------------------ help card

    Rectangle InfoCard() {
        using (var g = CreateGraphics()) {
            g.TextRenderingHint = TextRenderingHint.AntiAlias;
            return new Rectangle(Pad - 10, 46, W - 2 * Pad + 20, (int)InfoText(g, 0, 0, false) + 64);
        }
    }

    /// Paragraphs with a white heading line each; returns the height used.
    float InfoText(Graphics g, float x, float y0, bool draw) {
        float w = W - 2 * Pad - 12, y = y0;
        using (var sf = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Near })
        using (var head = new SolidBrush(Style.White)) using (var body = new SolidBrush(Style.Soft)) {
            foreach (var p in Screens.InfoParagraphs()) {
                if (p[0].Length > 0) {
                    var hs = g.MeasureString(p[0], fInfoH, (int)w, sf);
                    if (draw) g.DrawString(p[0], fInfoH, head, new RectangleF(x, y, w, hs.Height + 2), sf);
                    y += hs.Height + 1;
                }
                var bs = g.MeasureString(p[1], fInfo, (int)w, sf);
                if (draw) g.DrawString(p[1], fInfo, body, new RectangleF(x, y, w, bs.Height + 2), sf);
                y += bs.Height + 12;
            }
        }
        return y - y0 - 12;
    }

    void DrawInfo(Graphics g) {
        var r = InfoCard();
        using (var b = new SolidBrush(Style.Card)) g.FillRectangle(b, r);
        using (var p = new Pen(Style.Ring, 1)) g.DrawRectangle(p, r);
        var hint = g.TextRenderingHint; g.TextRenderingHint = TextRenderingHint.AntiAlias;   // no grid-fit gaps inside words
        Txt(g, L.T("info_title"), fInfoT, new RectangleF(r.X + 16, r.Y + 12, r.Width - 32, 26), Style.White, StringAlignment.Near);
        InfoText(g, r.X + 16, r.Y + 46, true);
        g.TextRenderingHint = hint;
    }

    // Dots fade out towards the rim, as in the logo.
    Bitmap DotGrid() {
        int n = (int)(2 * R * k);
        var bmp = new Bitmap(n, n);
        using (var g = Graphics.FromImage(bmp)) {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float step = 13 * k, c = n / 2f;
            for (float y = step / 2; y < n; y += step)
                for (float x = step / 2; x < n; x += step) {
                    double d = Math.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / c;
                    if (d > 0.92) continue;
                    int a = (int)(46 * (1 - d * d));
                    using (var b = new SolidBrush(Color.FromArgb(a, 255, 255, 255))) g.FillEllipse(b, x - 0.9f * k, y - 0.9f * k, 1.8f * k, 1.8f * k);
                }
        }
        return bmp;
    }

    static Font Fit(Graphics g, string s, Font f, float width) {
        float w = g.MeasureString(s, f).Width;
        return w <= width ? f : new Font(f.FontFamily, f.Size * width / w, f.Style, GraphicsUnit.Pixel);
    }

    static void Txt(Graphics g, string s, Font f, RectangleF r, Color c, StringAlignment h, StringAlignment v = StringAlignment.Center) {
        using (var sf = new StringFormat { Alignment = h, LineAlignment = v, Trimming = StringTrimming.EllipsisWord })
        using (var b = new SolidBrush(c)) g.DrawString(s, f, b, r, sf);
    }
}

/// Language menu in the window colours.
sealed class DarkMenu : ToolStripProfessionalRenderer {
    public DarkMenu() : base(new DarkColors()) { }
    protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e) { e.TextColor = Style.White; base.OnRenderItemText(e); }
    protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e) {
        var r = e.ImageRectangle;
        using (var b = new SolidBrush(Style.White)) e.Graphics.FillRectangle(b, r.X + r.Width / 2 - 3, r.Y + r.Height / 2 - 3, 6, 6);
    }
    sealed class DarkColors : ProfessionalColorTable {
        public override Color ToolStripDropDownBackground { get { return Style.Card; } }
        public override Color MenuBorder { get { return Style.Ring; } }
        public override Color MenuItemBorder { get { return Style.Line; } }
        public override Color MenuItemSelected { get { return Style.Line; } }
        public override Color CheckBackground { get { return Style.Card; } }
        public override Color CheckSelectedBackground { get { return Style.Line; } }
        public override Color CheckPressedBackground { get { return Style.Line; } }
        public override Color ImageMarginGradientBegin { get { return Style.Card; } }
        public override Color ImageMarginGradientMiddle { get { return Style.Card; } }
        public override Color ImageMarginGradientEnd { get { return Style.Card; } }
    }
}

/// Palette shared with the Linux/macOS window.
public static class Style {
    public static readonly Color Bg = Color.FromArgb(11, 11, 13), Ring = Color.FromArgb(40, 40, 46), Line = Color.FromArgb(28, 28, 32),
        Card = Color.FromArgb(19, 19, 22), Soft = Color.FromArgb(190, 190, 198),
        White = Color.White, HoverWhite = Color.FromArgb(220, 220, 224), Grey = Color.FromArgb(128, 128, 136), Dim = Color.FromArgb(70, 70, 78),
        Red = Color.FromArgb(255, 59, 59), Warn = Red;
    public const int FactsTop = 398, RowH = 30;
    public static Color DotColor(Look l, bool busy, int tick) {
        if (busy) return tick / 8 % 2 == 0 ? Dim : Color.FromArgb(110, 110, 118);
        switch (l) {
            case Look.Good: return White;
            case Look.Bad: return Red;
            default: return Color.Empty;     // hollow
        }
    }
}
}
