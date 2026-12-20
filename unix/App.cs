// Linux / macOS window (Avalonia), drawn exactly like the Windows one:
// near-black, thin circle with a dot grid, heavy "ON." / "OFF.", facts, one square button.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using Avalonia.Styling;
using Avalonia.Themes.Fluent;
using Avalonia.Threading;

namespace HappKs {

public static class Pal {
    public static readonly Color Bg = Color.FromRgb(11, 11, 13), Ring = Color.FromRgb(40, 40, 46), Line = Color.FromRgb(28, 28, 32),
        White = Colors.White, HoverWhite = Color.FromRgb(220, 220, 224), Grey = Color.FromRgb(128, 128, 136),
        Dim = Color.FromRgb(70, 70, 78), Card = Color.FromRgb(19, 19, 22), Soft = Color.FromRgb(190, 190, 198), Red = Color.FromRgb(255, 59, 59), Blink = Color.FromRgb(110, 110, 118);
    public const int FactsTop = 398, RowH = 30;
    static readonly Dictionary<Color, IBrush> brushes = new Dictionary<Color, IBrush>();
    public static IBrush B(Color c) { IBrush b; if (!brushes.TryGetValue(c, out b)) brushes[c] = b = new ImmutableSolidColorBrush(c); return b; }
    public static readonly FontFamily Sans = new FontFamily("fonts:Inter#Inter"),
        Mono = new FontFamily("Menlo, SF Mono, DejaVu Sans Mono, Liberation Mono, Noto Sans Mono, monospace");
}

public sealed class KsApp : Application {
    public static IBackend Backend;
    public static Func<MainWindow, Task> AfterShow;     // preview hook
    public override void Initialize() { Styles.Add(new FluentTheme()); RequestedThemeVariant = ThemeVariant.Dark; }
    public override void OnFrameworkInitializationCompleted() {
        var d = ApplicationLifetime as IClassicDesktopStyleApplicationLifetime;
        if (d != null) { var w = new MainWindow(Backend, AfterShow == null); d.MainWindow = w; if (AfterShow != null) w.Opened += async (s, e) => await AfterShow(w); }
        base.OnFrameworkInitializationCompleted();
    }
}

public sealed class MainWindow : Window {
    readonly IBackend backend;
    readonly Face face = new Face();
    readonly ComboBox picker = new ComboBox();
    readonly DispatcherTimer poll = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
    Settings cfg;

    public MainWindow(IBackend backend, bool autoload) {
        this.backend = backend;
        Title = "Kill Switch"; Width = 400; Height = 640; CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Background = Pal.B(Pal.Bg);
        try {
            var res = typeof(MainWindow).Assembly.GetManifestResourceStream("icon.png");
            if (res != null) using (res) Icon = new WindowIcon(res);
        } catch (Exception) { }
        picker.IsVisible = false; picker.HorizontalAlignment = HorizontalAlignment.Left; picker.VerticalAlignment = VerticalAlignment.Top;
        picker.Width = 400 - 56; picker.FontFamily = Pal.Mono; picker.FontSize = 13;
        picker.Background = Pal.B(Pal.Line); picker.BorderBrush = Pal.B(Pal.Ring); picker.CornerRadius = new CornerRadius(0);
        picker.SelectionChanged += (s, e) => PickServer();
        Content = new Panel { Children = { face, picker } };
        face.Clicked += OnClick;
        face.InfoChanged += on => picker.IsVisible = !on && !face.Busy && face.View.NeedsPick;
        poll.Tick += (s, e) => { if (!face.Busy && !face.ShowInfo && !picker.IsDropDownOpen && face.View.Action != "retry") Reload(true); };   // an error stays until it is read
        KeyDown += (s, e) => { if (e.Key == Key.F5) Reload(false); };
        if (autoload) Opened += (s, e) => { Reload(false); poll.Start(); CheckUpdate(); };
    }

    void CheckUpdate() {
        Task.Run(() => UnixUpdates.LatestTag()).ContinueWith(t => {
            if (t.IsFaulted || !Updates.Newer(AppInfo.Version, t.Result)) return;   // offline or up to date: no banner
            Dispatcher.UIThread.Post(() => { face.UpdateTag = t.Result; face.InvalidateVisual(); });
        });
    }

    void Reload(bool quiet) {
        if (!quiet) { face.SetBusy(L.T("checking")); picker.IsVisible = false; }
        Task.Run(() => {
            if (cfg == null) cfg = backend.LoadSettings();
            Snapshot s; Firewall fw; backend.Read(cfg, out s, out fw);
            return HappKs.Screens.Build(s, fw, cfg);
        }).ContinueWith(t => Dispatcher.UIThread.Post(() => {
            if (t.IsFaulted) Show(HappKs.Screens.Error(t.Exception.Flatten().InnerExceptions.First().Message));
            else if (!quiet || !face.Busy) Show(t.Result);
        }));
    }

    void Run(string action, string text) {
        var policy = face.View.Policy;   // before SetBusy: it replaces the view with a busy screen
        face.SetBusy(text); picker.IsVisible = false;
        Task.Run(() => backend.Apply(action, policy)).ContinueWith(t => Dispatcher.UIThread.Post(() => {
            if (t.IsFaulted) Show(HappKs.Screens.Error(t.Exception.Flatten().InnerExceptions.First().Message)); else Reload(false);
        }));
    }

    bool filling;
    void PickServer() {
        var v = face.View;
        if (filling || face.Busy || cfg == null || picker.SelectedIndex < 0 || picker.SelectedIndex >= v.Candidates.Count || picker.SelectedIndex == v.Chosen) return;
        cfg.Servers = new List<Endpoint> { v.Candidates[picker.SelectedIndex] };
        try { backend.SaveSettings(cfg); } catch (Exception) { }
        Reload(false);
    }

    public void Show(View v) {
        face.Show(v);
        if (v.NeedsPick) {
            filling = true;
            picker.Margin = new Thickness(28, Pal.FactsTop + v.Facts.Count * Pal.RowH + 12, 0, 0);
            picker.ItemsSource = Enumerable.Range(0, v.Candidates.Count).Select(v.Item).ToList();
            picker.SelectedIndex = v.Chosen;
            filling = false;
        }
        picker.IsVisible = v.NeedsPick && !face.ShowInfo;
    }

    public void PreviewUpdate(string tag) { face.UpdateTag = tag; face.InvalidateVisual(); }
    public void Preview(bool info) { face.ShowInfo = info; picker.IsVisible = !info && face.View.NeedsPick; face.InvalidateVisual(); }

    void ChooseLanguage() {
        var menu = new ContextMenu { Background = Pal.B(Pal.Card), BorderBrush = Pal.B(Pal.Ring), CornerRadius = new CornerRadius(0) };
        var items = new List<MenuItem>();
        for (int i = 0; i < L.Codes.Length; i++) {
            string code = L.Codes[i];
            var it = new MenuItem { Header = (code == L.Lang ? "■  " : "    ") + L.Names[i], FontFamily = Pal.Sans, FontSize = 13, Foreground = Pal.B(Pal.White) };
            it.Click += (s, e) => {
                L.Lang = code;
                if (cfg != null) { cfg.Lang = code; try { backend.SaveSettings(cfg); } catch (Exception) { } }
                Reload(false);
            };
            items.Add(it);
        }
        menu.ItemsSource = items;
        menu.Open(face);
    }

    async void OnClick(string what) {
        var v = face.View;
        if (what == "button") {
            if (v.Action == "off") { if (await Ask(HappKs.Screens.AskOff)) Run("off", L.T("turning_off")); }
            else if (v.Action == "retry") Reload(false);
            else if (v.Action == "on" && v.CanOn) Run("on", L.T(v.Armed ? "updating" : "turning_on"));
        } else if (what == "link") {
            if (v.Armed) { if (await Ask(HappKs.Screens.AskOff)) Run("off", L.T("turning_off")); }
            else if (await Ask(HappKs.Screens.AskPanic)) Run("panic", L.T("restoring"));
        } else if (what == "lang") ChooseLanguage();
        else if (what == "update") UnixUpdates.OpenPage();
    }

    Task<bool> Ask(string text) {
        var dlg = new Window {
            Title = "Kill Switch", Width = 360, SizeToContent = SizeToContent.Height, CanResize = false,
            WindowStartupLocation = WindowStartupLocation.CenterOwner, Background = Pal.B(Pal.Bg), ShowInTaskbar = false };
        Button ok = Btn(L.T("ok"), true), cancel = Btn(L.T("cancel"), false);
        ok.Click += (s, e) => dlg.Close(true); cancel.Click += (s, e) => dlg.Close(false);
        dlg.Content = new StackPanel {
            Margin = new Thickness(24), Spacing = 20,
            Children = {
                new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, Foreground = Pal.B(Pal.White), FontFamily = Pal.Sans, FontSize = 14, LineHeight = 20 },
                new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, HorizontalAlignment = HorizontalAlignment.Right, Children = { cancel, ok } } } };
        return dlg.ShowDialog<bool>(this);
    }

    static Button Btn(string text, bool solid) {
        return new Button {
            Content = text.ToUpperInvariant(), MinWidth = 96, Height = 36, CornerRadius = new CornerRadius(0),
            HorizontalContentAlignment = HorizontalAlignment.Center, VerticalContentAlignment = VerticalAlignment.Center,
            FontFamily = Pal.Sans, FontWeight = FontWeight.Black, FontSize = 13,
            Background = Pal.B(solid ? Pal.White : Pal.Bg), Foreground = Pal.B(solid ? Pal.Bg : Pal.White),
            BorderBrush = Pal.B(Pal.Ring), BorderThickness = new Thickness(solid ? 0 : 1.5) };
    }
}

/// Everything except the server list is drawn by hand.
public sealed class Face : Control {
    const double W = 400, H = 640, Pad = 28, Cx = 200, Cy = 168, R = 116;
    public View View = new View { Look = Look.Busy, Title = L.T("checking") };
    public bool ShowInfo;
    public event Action<bool> InfoChanged;
    readonly Rect infoRect = new Rect(W - Pad - 18, 19, 18, 18);
    Rect langRect, updRect; bool hoverLang, hoverUpd;
    public string UpdateTag;                    // newer release on GitHub, shown as a banner
    public bool Busy = true;
    public event Action<string> Clicked;
    readonly DispatcherTimer anim = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(33) };
    int tick; bool hoverBtn, hoverLink; string lastWord = "OFF";
    Rect btnRect = new Rect(Pad, H - 100, W - 2 * Pad, 48), linkRect;
    static readonly Typeface Heavy = new Typeface(Pal.Sans, FontStyle.Normal, FontWeight.Black),
        Semi = new Typeface(Pal.Sans, FontStyle.Normal, FontWeight.SemiBold), Body = new Typeface(Pal.Sans), MonoT = new Typeface(Pal.Mono);
    static readonly IPen RingPen = new ImmutablePen(Pal.Ring.ToUInt32(), 1.6), LinePen = new ImmutablePen(Pal.Line.ToUInt32(), 1);

    public Face() {
        ClipToBounds = true; Focusable = true;
        anim.Tick += (s, e) => { tick++; InvalidateVisual(); };
        anim.Start();
    }

    public void SetBusy(string text) { Busy = true; View = new View { Look = Look.Busy, Title = text, Facts = View.Facts }; anim.Start(); InvalidateVisual(); }
    public void Show(View v) { Busy = false; anim.Stop(); View = v; InvalidateVisual(); }

    protected override Size MeasureOverride(Size s) { return new Size(W, H); }

    protected override void OnPointerMoved(PointerEventArgs e) {
        var p = e.GetPosition(this);
        SetInfo(infoRect.Inflate(6).Contains(p) || (ShowInfo && InfoCard().Contains(p)));
        bool b = !ShowInfo && !Busy && View.Button != null && btnRect.Contains(p);
        bool l = !ShowInfo && HappKs.Screens.Secondary(View, Busy) != null && linkRect.Contains(p);
        bool g = !ShowInfo && langRect.Contains(p);
        bool u = !ShowInfo && UpdateTag != null && updRect.Contains(p);
        if (b != hoverBtn || l != hoverLink || g != hoverLang || u != hoverUpd) { hoverBtn = b; hoverLink = l; hoverLang = g; hoverUpd = u; InvalidateVisual(); }
        Cursor = b || l || g || u ? new Cursor(StandardCursorType.Hand) : Cursor.Default;
    }
    protected override void OnPointerExited(PointerEventArgs e) { hoverBtn = hoverLink = hoverLang = hoverUpd = false; SetInfo(false); InvalidateVisual(); }
    void SetInfo(bool on) {
        if (on == ShowInfo) return;
        ShowInfo = on; InvalidateVisual();
        if (InfoChanged != null) InfoChanged(on);
    }
    protected override void OnPointerReleased(PointerReleasedEventArgs e) {
        if (Clicked == null) return;
        var p = e.GetPosition(this);
        if (!ShowInfo && UpdateTag != null && updRect.Contains(p)) { Clicked("update"); return; }
        if (!ShowInfo && langRect.Contains(p)) { Clicked("lang"); return; }
        if (Busy || ShowInfo) return;
        if (View.Button != null && btnRect.Contains(p)) Clicked("button");
        else if (HappKs.Screens.Secondary(View, Busy) != null && linkRect.Contains(p)) Clicked("link");
    }

    static FormattedText T(string s, Typeface f, double px, Color c) {
        return new FormattedText(s ?? "", CultureInfo.CurrentCulture, FlowDirection.LeftToRight, f, px, Pal.B(c));
    }
    static void At(DrawingContext g, FormattedText t, Rect r, TextAlignment h, bool vCenter = true) {
        t.MaxTextWidth = r.Width; t.Trimming = TextTrimming.CharacterEllipsis; t.TextAlignment = h;
        if (!vCenter) t.MaxTextHeight = r.Height;
        g.DrawText(t, new Point(r.X, vCenter ? r.Y + (r.Height - t.Height) / 2 : r.Y));
    }

    public override void Render(DrawingContext g) {
        g.FillRectangle(Pal.B(Pal.Bg), new Rect(0, 0, Bounds.Width, Bounds.Height));

        var code = T(L.Lang.ToUpperInvariant(), Heavy, 11, hoverLang ? Pal.White : Pal.Grey);
        langRect = new Rect(infoRect.X - 14 - code.Width, 18, code.Width + 4, 20);
        // "KILL SWITCH", or a white banner in its place when a new version is out
        if (UpdateTag == null) { updRect = default(Rect); At(g, T("KILL SWITCH", Heavy, 11, Pal.Grey), new Rect(Pad, 22, 200, 16), TextAlignment.Left); }
        else {
            string up = L.T("upd_banner", Updates.Pretty(UpdateTag)) + "  →";
            double room = langRect.X - 12 - Pad - 22, upx = 12.5;
            var ut = T(up, Semi, upx, Pal.Bg);
            if (ut.Width > room) ut = T(up, Semi, upx * room / ut.Width, Pal.Bg);
            updRect = new Rect(Pad - 6, 15, Math.Ceiling(ut.Width) + 22, 26);
            g.FillRectangle(Pal.B(hoverUpd ? Pal.HoverWhite : Pal.White), updRect);
            g.FillRectangle(Pal.B(Pal.Bg), new Rect(updRect.X + 9, updRect.Y + 11, 4, 4));   // the logo's square dot
            g.DrawText(ut, new Point(updRect.X + 18, updRect.Y + (updRect.Height - ut.Height) / 2));
        }
        At(g, code, langRect, TextAlignment.Right);
        var ic = ShowInfo ? Pal.White : Pal.Grey;
        g.DrawEllipse(null, new Pen(Pal.B(ic), 1.4), infoRect.Center, 9, 9);
        At(g, T("i", new Typeface(new FontFamily("Georgia, DejaVu Serif, serif"), FontStyle.Italic, FontWeight.Bold), 11.5, ic), infoRect, TextAlignment.Center);

        // dot grid fading to the rim, thin ring
        for (double y = Cy - R + 6.5; y < Cy + R; y += 13)
            for (double x = Cx - R + 6.5; x < Cx + R; x += 13) {
                double d = Math.Sqrt((x - Cx) * (x - Cx) + (y - Cy) * (y - Cy)) / R;
                if (d > 0.92) continue;
                g.DrawEllipse(Pal.B(Color.FromArgb((byte)(46 * (1 - d * d)), 255, 255, 255)), null, new Point(x, y), 0.9, 0.9);
            }
        g.DrawEllipse(null, RingPen, new Point(Cx, Cy), R, R);
        if (Busy) {
            double a0 = (tick * 9 % 360) * Math.PI / 180, a1 = a0 + 50 * Math.PI / 180;
            var geo = new StreamGeometry();
            using (var c = geo.Open()) {
                c.BeginFigure(new Point(Cx + R * Math.Cos(a0), Cy + R * Math.Sin(a0)), false);
                c.ArcTo(new Point(Cx + R * Math.Cos(a1), Cy + R * Math.Sin(a1)), new Size(R, R), 0, false, SweepDirection.Clockwise);
            }
            g.DrawGeometry(null, new Pen(Pal.B(Pal.White), 1.6), geo);
        }

        // big word + rectangular full stop
        string word = Busy ? lastWord : (lastWord = HappKs.Screens.Word(View));
        const double px = 78;
        var wt = T(word, Heavy, px, Busy ? Pal.Dim : Pal.White);
        double dotW = 0.27 * px, dotH = 0.155 * px, gap = 0.06 * px;
        double x0 = Cx - (wt.Width + gap + dotW) / 2, top = Cy - wt.Height / 2;
        g.DrawText(wt, new Point(x0, top));
        var dot = new Rect(x0 + wt.Width + gap, top + wt.Baseline - dotH, dotW, dotH);
        if (Busy) g.FillRectangle(Pal.B(tick / 8 % 2 == 0 ? Pal.Dim : Pal.Blink), dot);
        else if (View.Look == Look.Good) g.FillRectangle(Pal.B(Pal.White), dot);
        else if (View.Look == Look.Bad) g.FillRectangle(Pal.B(Pal.Red), dot);
        else g.DrawRectangle(new Pen(Pal.B(View.Look == Look.Warn ? Pal.White : Pal.Grey), 2), dot.Deflate(1));

        // status
        var title = T(View.Title, Semi, 20, Pal.White);
        if (title.Width > W - 2 * Pad) title.SetFontSize(20 * (W - 2 * Pad) / title.Width);
        At(g, title, new Rect(Pad, 300, W - 2 * Pad, 30), TextAlignment.Left);
        if (!Busy && !string.IsNullOrEmpty(View.Detail)) {
            var dt = T(View.Detail, Body, 13.5, Pal.Grey); dt.LineHeight = 19;
            At(g, dt, new Rect(Pad, 334, W - 2 * Pad, 58), TextAlignment.Left, false);
        }

        // facts
        double fy = Pal.FactsTop;
        foreach (var f in View.Facts) {
            g.DrawLine(LinePen, new Point(Pad, fy), new Point(W - Pad, fy));
            At(g, T(f[0], Body, 13, Pal.Grey), new Rect(Pad, fy, 140, Pal.RowH), TextAlignment.Left);
            At(g, T(f[1], MonoT, 13, Busy ? Pal.Dim : f[2] == "warn" ? Pal.Red : Pal.White), new Rect(Pad + 110, fy, W - 2 * Pad - 110, Pal.RowH), TextAlignment.Right);
            fy += Pal.RowH;
        }
        if (View.Facts.Count > 0) g.DrawLine(LinePen, new Point(Pad, fy), new Point(W - Pad, fy));

        // button
        if (!Busy && View.Button != null) {
            bool solid = View.Action != "off";
            if (solid) g.FillRectangle(Pal.B(hoverBtn ? Pal.HoverWhite : Pal.White), btnRect);
            else {
                if (hoverBtn) g.FillRectangle(Pal.B(Pal.Line), btnRect);
                g.DrawRectangle(new Pen(Pal.B(hoverBtn ? Pal.Grey : Pal.Ring), 1.5), btnRect.Deflate(0.75));
            }
            At(g, T(View.Button.ToUpperInvariant(), Heavy, 14, solid ? Pal.Bg : Pal.White), btnRect, TextAlignment.Center);
        }

        string link = HappKs.Screens.Secondary(View, Busy);
        if (link != null) {
            var lt = T(link, Body, 13, hoverLink ? Pal.White : Pal.Grey);
            if (hoverLink) lt.SetTextDecorations(TextDecorations.Underline);
            linkRect = new Rect(Pad, H - 40, Math.Min(lt.Width, W - 2 * Pad), lt.Height);
            At(g, lt, linkRect, TextAlignment.Left);
        } else linkRect = default(Rect);

        if (ShowInfo) {
            var r = InfoCard();
            g.FillRectangle(Pal.B(Pal.Card), r);
            g.DrawRectangle(new Pen(Pal.B(Pal.Ring), 1), r.Deflate(0.5));
            At(g, T(L.T("info_title"), Semi, 15, Pal.White), new Rect(r.X + 16, r.Y + 14, r.Width - 32, 24), TextAlignment.Left);
            InfoText(g, r.X + 16, r.Y + 46);
        }
    }

    // Each paragraph: a short white heading, then grey plain text. g == null only measures.
    double InfoText(DrawingContext g, double x, double y) {
        double w = W - 2 * Pad - 32, y0 = y;
        foreach (var p in HappKs.Screens.InfoParagraphs()) {
            if (p[0].Length > 0) {
                var h = T(p[0], Semi, 13, Pal.White); h.MaxTextWidth = w;
                if (g != null) g.DrawText(h, new Point(x, y));
                y += h.Height + 3;
            }
            var t = T(p[1], Body, 12.5, Pal.Soft); t.MaxTextWidth = w; t.LineHeight = 17;
            if (g != null) g.DrawText(t, new Point(x, y));
            y += t.Height + 12;
        }
        return y - y0 - 12;
    }
    Rect InfoCard() { return new Rect(Pad - 10, 46, W - 2 * Pad + 20, InfoText(null, 0, 0) + 66); }
}
}
