using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;

namespace ShieldNet;

public record ThemePalette(
    string Id,
    string Name,
    bool IsDark,
    Color Bg,
    Color HeaderBg,
    Color Card,
    Color CardBorder,
    Color InputBg,
    Color InputHover,
    Color Accent,
    Color AccentSolid,
    Color Success,
    Color SuccessSolid,
    Color Danger,
    Color DangerBg,
    Color Warning,
    Color Text,
    Color TextMuted,
    Color ToggleOff,
    Color LogBg,
    Color LogText
);

public static class UiTheme
{
    public static readonly ThemePalette[] Themes =
    {
        new("graphite", "Графит (Тёмная)", true,
            Color.FromArgb(16, 17, 21), Color.FromArgb(20, 22, 27), Color.FromArgb(24, 27, 34),
            Color.FromArgb(40, 45, 58), Color.FromArgb(30, 34, 43), Color.FromArgb(38, 43, 55),
            Color.FromArgb(99, 102, 241), Color.FromArgb(79, 70, 229),
            Color.FromArgb(34, 197, 94), Color.FromArgb(22, 163, 74),
            Color.FromArgb(248, 113, 113), Color.FromArgb(46, 24, 29), Color.FromArgb(251, 191, 36),
            Color.FromArgb(245, 247, 250), Color.FromArgb(168, 177, 194), Color.FromArgb(52, 59, 74),
            Color.FromArgb(13, 15, 20), Color.FromArgb(215, 223, 235)),

        new("midnight", "Полночь (Синяя)", true,
            Color.FromArgb(11, 16, 28), Color.FromArgb(14, 20, 35), Color.FromArgb(18, 25, 43),
            Color.FromArgb(34, 48, 76), Color.FromArgb(24, 34, 58), Color.FromArgb(32, 46, 76),
            Color.FromArgb(56, 189, 248), Color.FromArgb(2, 132, 199),
            Color.FromArgb(52, 211, 153), Color.FromArgb(16, 185, 129),
            Color.FromArgb(248, 113, 113), Color.FromArgb(48, 22, 32), Color.FromArgb(251, 191, 36),
            Color.FromArgb(244, 247, 252), Color.FromArgb(166, 179, 200), Color.FromArgb(41, 56, 86),
            Color.FromArgb(8, 12, 22), Color.FromArgb(205, 226, 255)),

        new("emerald", "Изумруд (Тёмная)", true,
            Color.FromArgb(12, 19, 16), Color.FromArgb(15, 24, 20), Color.FromArgb(19, 30, 25),
            Color.FromArgb(35, 55, 46), Color.FromArgb(25, 40, 34), Color.FromArgb(32, 51, 43),
            Color.FromArgb(16, 185, 129), Color.FromArgb(5, 150, 105),
            Color.FromArgb(52, 211, 153), Color.FromArgb(16, 185, 129),
            Color.FromArgb(248, 113, 113), Color.FromArgb(46, 24, 28), Color.FromArgb(251, 191, 36),
            Color.FromArgb(240, 253, 244), Color.FromArgb(158, 184, 172), Color.FromArgb(42, 64, 55),
            Color.FromArgb(9, 15, 13), Color.FromArgb(200, 247, 218)),

        new("amethyst", "Аметист (Тёмная)", true,
            Color.FromArgb(17, 15, 25), Color.FromArgb(22, 19, 32), Color.FromArgb(27, 23, 40),
            Color.FromArgb(49, 43, 71), Color.FromArgb(35, 30, 52), Color.FromArgb(45, 39, 66),
            Color.FromArgb(167, 139, 250), Color.FromArgb(124, 58, 237),
            Color.FromArgb(52, 211, 153), Color.FromArgb(16, 185, 129),
            Color.FromArgb(251, 113, 133), Color.FromArgb(48, 22, 34), Color.FromArgb(251, 191, 36),
            Color.FromArgb(245, 243, 255), Color.FromArgb(175, 168, 200), Color.FromArgb(58, 50, 82),
            Color.FromArgb(13, 11, 20), Color.FromArgb(228, 222, 255)),

        new("light", "Светлая (Дневная)", false,
            Color.FromArgb(241, 244, 249), Color.FromArgb(255, 255, 255), Color.FromArgb(255, 255, 255),
            Color.FromArgb(215, 222, 234), Color.FromArgb(243, 246, 251), Color.FromArgb(232, 237, 245),
            Color.FromArgb(79, 70, 229), Color.FromArgb(67, 56, 202),
            Color.FromArgb(22, 163, 74), Color.FromArgb(21, 128, 61),
            Color.FromArgb(220, 38, 38), Color.FromArgb(254, 226, 226), Color.FromArgb(217, 119, 6),
            Color.FromArgb(17, 24, 39), Color.FromArgb(71, 85, 105), Color.FromArgb(203, 213, 225),
            Color.FromArgb(248, 250, 252), Color.FromArgb(30, 41, 59))
    };

    public static ThemePalette Current { get; private set; } = Themes[0];
    public static bool HasCustomBackground { get; set; }
    public static bool IsDark => Current.IsDark;
    public static Color Bg => Current.Bg;
    public static Color HeaderBg => Current.HeaderBg;
    public static Color Card => Current.Card;
    public static Color CardBorder => CustomSkin.CustomBorder ?? Current.CardBorder;
    public static Color InputBg => Current.InputBg;
    public static Color InputHover => Current.InputHover;
    public static Color Accent => CustomSkin.CustomAccent ?? Current.Accent;
    public static Color AccentSolid => CustomSkin.CustomAccent ?? Current.AccentSolid;
    public static Color Success => CustomSkin.CustomSuccess ?? Current.Success;
    public static Color SuccessSolid => CustomSkin.CustomSuccess ?? Current.SuccessSolid;
    public static Color Danger => Current.Danger;
    public static Color DangerBg => Current.DangerBg;
    public static Color Warning => Current.Warning;
    public static Color Text => CustomSkin.CustomText ?? Current.Text;
    public static Color TextMuted => Current.TextMuted;
    public static Color ToggleOff => Current.ToggleOff;
    public static Color LogBg => Current.LogBg;
    public static Color LogText => Current.LogText;

    public static void ApplyTheme(string id)
    {
        Current = Themes.FirstOrDefault(t => string.Equals(t.Id, id, StringComparison.OrdinalIgnoreCase)) ?? Themes[0];
    }

    public static void RefreshControlTree(Control root)
    {
        foreach (Control c in root.Controls)
        {
            if (c is RoundedCard card)
            {
                card.FillColor = c.Tag as string == "log_card" ? LogBg : Card;
                card.BorderColor = CardBorder;
            }
            else if (c is RoundedTextBox rtb)
            {
                rtb.Inner.BackColor = rtb.Enabled ? InputBg : Card;
                rtb.Inner.ForeColor = Text;
            }
            else if (c is ModernComboBox cmb)
            {
                cmb.BackColor = InputBg;
                cmb.ForeColor = Text;
            }
            else if (c is ModernToggle tgl)
            {
                tgl.ForeColor = Text;
                if (tgl.Tag as string == "accent_success") tgl.ActiveColor = Success;
                else tgl.ActiveColor = AccentSolid;
            }
            else if (c is StatusBanner sb)
            {
                sb.ForeColor = Text;
            }
            else if (c is ServerListView slv)
            {
                slv.ForeColor = Text;
                slv.Invalidate();
            }
            else if (c is TextBox tb && tb.Multiline)
            {
                tb.BackColor = LogBg;
                tb.ForeColor = LogText;
                ApplyScrollTheme(tb.Handle);
            }
            else if (c is OutlinedLabel ol)
            {
                string role = ol.Tag as string;
                if (role == "title") ol.ForeColor = Text;
                else if (role == "muted") ol.ForeColor = TextMuted;
                ol.Invalidate();
            }
            else if (c is Label lbl)
            {
                string role = lbl.Tag as string;
                if (role == "title") lbl.ForeColor = Text;
                else if (role == "muted") lbl.ForeColor = TextMuted;
            }
            else if (c is Panel pnl && pnl.Tag as string == "page")
            {
                pnl.BackColor = Color.Transparent;
            }

            if (c.HasChildren) RefreshControlTree(c);
            c.Invalidate();
        }
    }

    public static readonly string UiFontName = ResolveFont("Segoe UI Variable Text", "Segoe UI");
    public static readonly string DisplayFontName = ResolveFont("Segoe UI Variable Display", "Segoe UI");
    public static readonly string MonoFontName = ResolveFont("Cascadia Mono", "Consolas");

    private static string ResolveFont(string preferred, string fallback)
    {
        try
        {
            using var col = new InstalledFontCollection();
            foreach (var fam in col.Families)
                if (string.Equals(fam.Name, preferred, StringComparison.OrdinalIgnoreCase))
                    return fam.Name;
        }
        catch { }
        return fallback;
    }

    public static Font FontUi(float size, FontStyle style = FontStyle.Regular) => new(UiFontName, size, style);
    public static Font FontDisplay(float size, FontStyle style = FontStyle.Bold) => new(DisplayFontName, size, style);
    public static Font FontMono(float size, FontStyle style = FontStyle.Regular) => new(MonoFontName, size, style);

    public static GraphicsPath RoundedRect(RectangleF r, float radius)
    {
        var path = new GraphicsPath();
        float d = Math.Max(1f, Math.Min(radius * 2f, Math.Min(r.Width, r.Height)));
        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

    [DllImport("user32.dll", CharSet = CharSet.Auto)]
    private static extern bool DestroyIcon(IntPtr handle);

    [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
    private static extern int SetWindowTheme(IntPtr hWnd, string pszSubAppName, string pszSubIdList);

    public static void ApplyScrollTheme(IntPtr hwnd)
    {
        try
        {
            if (hwnd != IntPtr.Zero)
                SetWindowTheme(hwnd, IsDark ? "DarkMode_Explorer" : "Explorer", null);
        }
        catch { }
    }

    public static void EnableDarkTitleBar(IntPtr hwnd)
    {
        try
        {
            int dark = IsDark ? 1 : 0;
            if (DwmSetWindowAttribute(hwnd, 20, ref dark, sizeof(int)) != 0)
                DwmSetWindowAttribute(hwnd, 19, ref dark, sizeof(int));

            int captionColor = (HeaderBg.B << 16) | (HeaderBg.G << 8) | HeaderBg.R;
            DwmSetWindowAttribute(hwnd, 35, ref captionColor, sizeof(int));
        }
        catch { }
    }

    // --- Векторная иконка ShieldNet ---
    public static void DrawShieldEmblem(Graphics g, RectangleF bounds, bool connected)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        float x = bounds.X, y = bounds.Y, w = bounds.Width, h = bounds.Height;

        using var shield = new GraphicsPath();
        shield.AddLine(x + w * 0.50f, y + h * 0.06f, x + w * 0.89f, y + h * 0.21f);
        shield.AddLine(x + w * 0.89f, y + h * 0.21f, x + w * 0.87f, y + h * 0.55f);
        shield.AddBezier(
            x + w * 0.87f, y + h * 0.55f,
            x + w * 0.84f, y + h * 0.78f,
            x + w * 0.65f, y + h * 0.90f,
            x + w * 0.50f, y + h * 0.95f);
        shield.AddBezier(
            x + w * 0.50f, y + h * 0.95f,
            x + w * 0.35f, y + h * 0.90f,
            x + w * 0.16f, y + h * 0.78f,
            x + w * 0.13f, y + h * 0.55f);
        shield.AddLine(x + w * 0.13f, y + h * 0.55f, x + w * 0.11f, y + h * 0.21f);
        shield.CloseFigure();

        using (var br = new SolidBrush(connected ? SuccessSolid : AccentSolid))
            g.FillPath(br, shield);

        using (var pen = new Pen(Color.FromArgb(120, 255, 255, 255), Math.Max(1f, w * 0.04f)))
            g.DrawPath(pen, shield);

        using var innerPen = new Pen(Color.White, Math.Max(1.6f, w * 0.09f))
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
            LineJoin = LineJoin.Round
        };
        if (connected)
        {
            g.DrawLines(innerPen, new[]
            {
                new PointF(x + w * 0.32f, y + h * 0.52f),
                new PointF(x + w * 0.45f, y + h * 0.66f),
                new PointF(x + w * 0.70f, y + h * 0.37f)
            });
        }
        else
        {
            g.DrawLines(innerPen, new[]
            {
                new PointF(x + w * 0.54f, y + h * 0.28f),
                new PointF(x + w * 0.37f, y + h * 0.52f),
                new PointF(x + w * 0.52f, y + h * 0.52f),
                new PointF(x + w * 0.45f, y + h * 0.74f)
            });
        }
    }

    public static Icon CreateShieldIcon(bool connected)
    {
        using var bmp = new Bitmap(32, 32);
        using (var g = Graphics.FromImage(bmp))
        {
            g.Clear(Color.Transparent);
            DrawShieldEmblem(g, new RectangleF(1, 1, 30, 30), connected);
        }
        IntPtr hIcon = bmp.GetHicon();
        try
        {
            using var tmp = Icon.FromHandle(hIcon);
            return (Icon)tmp.Clone();
        }
        finally
        {
            DestroyIcon(hIcon);
        }
    }

    // --- Векторные цветные флаги стран ---
    public static void DrawCountryFlag(Graphics g, Rectangle rect, string code)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var rf = new RectangleF(rect.X, rect.Y, rect.Width, rect.Height);
        using var clipPath = RoundedRect(rf, 3f);
        var state = g.Save();
        g.SetClip(clipPath);

        string c = (code ?? "").ToUpperInvariant();
        float x = rf.X, y = rf.Y, w = rf.Width, h = rf.Height;

        void HStripes(params Color[] cols)
        {
            float sh = h / cols.Length;
            for (int i = 0; i < cols.Length; i++)
            {
                using var br = new SolidBrush(cols[i]);
                g.FillRectangle(br, x, y + i * sh, w, sh + 0.8f);
            }
        }

        void VStripes(params Color[] cols)
        {
            float sw = w / cols.Length;
            for (int i = 0; i < cols.Length; i++)
            {
                using var br = new SolidBrush(cols[i]);
                g.FillRectangle(br, x + i * sw, y, sw + 0.8f, h);
            }
        }

        switch (c)
        {
            case "DE": // Германия
                HStripes(Color.FromArgb(24, 24, 27), Color.FromArgb(220, 38, 38), Color.FromArgb(250, 204, 21));
                break;
            case "NL": // Нидерланды
                HStripes(Color.FromArgb(185, 28, 28), Color.White, Color.FromArgb(29, 78, 216));
                break;
            case "PL": // Польша
                HStripes(Color.White, Color.FromArgb(220, 38, 38));
                break;
            case "RU": // Россия
                HStripes(Color.White, Color.FromArgb(37, 99, 235), Color.FromArgb(220, 38, 38));
                break;
            case "UA": // Украина
                HStripes(Color.FromArgb(37, 99, 235), Color.FromArgb(250, 204, 21));
                break;
            case "EE": // Эстония
                HStripes(Color.FromArgb(37, 99, 235), Color.FromArgb(20, 20, 24), Color.White);
                break;
            case "LT": // Литва
                HStripes(Color.FromArgb(250, 204, 21), Color.FromArgb(22, 163, 74), Color.FromArgb(220, 38, 38));
                break;
            case "LV": // Латвия
                using (var br = new SolidBrush(Color.FromArgb(153, 27, 27))) g.FillRectangle(br, rf);
                using (var brW = new SolidBrush(Color.White)) g.FillRectangle(brW, x, y + h * 0.40f, w, h * 0.20f);
                break;
            case "AT": // Австрия
                HStripes(Color.FromArgb(220, 38, 38), Color.White, Color.FromArgb(220, 38, 38));
                break;
            case "FR": // Франция
                VStripes(Color.FromArgb(29, 78, 216), Color.White, Color.FromArgb(220, 38, 38));
                break;
            case "FI": // Финляндия
                using (var bg = new SolidBrush(Color.White)) g.FillRectangle(bg, rf);
                using (var cross = new SolidBrush(Color.FromArgb(29, 78, 216)))
                {
                    g.FillRectangle(cross, x + w * 0.26f, y, w * 0.18f, h);
                    g.FillRectangle(cross, x, y + h * 0.36f, w, h * 0.28f);
                }
                break;
            case "SE": // Швеция
                using (var bg = new SolidBrush(Color.FromArgb(29, 78, 216))) g.FillRectangle(bg, rf);
                using (var cross = new SolidBrush(Color.FromArgb(250, 204, 21)))
                {
                    g.FillRectangle(cross, x + w * 0.26f, y, w * 0.16f, h);
                    g.FillRectangle(cross, x, y + h * 0.38f, w, h * 0.24f);
                }
                break;
            case "CH": // Швейцария
                using (var bg = new SolidBrush(Color.FromArgb(220, 38, 38))) g.FillRectangle(bg, rf);
                using (var cr = new SolidBrush(Color.White))
                {
                    g.FillRectangle(cr, x + w * 0.41f, y + h * 0.20f, w * 0.18f, h * 0.60f);
                    g.FillRectangle(cr, x + w * 0.28f, y + h * 0.38f, w * 0.44f, h * 0.24f);
                }
                break;
            case "US": // США
                using (var bg = new SolidBrush(Color.White)) g.FillRectangle(bg, rf);
                using (var red = new SolidBrush(Color.FromArgb(220, 38, 38)))
                {
                    for (int i = 0; i < 7; i += 2)
                        g.FillRectangle(red, x, y + i * (h / 7f), w, h / 7f + 0.5f);
                }
                using (var blue = new SolidBrush(Color.FromArgb(30, 58, 138)))
                    g.FillRectangle(blue, x, y, w * 0.45f, h * 0.55f);
                break;
            case "GB": // Великобритания
                using (var bg = new SolidBrush(Color.FromArgb(30, 58, 138))) g.FillRectangle(bg, rf);
                using (var wPen = new Pen(Color.White, 2.2f))
                {
                    g.DrawLine(wPen, x, y, x + w, y + h);
                    g.DrawLine(wPen, x + w, y, x, y + h);
                }
                using (var wCross = new SolidBrush(Color.White))
                {
                    g.FillRectangle(wCross, x + w * 0.38f, y, w * 0.24f, h);
                    g.FillRectangle(wCross, x, y + h * 0.32f, w, h * 0.36f);
                }
                using (var rCross = new SolidBrush(Color.FromArgb(220, 38, 38)))
                {
                    g.FillRectangle(rCross, x + w * 0.43f, y, w * 0.14f, h);
                    g.FillRectangle(rCross, x, y + h * 0.39f, w, h * 0.22f);
                }
                break;
            case "TR": // Турция
                using (var bg = new SolidBrush(Color.FromArgb(220, 38, 38))) g.FillRectangle(bg, rf);
                using (var wh = new SolidBrush(Color.White))
                    g.FillEllipse(wh, x + w * 0.22f, y + h * 0.20f, h * 0.60f, h * 0.60f);
                using (var rd = new SolidBrush(Color.FromArgb(220, 38, 38)))
                    g.FillEllipse(rd, x + w * 0.30f, y + h * 0.26f, h * 0.48f, h * 0.48f);
                break;
            case "JP": // Япония
                using (var bg = new SolidBrush(Color.White)) g.FillRectangle(bg, rf);
                using (var rd = new SolidBrush(Color.FromArgb(220, 38, 38)))
                    g.FillEllipse(rd, x + w * 0.32f, y + h * 0.20f, h * 0.60f, h * 0.60f);
                break;
            case "WL": // Белые списки (РФ мобильный)
                using (var bg = new SolidBrush(Color.FromArgb(234, 179, 8))) g.FillRectangle(bg, rf);
                using (var fnt = FontMono(6.5F, FontStyle.Bold))
                    TextRenderer.DrawText(g, "WL", fnt, rect, Color.FromArgb(17, 19, 24),
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                break;
            default:
                using (var bg = new SolidBrush(Color.FromArgb(51, 65, 85))) g.FillRectangle(bg, rf);
                string txt = c.Length > 0 ? c : "GL";
                using (var fnt = FontMono(6.5F, FontStyle.Bold))
                    TextRenderer.DrawText(g, txt, fnt, rect, Color.White,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                break;
        }

        g.Restore(state);
        using var border = new Pen(Color.FromArgb(80, 255, 255, 255), 0.8f);
        g.DrawPath(border, clipPath);
    }
}

public class ServerDropdownItem
{
    public bool IsGroupHeader { get; set; }
    public string SubId { get; set; } = "";
    public bool Collapsed { get; set; }
    public int ServerCount { get; set; }
    public string Summary { get; set; } = "";

    public int Index { get; set; }
    public string Name { get; set; } = "";
    public string CountryCode { get; set; } = "";
    public int PingMs { get; set; } = -2;
    public bool IsTcpOnly { get; set; }
    public override string ToString() => IsGroupHeader ? Name : $"{Index + 1}. {Name}";
}

public class BufferedPanel : Panel
{
    public BufferedPanel()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
        DoubleBuffered = true;
        BackColor = Color.Transparent;
    }
}

public class RoundedCard : Panel
{
    public int Radius { get; set; } = 14;
    public Color FillColor { get; set; } = UiTheme.Card;
    public Color BorderColor { get; set; } = UiTheme.CardBorder;

    public RoundedCard()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
        DoubleBuffered = true;
        BackColor = Color.Transparent;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        var rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
        using var path = UiTheme.RoundedRect(rect, Radius);

        if (CustomSkin.CardImage != null && Tag as string != "log_card")
        {
            var st = e.Graphics.Save();
            e.Graphics.SetClip(path);
            e.Graphics.DrawImage(CustomSkin.CardImage, rect);
            using var dim = new SolidBrush(Color.FromArgb(145, 12, 14, 20));
            e.Graphics.FillPath(dim, path);
            e.Graphics.Restore(st);
        }
        else
        {
            Color fillCol = UiTheme.HasCustomBackground ? Color.FromArgb(198, FillColor) : FillColor;
            using var fill = new SolidBrush(fillCol);
            e.Graphics.FillPath(fill, path);
        }

        Color brdCol = UiTheme.HasCustomBackground ? Color.FromArgb(150, BorderColor) : BorderColor;
        using (var pen = new Pen(brdCol, 1f))
            e.Graphics.DrawPath(pen, path);

        var state = e.Graphics.Save();
        e.Graphics.SetClip(path);
        using var hiPen = new Pen(Color.FromArgb(UiTheme.IsDark ? 22 : 90, Color.White), 1f);
        e.Graphics.DrawLine(hiPen, Radius, 1.5f, Width - Radius, 1.5f);
        e.Graphics.Restore(state);
    }
}

public enum ModernButtonStyle { Primary, Success, Secondary, Danger, NavTab }

public class ModernButton : Control
{
    private bool hover;
    private bool pressed;

    public ModernButtonStyle Style { get; set; } = ModernButtonStyle.Secondary;
    public int Radius { get; set; } = 9;
    public bool Active { get; set; }

    public ModernButton()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
        DoubleBuffered = true;
        Cursor = Cursors.Hand;
        Font = UiTheme.FontUi(9.3F, FontStyle.Bold);
        ForeColor = UiTheme.Text;
        BackColor = Color.Transparent;
    }

    protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { hover = false; pressed = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { pressed = true; Invalidate(); } base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { pressed = false; Invalidate(); base.OnMouseUp(e); }
    protected override void OnEnabledChanged(EventArgs e) { Cursor = Enabled ? Cursors.Hand : Cursors.Default; Invalidate(); base.OnEnabledChanged(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

        var rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
        using var path = UiTheme.RoundedRect(rect, Radius);

        if (Style == ModernButtonStyle.Primary || Style == ModernButtonStyle.Success)
        {
            Color baseCol = Style == ModernButtonStyle.Success ? UiTheme.SuccessSolid : UiTheme.AccentSolid;
            Color bg = !Enabled
                ? Color.FromArgb(40, 45, 58)
                : (pressed ? ControlPaint.Dark(baseCol, 0.08f) : (hover ? ControlPaint.Light(baseCol, 0.10f) : baseCol));

            using var br = new SolidBrush(bg);
            g.FillPath(br, path);

            using var innerBorder = new Pen(Color.FromArgb(45, 255, 255, 255), 1f);
            g.DrawPath(innerBorder, path);

            TextRenderer.DrawText(g, Text, Font, ClientRectangle, Enabled ? Color.White : UiTheme.TextMuted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }
        else if (Style == ModernButtonStyle.NavTab)
        {
            if (Active)
            {
                using var br = new SolidBrush(UiTheme.InputBg);
                using var pen = new Pen(UiTheme.CardBorder, 1f);
                g.FillPath(br, path);
                g.DrawPath(pen, path);
            }
            else if (hover)
            {
                using var br = new SolidBrush(Color.FromArgb(18, 255, 255, 255));
                g.FillPath(br, path);
            }
            Color fg = Active ? UiTheme.Text : (hover ? UiTheme.Text : UiTheme.TextMuted);
            TextRenderer.DrawText(g, Text, Font, ClientRectangle, fg,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }
        else if (Style == ModernButtonStyle.Danger)
        {
            Color bg = !Enabled ? UiTheme.InputBg : (pressed ? Color.FromArgb(62, 26, 32) : (hover ? Color.FromArgb(54, 24, 30) : UiTheme.DangerBg));
            Color brd = !Enabled ? UiTheme.CardBorder : Color.FromArgb(110, UiTheme.Danger);
            using var fill = new SolidBrush(bg);
            using var pen = new Pen(brd, 1f);
            g.FillPath(fill, path);
            g.DrawPath(pen, path);
            TextRenderer.DrawText(g, Text, Font, ClientRectangle, Enabled ? UiTheme.Danger : UiTheme.TextMuted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }
        else
        {
            if (CustomSkin.ButtonImage != null)
            {
                var st = g.Save();
                g.SetClip(path);
                g.DrawImage(CustomSkin.ButtonImage, rect);
                if (!Enabled)
                {
                    using var dim = new SolidBrush(Color.FromArgb(140, 15, 18, 25));
                    g.FillPath(dim, path);
                }
                else if (pressed)
                {
                    using var dim = new SolidBrush(Color.FromArgb(70, 0, 0, 0));
                    g.FillPath(dim, path);
                }
                else if (hover)
                {
                    using var hi = new SolidBrush(Color.FromArgb(35, 255, 255, 255));
                    g.FillPath(hi, path);
                }
                g.Restore(st);
                using var pen = new Pen(hover ? UiTheme.Accent : UiTheme.CardBorder, 1f);
                g.DrawPath(pen, path);
                TextRenderer.DrawText(g, Text, Font, ClientRectangle, Enabled ? Color.White : UiTheme.TextMuted,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            }
            else
            {
                Color bg = !Enabled ? Color.FromArgb(24, 27, 35) : (pressed ? UiTheme.Card : (hover ? UiTheme.InputHover : UiTheme.InputBg));
                Color brd = !Enabled ? Color.FromArgb(32, 36, 46) : (hover ? Color.FromArgb(90, UiTheme.Accent) : UiTheme.CardBorder);
                using var fill = new SolidBrush(bg);
                using var pen = new Pen(brd, 1f);
                g.FillPath(fill, path);
                g.DrawPath(pen, path);
                TextRenderer.DrawText(g, Text, Font, ClientRectangle, Enabled ? UiTheme.Text : UiTheme.TextMuted,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            }
        }
    }
}

public class RoundedTextBox : Control
{
    public TextBox Inner { get; } = new();
    private bool focused;
    public int Radius { get; set; } = 9;

    public new string Text
    {
        get => Inner.Text;
        set => Inner.Text = value;
    }

    public string Placeholder
    {
        get => Inner.PlaceholderText;
        set => Inner.PlaceholderText = value;
    }

    public RoundedTextBox()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
        DoubleBuffered = true;
        BackColor = Color.Transparent;

        Inner.BorderStyle = BorderStyle.None;
        Inner.BackColor = UiTheme.InputBg;
        Inner.ForeColor = UiTheme.Text;
        Inner.Font = UiTheme.FontUi(9.3F);
        Inner.GotFocus += (_, _) => { focused = true; Invalidate(); };
        Inner.LostFocus += (_, _) => { focused = false; Invalidate(); };
        Controls.Add(Inner);
    }

    protected override void OnEnabledChanged(EventArgs e)
    {
        Inner.Enabled = Enabled;
        Inner.BackColor = Enabled ? UiTheme.InputBg : Color.FromArgb(24, 27, 35);
        Invalidate();
        base.OnEnabledChanged(e);
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        int textH = Inner.PreferredHeight;
        int top = Math.Max(4, (Height - textH) / 2);
        Inner.SetBounds(11, top, Math.Max(20, Width - 22), textH);
    }

    protected override void OnClick(EventArgs e)
    {
        base.OnClick(e);
        Inner.Focus();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        var rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
        using var path = UiTheme.RoundedRect(rect, Radius);
        Color bg = Enabled ? UiTheme.InputBg : Color.FromArgb(24, 27, 35);
        Color brd = focused ? UiTheme.Accent : UiTheme.CardBorder;
        using var fill = new SolidBrush(bg);
        using var pen = new Pen(brd, focused ? 1.4f : 1f);
        e.Graphics.FillPath(fill, path);
        e.Graphics.DrawPath(pen, path);
    }
}

public class ModernComboBox : ComboBox
{
    private const int WM_PAINT = 0x000F;
    private bool hover;

    public ModernComboBox()
    {
        DropDownStyle = ComboBoxStyle.DropDownList;
        DrawMode = DrawMode.OwnerDrawFixed;
        FlatStyle = FlatStyle.Flat;
        BackColor = UiTheme.InputBg;
        ForeColor = UiTheme.Text;
        Font = UiTheme.FontUi(9.3F);
        ItemHeight = 28;
    }

    protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }

    private void DrawItemContent(Graphics g, Rectangle bounds, object item, bool isDropdownSelected, bool isBox)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

        Color fg = Enabled ? UiTheme.Text : UiTheme.TextMuted;

        if (item is ServerDropdownItem srv)
        {
            int flagY = bounds.Y + (bounds.Height - 14) / 2;
            var flagRect = new Rectangle(bounds.X + 10, flagY, 20, 14);
            UiTheme.DrawCountryFlag(g, flagRect, srv.CountryCode);

            // Пинг справа
            string pingText = srv.PingMs > 0 ? $"{srv.PingMs} ms" : (srv.PingMs == -1 ? "таймаут" : "");
            int rightPad = isBox ? 28 : 10;
            int pingW = 0;

            if (pingText.Length > 0)
            {
                Color pCol = srv.PingMs < 0
                    ? UiTheme.Danger
                    : (srv.PingMs < 150 ? UiTheme.Success : (srv.PingMs < 350 ? UiTheme.Warning : UiTheme.Danger));
                if (isDropdownSelected) pCol = Color.White;

                using var pFont = UiTheme.FontMono(8.2F, FontStyle.Bold);
                var sz = TextRenderer.MeasureText(g, pingText, pFont);
                pingW = sz.Width + 10;
                var pingRect = new Rectangle(bounds.Right - rightPad - sz.Width, bounds.Y, sz.Width + 2, bounds.Height);
                TextRenderer.DrawText(g, pingText, pFont, pingRect, pCol,
                    TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
            }

            int textX = flagRect.Right + 9;
            int textW = Math.Max(20, bounds.Right - rightPad - pingW - textX);
            var textRect = new Rectangle(textX, bounds.Y, textW, bounds.Height);
            TextRenderer.DrawText(g, $"{srv.Index + 1}. {srv.Name}", Font, textRect, fg,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }
        else
        {
            int rightPad = isBox ? 28 : 10;
            var textRect = new Rectangle(bounds.X + 10, bounds.Y, Math.Max(20, bounds.Width - 10 - rightPad), bounds.Height);
            TextRenderer.DrawText(g, item?.ToString() ?? "", Font, textRect, fg,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }
    }

    protected override void OnDrawItem(DrawItemEventArgs e)
    {
        if (e.Index < 0 || e.Index >= Items.Count) return;
        bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
        bool comboBoxEdit = (e.State & DrawItemState.ComboBoxEdit) == DrawItemState.ComboBoxEdit;

        Color bg = comboBoxEdit
            ? (Enabled ? UiTheme.InputBg : Color.FromArgb(24, 27, 35))
            : (selected ? UiTheme.AccentSolid : UiTheme.InputBg);

        using var br = new SolidBrush(bg);
        e.Graphics.FillRectangle(br, e.Bounds);
        DrawItemContent(e.Graphics, e.Bounds, Items[e.Index], selected && !comboBoxEdit, comboBoxEdit);
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WM_PAINT)
        {
            var ps = new PAINTSTRUCT();
            IntPtr hdc = BeginPaint(Handle, ref ps);
            try
            {
                using var g = Graphics.FromHdc(hdc);
                g.SmoothingMode = SmoothingMode.AntiAlias;

                Color bg = Enabled ? UiTheme.InputBg : Color.FromArgb(24, 27, 35);
                Color brd = Focused ? UiTheme.Accent : (hover ? Color.FromArgb(90, UiTheme.Accent) : UiTheme.CardBorder);

                using (var outerFill = new SolidBrush(UiTheme.Card))
                    g.FillRectangle(outerFill, ClientRectangle);

                var rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
                using (var path = UiTheme.RoundedRect(rect, 9))
                using (var fill = new SolidBrush(bg))
                using (var pen = new Pen(brd, Focused ? 1.4f : 1f))
                {
                    g.FillPath(fill, path);
                    g.DrawPath(pen, path);
                }

                if (SelectedIndex >= 0 && SelectedIndex < Items.Count)
                    DrawItemContent(g, ClientRectangle, Items[SelectedIndex], false, true);

                int cx = Width - 16, cy = Height / 2;
                using var arrowPen = new Pen(Enabled ? UiTheme.TextMuted : Color.FromArgb(70, 78, 96), 1.6f)
                {
                    StartCap = LineCap.Round,
                    EndCap = LineCap.Round
                };
                g.DrawLine(arrowPen, cx - 4, cy - 2, cx, cy + 2);
                g.DrawLine(arrowPen, cx, cy + 2, cx + 4, cy - 2);
            }
            finally
            {
                EndPaint(Handle, ref ps);
            }
            return;
        }
        base.WndProc(ref m);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct PAINTSTRUCT
    {
        public IntPtr hdc;
        public bool fErase;
        public int rcPaintLeft, rcPaintTop, rcPaintRight, rcPaintBottom;
        public bool fRestore, fIncUpdate;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)]
        public byte[] rgbReserved;
    }

    [DllImport("user32.dll")]
    private static extern IntPtr BeginPaint(IntPtr hWnd, ref PAINTSTRUCT lpPaint);

    [DllImport("user32.dll")]
    private static extern bool EndPaint(IntPtr hWnd, ref PAINTSTRUCT lpPaint);
}

public class ModernToggle : Control
{
    private bool isChecked;
    private bool hover;

    public bool Checked
    {
        get => isChecked;
        set
        {
            if (isChecked == value) return;
            isChecked = value;
            Invalidate();
            CheckedChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public string Subtitle { get; set; } = "";
    public Color ActiveColor { get; set; } = UiTheme.AccentSolid;
    public bool SwitchOnRight { get; set; } = false;

    public event EventHandler CheckedChanged;

    public ModernToggle()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
        DoubleBuffered = true;
        Cursor = Cursors.Hand;
        Font = UiTheme.FontUi(9.2F);
        ForeColor = UiTheme.Text;
        BackColor = Color.Transparent;
    }

    protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnClick(EventArgs e)
    {
        if (!Enabled) return;
        Checked = !Checked;
        base.OnClick(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

        const int sw = 38, sh = 20;
        int sx = SwitchOnRight ? Width - sw - 2 : 2;
        int sy = (Height - sh) / 2;

        Color trackColor = !Enabled
            ? Color.FromArgb(30, 35, 45)
            : (isChecked ? ActiveColor : (hover ? Color.FromArgb(65, 74, 94) : UiTheme.ToggleOff));

        using (var trackPath = UiTheme.RoundedRect(new RectangleF(sx, sy, sw, sh), sh / 2f))
        using (var trackBr = new SolidBrush(trackColor))
            g.FillPath(trackBr, trackPath);

        int knob = sh - 6;
        int kx = isChecked ? sx + sw - knob - 3 : sx + 3;
        int ky = sy + 3;
        using (var knobBr = new SolidBrush(Enabled ? Color.White : UiTheme.TextMuted))
            g.FillEllipse(knobBr, kx, ky, knob, knob);

        int textX = SwitchOnRight ? 0 : sw + 12;
        int textW = Math.Max(20, Width - sw - 14);
        Color fg = Enabled ? UiTheme.Text : UiTheme.TextMuted;

        if (string.IsNullOrEmpty(Subtitle))
        {
            TextRenderer.DrawText(g, Text, Font, new Rectangle(textX, 0, textW, Height), fg,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }
        else
        {
            using var titleFont = UiTheme.FontUi(9.3F, FontStyle.Bold);
            using var subFont = UiTheme.FontUi(8.2F);
            TextRenderer.DrawText(g, Text, titleFont, new Rectangle(textX, 2, textW, 20), fg,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            TextRenderer.DrawText(g, Subtitle, subFont, new Rectangle(textX, 22, textW, Height - 22), UiTheme.TextMuted,
                TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.EndEllipsis);
        }
    }
}

public class StatusBanner : Control
{
    public Color DotColor { get; set; } = UiTheme.TextMuted;

    public StatusBanner()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
        DoubleBuffered = true;
        BackColor = Color.Transparent;
        Font = UiTheme.FontUi(9F);
        ForeColor = UiTheme.Text;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        var rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);

        using var path = UiTheme.RoundedRect(rect, 10);
        using var bg = new SolidBrush(UiTheme.InputBg);
        using var pen = new Pen(UiTheme.CardBorder, 1f);
        g.FillPath(bg, path);
        g.DrawPath(pen, path);

        int cy = Height / 2;
        using (var dot = new SolidBrush(DotColor))
            g.FillEllipse(dot, 14, cy - 4, 8, 8);

        var textRect = new Rectangle(32, 4, Width - 40, Height - 8);
        TextRenderer.DrawText(g, Text, Font, textRect, ForeColor,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis);
    }
}

public class DarkMenuRenderer : ToolStripProfessionalRenderer
{
    public DarkMenuRenderer() : base(new DarkColorTable()) { }

    protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
    {
        e.TextColor = UiTheme.Text;
        base.OnRenderItemText(e);
    }

    protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
    {
        using var pen = new Pen(UiTheme.CardBorder);
        int y = e.Item.Height / 2;
        e.Graphics.DrawLine(pen, 8, y, e.Item.Width - 8, y);
    }

    private class DarkColorTable : ProfessionalColorTable
    {
        public override Color ToolStripDropDownBackground => UiTheme.Card;
        public override Color ImageMarginGradientBegin => UiTheme.Card;
        public override Color ImageMarginGradientMiddle => UiTheme.Card;
        public override Color ImageMarginGradientEnd => UiTheme.Card;
        public override Color MenuBorder => UiTheme.CardBorder;
        public override Color MenuItemBorder => UiTheme.Accent;
        public override Color MenuItemSelected => Color.FromArgb(40, UiTheme.Accent);
        public override Color MenuItemSelectedGradientBegin => Color.FromArgb(40, UiTheme.Accent);
        public override Color MenuItemSelectedGradientEnd => Color.FromArgb(40, UiTheme.Accent);
    }
}

public class SnowOverlayForm : Form
{
    private const int WS_EX_LAYERED = 0x80000;
    private const int WS_EX_TRANSPARENT = 0x20;
    private const int WS_EX_TOOLWINDOW = 0x80;
    private const int WS_EX_NOACTIVATE = 0x08000000;
    private const byte AC_SRC_OVER = 0x00;
    private const byte AC_SRC_ALPHA = 0x01;
    private const int ULW_ALPHA = 0x02;

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT { public int x, y; }

    [StructLayout(LayoutKind.Sequential)]
    private struct SIZE { public int cx, cy; }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    private struct BLENDFUNCTION
    {
        public byte BlendOp;
        public byte BlendFlags;
        public byte SourceConstantAlpha;
        public byte AlphaFormat;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UpdateLayeredWindow(IntPtr hwnd, IntPtr hdcDst, ref POINT pptDst,
        ref SIZE psize, IntPtr hdcSrc, ref POINT pptSrc, int crKey, ref BLENDFUNCTION pblend, int dwFlags);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr GetDC(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

    [DllImport("gdi32.dll", SetLastError = true)]
    private static extern IntPtr CreateCompatibleDC(IntPtr hDC);

    [DllImport("gdi32.dll", SetLastError = true)]
    private static extern bool DeleteDC(IntPtr hdc);

    [DllImport("gdi32.dll")]
    private static extern IntPtr SelectObject(IntPtr hdc, IntPtr hObject);

    [DllImport("gdi32.dll")]
    private static extern bool DeleteObject(IntPtr hObject);

    private struct Flake
    {
        public float X, Y;
        public float Size;
        public float SpeedY;
        public float Phase;
        public float Freq;
        public float Amp;
        public int Alpha;
        public bool SoftGlow;
    }

    private struct Sparkle
    {
        public float X, Y;
        public float Vx, Vy;
        public float Life;
        public float MaxLife;
        public float Size;
        public Color Col;
    }

    private struct GiftBox
    {
        public float X, Y;
        public float Vx, Vy;
        public float Angle;
        public float Spin;
        public float Size;
        public Color BoxColor;
        public Color RibbonColor;
    }

    private struct RainDrop
    {
        public float X, Y;
        public float Len;
        public float SpeedY;
        public float WindX;
        public int Alpha;
    }

    private struct RainSplash
    {
        public float X, Y;
        public float Life;
        public float MaxLife;
    }

    private readonly Form host;
    private readonly System.Windows.Forms.Timer timer;
    private readonly Flake[] flakes;
    private readonly RainDrop[] drops;
    private readonly List<RainSplash> splashes = new();
    private readonly List<Sparkle> sparkles = new();
    private readonly List<GiftBox> gifts = new();
    private readonly Random rng = new();
    private readonly Bitmap santaLightBmp;
    private readonly Bitmap santaDarkBmp;
    private bool snowEnabled;
    private bool rainEnabled;
    private float timeSec;

    // Состояние пролёта Санты (примерно раз в 30 секунд)
    private bool santaFlying;
    private float santaX, santaBaseY, giftSpawnCd;
    private float nextSantaInSec = 3.0f;

    public int CaughtGifts { get; private set; }

    public bool TryCatchGiftAtScreenPoint(Point screenPt)
    {
        if (!snowEnabled || gifts.Count == 0 || IsDisposed) return false;
        var pt = PointToClient(screenPt);
        for (int i = gifts.Count - 1; i >= 0; i--)
        {
            var gft = gifts[i];
            float r = gft.Size * 0.9f + 8f;
            float dx = pt.X - gft.X;
            float dy = pt.Y - gft.Y;
            if (dx * dx + dy * dy <= r * r)
            {
                gifts.RemoveAt(i);
                CaughtGifts++;
                for (int k = 0; k < 14; k++)
                {
                    float a = (float)(k * Math.PI * 2 / 14.0 + rng.NextDouble() * 0.3);
                    float spd = 1.4f + (float)(rng.NextDouble() * 2.2);
                    sparkles.Add(new Sparkle
                    {
                        X = gft.X,
                        Y = gft.Y,
                        Vx = MathF.Cos(a) * spd,
                        Vy = MathF.Sin(a) * spd,
                        Life = 0f,
                        MaxLife = 0.45f + (float)(rng.NextDouble() * 0.35),
                        Size = 2.6f + (float)(rng.NextDouble() * 2.2),
                        Col = k % 2 == 0 ? gft.RibbonColor : gft.BoxColor
                    });
                }
                return true;
            }
        }
        return false;
    }

    public SnowOverlayForm(Form owner)
    {
        host = owner;
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        TopMost = false;

        flakes = new Flake[58];
        for (int i = 0; i < flakes.Length; i++)
            flakes[i] = CreateFlake(randomY: true, Math.Max(600, host.ClientSize.Width), Math.Max(500, host.ClientSize.Height));

        drops = new RainDrop[72];
        for (int i = 0; i < drops.Length; i++)
            drops[i] = CreateDrop(randomY: true, Math.Max(600, host.ClientSize.Width), Math.Max(500, host.ClientSize.Height));

        (santaLightBmp, santaDarkBmp) = LoadSantaVariants();

        timer = new System.Windows.Forms.Timer { Interval = 30 };
        timer.Tick += (_, _) => StepAndRender();

        host.LocationChanged += (_, _) => SyncBounds();
        host.Move += (_, _) => SyncBounds();
        host.SizeChanged += (_, _) => SyncBounds();
        host.Resize += (_, _) => UpdateVisibility();
        host.VisibleChanged += (_, _) => UpdateVisibility();
        host.Shown += (_, _) => UpdateVisibility();
        host.Activated += (_, _) => UpdateVisibility();
        host.FormClosed += (_, _) => { timer.Stop(); Close(); };
    }

    private static (Bitmap Light, Bitmap Dark) LoadSantaVariants()
    {
        try
        {
            var asm = typeof(SnowOverlayForm).Assembly;
            using var s = asm.GetManifestResourceStream("ShieldNet.santa.png");
            if (s == null) return (null, null);
            using var raw = new Bitmap(s);
            const int targetW = 156;
            int targetH = Math.Max(40, (int)Math.Round(raw.Height * (targetW / (double)raw.Width)));

            Bitmap MakeTinted(Color tint)
            {
                var bmp = new Bitmap(targetW, targetH, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
                using var g = Graphics.FromImage(bmp);
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                var cm = new System.Drawing.Imaging.ColorMatrix(new[]
                {
                    new float[] { tint.R / 255f, 0, 0, 0, 0 },
                    new float[] { 0, tint.G / 255f, 0, 0, 0 },
                    new float[] { 0, 0, tint.B / 255f, 0, 0 },
                    new float[] { 0, 0, 0, 0.94f, 0 },
                    new float[] { 0, 0, 0, 0, 1 }
                });
                using var ia = new System.Drawing.Imaging.ImageAttributes();
                ia.SetColorMatrix(cm);
                g.DrawImage(raw, new Rectangle(0, 0, targetW, targetH), 0, 0, raw.Width, raw.Height, GraphicsUnit.Pixel, ia);
                return bmp;
            }

            return (MakeTinted(Color.FromArgb(248, 250, 252)), MakeTinted(Color.FromArgb(30, 41, 59)));
        }
        catch { return (null, null); }
    }

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= WS_EX_LAYERED | WS_EX_TRANSPARENT | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE;
            return cp;
        }
    }

    protected override bool ShowWithoutActivation => true;

    public void SetEnabled(bool enabled)
    {
        snowEnabled = enabled;
        UpdateVisibility();
    }

    public void SetEffects(bool snow, bool rain)
    {
        snowEnabled = snow;
        rainEnabled = rain;
        UpdateVisibility();
    }

    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

    private void UpdateVisibility()
    {
        if (host.IsDisposed || IsDisposed) return;
        if (host.IsHandleCreated)
        {
            host.BeginInvoke(new Action(ApplyVisibilityNow));
        }
        else
        {
            ApplyVisibilityNow();
        }
    }

    private void ApplyVisibilityNow()
    {
        if (host.IsDisposed || IsDisposed) return;
        bool shouldShow = (snowEnabled || rainEnabled) && host.Visible && host.WindowState != FormWindowState.Minimized;
        if (shouldShow)
        {
            if (!Visible) Show(host);
            SyncBounds();
            // Гарантируем, что оверлей находится сразу над host и не ушёл за него при разворачивании с панели задач
            SetWindowPos(Handle, IntPtr.Zero, Left, Top, Width, Height, 0x0010 | 0x0001 | 0x0002 | 0x0040); // SWP_NOACTIVATE | NOSIZE | NOMOVE | SHOWWINDOW
            if (!timer.Enabled) timer.Start();
        }
        else
        {
            timer.Stop();
            if (Visible) Hide();
        }
    }

    public void SyncBounds()
    {
        if ((!snowEnabled && !rainEnabled) || host.IsDisposed || host.WindowState == FormWindowState.Minimized || !host.Visible) return;
        try
        {
            var pt = host.PointToScreen(Point.Empty);
            var sz = host.ClientSize;
            if (pt.X < -10000 || pt.Y < -10000 || sz.Width < 100 || sz.Height < 100) return;
            Bounds = new Rectangle(pt.X, pt.Y, sz.Width, sz.Height);
        }
        catch { }
    }

    private Flake CreateFlake(bool randomY, int w, int h)
    {
        float depth = (float)rng.NextDouble(); // 0 = далеко, 1 = близко
        return new Flake
        {
            X = (float)(rng.NextDouble() * w),
            Y = randomY ? (float)(rng.NextDouble() * h) : -12f,
            Size = 1.6f + depth * 3.8f,
            SpeedY = 0.45f + depth * 1.15f,
            Phase = (float)(rng.NextDouble() * Math.PI * 2),
            Freq = 0.8f + (float)rng.NextDouble() * 1.4f,
            Amp = 0.25f + depth * 0.55f,
            Alpha = (int)(65 + depth * 145),
            SoftGlow = depth > 0.45f
        };
    }

    private RainDrop CreateDrop(bool randomY, int w, int h)
    {
        float depth = (float)rng.NextDouble();
        return new RainDrop
        {
            X = (float)(rng.NextDouble() * (w + 80) - 40),
            Y = randomY ? (float)(rng.NextDouble() * h) : -24f,
            Len = 12f + depth * 16f,
            SpeedY = 10f + depth * 9f,
            WindX = -1.6f - depth * 1.1f,
            Alpha = (int)(55 + depth * 115)
        };
    }

    private void StepAndRender()
    {
        if (!Visible || Width <= 0 || Height <= 0) return;
        timeSec += 0.03f;
        int w = Width, h = Height;

        if (snowEnabled)
        {
            for (int i = 0; i < flakes.Length; i++)
            {
                ref var f = ref flakes[i];
                f.Y += f.SpeedY;
                f.X += MathF.Sin(timeSec * f.Freq + f.Phase) * f.Amp + 0.12f;

                if (f.X > w + 10) f.X = -10;
                if (f.X < -10) f.X = w + 10;
                if (f.Y > h + 10) f = CreateFlake(randomY: false, w, h);
            }
        }

        if (rainEnabled)
        {
            for (int i = 0; i < drops.Length; i++)
            {
                ref var d = ref drops[i];
                d.Y += d.SpeedY;
                d.X += d.WindX;
                if (d.Y > h - 6f)
                {
                    if (splashes.Count < 35 && rng.NextDouble() < 0.45)
                    {
                        splashes.Add(new RainSplash { X = d.X, Y = h - 5f - (float)(rng.NextDouble() * 6), Life = 0f, MaxLife = 0.25f });
                    }
                    d = CreateDrop(randomY: false, w, h);
                }
            }
            for (int i = splashes.Count - 1; i >= 0; i--)
            {
                var sp = splashes[i];
                sp.Life += 0.03f;
                if (sp.Life >= sp.MaxLife) { splashes.RemoveAt(i); continue; }
                splashes[i] = sp;
            }
        }

        var activeSanta = UiTheme.IsDark ? santaLightBmp : santaDarkBmp;

        // Обновляем пролёт Санты (когда включён снег)
        if (snowEnabled && activeSanta != null)
        {
            if (!santaFlying)
            {
                nextSantaInSec -= 0.03f;
                if (nextSantaInSec <= 0f)
                {
                    santaFlying = true;
                    santaX = -activeSanta.Width - 15f;
                    santaBaseY = 44f + (float)(rng.NextDouble() * Math.Max(36, h * 0.20));
                    giftSpawnCd = 0.25f;
                }
            }
            else
            {
                santaX += 5.2f;
                float santaY = santaBaseY + MathF.Sin(santaX * 0.015f) * 16f;

                // Волшебный след из искорок за полозьями саней
                for (int k = 0; k < 2; k++)
                {
                    sparkles.Add(new Sparkle
                    {
                        X = santaX + 16f + (float)(rng.NextDouble() * 18),
                        Y = santaY + activeSanta.Height * 0.72f + (float)(rng.NextDouble() * 12 - 6),
                        Vx = -0.9f - (float)(rng.NextDouble() * 0.9),
                        Vy = (float)(rng.NextDouble() * 0.8 - 0.25),
                        Life = 0f,
                        MaxLife = 0.6f + (float)(rng.NextDouble() * 0.45),
                        Size = 2.0f + (float)(rng.NextDouble() * 2.5),
                        Col = Color.FromArgb(253, 224, 71)
                    });
                }

                // Сброс падающих подарков из саней над окном
                giftSpawnCd -= 0.03f;
                if (giftSpawnCd <= 0f && santaX > 10f && santaX < w - 60f)
                {
                    giftSpawnCd = 0.34f + (float)(rng.NextDouble() * 0.22);
                    var palette = new (Color Box, Color Rib)[]
                    {
                        (Color.FromArgb(220, 38, 38), Color.FromArgb(250, 204, 21)),
                        (Color.FromArgb(22, 163, 74), Color.FromArgb(248, 250, 252)),
                        (Color.FromArgb(37, 99, 235), Color.FromArgb(250, 204, 21)),
                        (Color.FromArgb(147, 51, 234), Color.FromArgb(244, 114, 182)),
                        (Color.FromArgb(234, 88, 12), Color.FromArgb(254, 240, 138))
                    };
                    var pick = palette[rng.Next(palette.Length)];
                    gifts.Add(new GiftBox
                    {
                        X = santaX + activeSanta.Width * 0.24f,
                        Y = santaY + activeSanta.Height * 0.75f,
                        Vx = 0.8f + (float)(rng.NextDouble() * 1.4 - 0.4),
                        Vy = 0.6f + (float)(rng.NextDouble() * 0.8),
                        Angle = (float)(rng.NextDouble() * 24 - 12),
                        Spin = (float)(rng.NextDouble() * 3.6 - 1.8),
                        Size = 13f + (float)(rng.NextDouble() * 5f),
                        BoxColor = pick.Box,
                        RibbonColor = pick.Rib
                    });
                }

                if (santaX > w + 25f)
                {
                    santaFlying = false;
                    nextSantaInSec = 27f + (float)(rng.NextDouble() * 6f);
                }
            }
        }

        // Физика падающих подарков
        for (int i = gifts.Count - 1; i >= 0; i--)
        {
            var gft = gifts[i];
            gft.Vy = Math.Min(5.2f, gft.Vy + 0.12f);
            gft.Vx *= 0.992f;
            gft.X += gft.Vx + MathF.Sin(timeSec * 3.5f + i) * 0.35f;
            gft.Y += gft.Vy;
            gft.Angle += gft.Spin;
            if (gft.Y > h + 24f) { gifts.RemoveAt(i); continue; }
            gifts[i] = gft;
        }

        for (int i = sparkles.Count - 1; i >= 0; i--)
        {
            var sp = sparkles[i];
            sp.Life += 0.03f;
            if (sp.Life >= sp.MaxLife) { sparkles.RemoveAt(i); continue; }
            sp.X += sp.Vx;
            sp.Y += sp.Vy;
            sparkles[i] = sp;
        }

        using var bmp = new Bitmap(w, h, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);

            bool dark = UiTheme.IsDark;
            Color coreBase = dark ? Color.FromArgb(245, 250, 255) : Color.FromArgb(147, 197, 253);
            Color glowBase = dark ? Color.FromArgb(190, 225, 255) : Color.FromArgb(96, 165, 250);

            if (snowEnabled)
            {
                foreach (var f in flakes)
                {
                    float edgeFade = 1f;
                    if (f.Y < 24f) edgeFade = Math.Clamp(f.Y / 24f, 0f, 1f);
                    else if (f.Y > h - 32f) edgeFade = Math.Clamp((h - f.Y) / 32f, 0f, 1f);

                    int a = (int)(f.Alpha * edgeFade);
                    if (a <= 2) continue;

                    if (f.SoftGlow)
                    {
                        float gr = f.Size * 2.1f;
                        using var halo = new SolidBrush(Color.FromArgb(a / 4, glowBase));
                        g.FillEllipse(halo, f.X - gr * 0.5f, f.Y - gr * 0.5f, gr, gr);
                    }

                    using var br = new SolidBrush(Color.FromArgb(a, coreBase));
                    g.FillEllipse(br, f.X - f.Size * 0.5f, f.Y - f.Size * 0.5f, f.Size, f.Size);
                }
            }

            if (rainEnabled)
            {
                Color rainCol = dark ? Color.FromArgb(148, 197, 255) : Color.FromArgb(59, 130, 246);
                foreach (var d in drops)
                {
                    using var rPen = new Pen(Color.FromArgb(d.Alpha, rainCol), 1.3f)
                    {
                        StartCap = LineCap.Round,
                        EndCap = LineCap.Round
                    };
                    g.DrawLine(rPen, d.X, d.Y, d.X + d.WindX * 1.4f, d.Y + d.Len);
                }
                foreach (var sp in splashes)
                {
                    float t = sp.Life / sp.MaxLife;
                    int sa = (int)(160 * (1f - t));
                    if (sa <= 2) continue;
                    float rx = 2f + t * 8f;
                    float ry = 1f + t * 2.5f;
                    using var spPen = new Pen(Color.FromArgb(sa, rainCol), 1.1f);
                    g.DrawEllipse(spPen, sp.X - rx, sp.Y - ry, rx * 2, ry * 2);
                }
            }

            // Рисуем золотистые искорки и всплески пойманных подарков
            foreach (var sp in sparkles)
            {
                float t = 1f - (sp.Life / sp.MaxLife);
                int sa = (int)(225 * t);
                if (sa <= 2) continue;
                Color c = sp.Col.IsEmpty ? Color.FromArgb(253, 224, 71) : sp.Col;
                using var sbr = new SolidBrush(Color.FromArgb(sa, c));
                g.FillEllipse(sbr, sp.X, sp.Y, sp.Size * t + 0.8f, sp.Size * t + 0.8f);
            }

            // Рисуем падающие подарки с ленточкой и бантиком
            foreach (var gft in gifts)
            {
                float fade = gft.Y > h - 36f ? Math.Clamp((h - gft.Y) / 36f, 0f, 1f) : 1f;
                int ga = (int)(245 * fade);
                if (ga <= 5) continue;

                var st = g.Save();
                g.TranslateTransform(gft.X, gft.Y);
                g.RotateTransform(gft.Angle);
                float hs = gft.Size * 0.5f;
                var boxRect = new RectangleF(-hs, -hs, gft.Size, gft.Size);
                using (var bPath = UiTheme.RoundedRect(boxRect, 2.5f))
                using (var bBr = new SolidBrush(Color.FromArgb(ga, gft.BoxColor)))
                    g.FillPath(bBr, bPath);

                using (var rBr = new SolidBrush(Color.FromArgb(ga, gft.RibbonColor)))
                {
                    g.FillRectangle(rBr, -1.3f, -hs, 2.6f, gft.Size);
                    g.FillRectangle(rBr, -hs, -1.3f, gft.Size, 2.6f);
                }
                using (var bowPen = new Pen(Color.FromArgb(ga, gft.RibbonColor), 1.5f))
                {
                    g.DrawEllipse(bowPen, -4.5f, -hs - 3.5f, 4.5f, 3.5f);
                    g.DrawEllipse(bowPen, 0f, -hs - 3.5f, 4.5f, 3.5f);
                }
                g.Restore(st);
            }

            if (santaFlying && activeSanta != null)
            {
                float santaY = santaBaseY + MathF.Sin(santaX * 0.015f) * 16f;
                // Наклон саней по касательной траектории полёта
                float slope = MathF.Cos(santaX * 0.015f) * 16f * 0.015f;
                float tiltDeg = MathF.Atan(slope) * (180f / MathF.PI) * 1.1f;

                var st = g.Save();
                g.TranslateTransform(santaX + activeSanta.Width * 0.5f, santaY + activeSanta.Height * 0.5f);
                g.RotateTransform(tiltDeg);
                g.DrawImage(activeSanta, -activeSanta.Width * 0.5f, -activeSanta.Height * 0.5f);
                g.Restore(st);
            }
        }

        PresentBitmap(bmp);
    }

    private void PresentBitmap(Bitmap bmp)
    {
        IntPtr screenDc = GetDC(IntPtr.Zero);
        IntPtr memDc = CreateCompatibleDC(screenDc);
        IntPtr hBitmap = IntPtr.Zero;
        IntPtr oldBitmap = IntPtr.Zero;
        try
        {
            hBitmap = bmp.GetHbitmap(Color.FromArgb(0));
            oldBitmap = SelectObject(memDc, hBitmap);

            var topPos = new POINT { x = Left, y = Top };
            var size = new SIZE { cx = bmp.Width, cy = bmp.Height };
            var srcPos = new POINT { x = 0, y = 0 };
            var blend = new BLENDFUNCTION
            {
                BlendOp = AC_SRC_OVER,
                BlendFlags = 0,
                SourceConstantAlpha = 255,
                AlphaFormat = AC_SRC_ALPHA
            };

            UpdateLayeredWindow(Handle, screenDc, ref topPos, ref size, memDc, ref srcPos, 0, ref blend, ULW_ALPHA);
        }
        finally
        {
            if (oldBitmap != IntPtr.Zero) SelectObject(memDc, oldBitmap);
            if (hBitmap != IntPtr.Zero) DeleteObject(hBitmap);
            DeleteDC(memDc);
            ReleaseDC(IntPtr.Zero, screenDc);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            timer?.Dispose();
            santaLightBmp?.Dispose();
            santaDarkBmp?.Dispose();
        }
        base.Dispose(disposing);
    }
}

public enum SidebarIcon { Globe, Route, Settings, Logs, Tray, Exit }

public class SidebarNavButton : Control
{
    private bool hover;
    public SidebarIcon IconType { get; set; } = SidebarIcon.Globe;
    public bool Active { get; set; }

    public SidebarNavButton()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
        DoubleBuffered = true;
        Cursor = Cursors.Hand;
        BackColor = Color.Transparent;
    }

    protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        var rect = new RectangleF(4, 2, Width - 8, Height - 4);
        using var path = UiTheme.RoundedRect(rect, 10);

        if (Active)
        {
            using var bg = new SolidBrush(UiTheme.InputBg);
            using var pen = new Pen(UiTheme.CardBorder, 1f);
            g.FillPath(bg, path);
            g.DrawPath(pen, path);
            using var bar = new SolidBrush(UiTheme.Accent);
            g.FillRectangle(bar, 2, Height * 0.25f, 3, Height * 0.5f);
        }
        else if (hover)
        {
            using var bg = new SolidBrush(Color.FromArgb(22, UiTheme.Text));
            g.FillPath(bg, path);
        }

        Color ic = Active ? UiTheme.Text : (hover ? UiTheme.Text : UiTheme.TextMuted);
        if (IconType == SidebarIcon.Exit && hover) ic = UiTheme.Danger;

        using var p = new Pen(ic, 1.8f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
        float cx = Width / 2f, cy = Height / 2f;

        switch (IconType)
        {
            case SidebarIcon.Globe:
                g.DrawEllipse(p, cx - 9, cy - 9, 18, 18);
                g.DrawEllipse(p, cx - 4.5f, cy - 9, 9, 18);
                g.DrawLine(p, cx - 9, cy, cx + 9, cy);
                break;
            case SidebarIcon.Route:
                g.DrawEllipse(p, cx - 9, cy - 8, 5, 5);
                g.DrawEllipse(p, cx + 4, cy + 3, 5, 5);
                g.DrawBezier(p, cx - 4, cy - 5.5f, cx + 3, cy - 5.5f, cx - 3, cy + 5.5f, cx + 4, cy + 5.5f);
                break;
            case SidebarIcon.Settings:
                g.DrawEllipse(p, cx - 4, cy - 4, 8, 8);
                for (int i = 0; i < 8; i++)
                {
                    float a = i * MathF.PI / 4f;
                    g.DrawLine(p, cx + MathF.Cos(a) * 6.5f, cy + MathF.Sin(a) * 6.5f,
                        cx + MathF.Cos(a) * 9.5f, cy + MathF.Sin(a) * 9.5f);
                }
                break;
            case SidebarIcon.Logs:
                g.DrawRoundedRectangleCompat(p, cx - 8, cy - 8, 16, 16, 3);
                g.DrawLine(p, cx - 4, cy - 3, cx - 1, cy);
                g.DrawLine(p, cx - 1, cy, cx - 4, cy + 3);
                g.DrawLine(p, cx + 1, cy + 3, cx + 5, cy + 3);
                break;
            case SidebarIcon.Tray:
                g.DrawLine(p, cx, cy - 7, cx, cy + 3);
                g.DrawLine(p, cx - 4, cy - 1, cx, cy + 3);
                g.DrawLine(p, cx + 4, cy - 1, cx, cy + 3);
                g.DrawLine(p, cx - 7, cy + 7, cx + 7, cy + 7);
                break;
            case SidebarIcon.Exit:
                g.DrawArc(p, cx - 8, cy - 7, 16, 16, -45, 270);
                g.DrawLine(p, cx, cy - 9, cx, cy - 1);
                break;
        }
    }
}

internal static class GraphicsExt
{
    public static void DrawRoundedRectangleCompat(this Graphics g, Pen p, float x, float y, float w, float h, float r)
    {
        using var path = UiTheme.RoundedRect(new RectangleF(x, y, w, h), r);
        g.DrawPath(p, path);
    }
}

public enum PowerState { Disconnected, Connecting, Connected }

public class PowerButton : Control
{
    private bool hover;
    private bool pressed;
    private PowerState state = PowerState.Disconnected;
    private float pulsePhase;
    private float hoverAnim;
    private readonly System.Windows.Forms.Timer animTimer;

    public PowerState State
    {
        get => state;
        set
        {
            state = value;
            EnsureAnimTimer();
            Invalidate();
        }
    }

    private void EnsureAnimTimer()
    {
        bool need = state != PowerState.Disconnected || hover || (hoverAnim > 0.01f && hoverAnim < 0.99f) || hoverAnim > 0.01f;
        if (need && !animTimer.Enabled) animTimer.Start();
        else if (!need && animTimer.Enabled) animTimer.Stop();
    }

    public PowerButton()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
        DoubleBuffered = true;
        Cursor = Cursors.Hand;
        BackColor = Color.Transparent;
        animTimer = new System.Windows.Forms.Timer { Interval = 30 };
        animTimer.Tick += (_, _) =>
        {
            pulsePhase += 0.10f;
            float target = hover ? 1f : 0f;
            hoverAnim += (target - hoverAnim) * 0.16f;
            if (MathF.Abs(target - hoverAnim) < 0.01f) hoverAnim = target;

            if (state == PowerState.Disconnected && hoverAnim <= 0.01f && !hover)
                animTimer.Stop();
            Invalidate();
        };
    }

    protected override void OnMouseEnter(EventArgs e) { hover = true; EnsureAnimTimer(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { hover = false; pressed = false; EnsureAnimTimer(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { pressed = true; Invalidate(); } base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { pressed = false; Invalidate(); base.OnMouseUp(e); }

    protected override void Dispose(bool disposing)
    {
        if (disposing) animTimer?.Dispose();
        base.Dispose(disposing);
    }

    private static Color LerpColor(Color a, Color b, float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        return Color.FromArgb(
            (int)(a.A + (b.A - a.A) * t),
            (int)(a.R + (b.R - a.R) * t),
            (int)(a.G + (b.G - a.G) * t),
            (int)(a.B + (b.B - a.B) * t));
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        float cx = Width / 2f, cy = Height / 2f;
        float maxR = Math.Min(Width, Height) / 2f - 4f;

        Color c1 = state switch
        {
            PowerState.Connected => UiTheme.Success,
            PowerState.Connecting => UiTheme.Warning,
            _ => LerpColor(UiTheme.CardBorder, UiTheme.Accent, hoverAnim)
        };
        Color c2 = state switch
        {
            PowerState.Connected => Color.FromArgb(16, 185, 129),
            PowerState.Connecting => Color.FromArgb(249, 115, 22),
            _ => LerpColor(UiTheme.CardBorder, Color.FromArgb(56, 189, 248), hoverAnim)
        };

        // Мягкое радиальное свечение (PathGradientBrush — без резких ступеней!)
        float pulse = state == PowerState.Connected ? (MathF.Sin(pulsePhase) * 0.5f + 0.5f) : 0f;
        float glowStrength = state == PowerState.Connected ? (0.55f + pulse * 0.35f) : (0.18f + hoverAnim * 0.52f);
        using (var auraPath = new GraphicsPath())
        {
            auraPath.AddEllipse(cx - maxR, cy - maxR, maxR * 2, maxR * 2);
            using var pgb = new PathGradientBrush(auraPath)
            {
                CenterPoint = new PointF(cx, cy),
                CenterColor = Color.FromArgb((int)(85 * glowStrength), c1),
                SurroundColors = new[] { Color.FromArgb(0, c2) }
            };
            g.FillPath(pgb, auraPath);
        }

        float midR = maxR * 0.80f;
        if (state == PowerState.Connecting)
        {
            using var spinPen = new Pen(UiTheme.Warning, 2.8f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            float deg = (pulsePhase * 65f) % 360f;
            g.DrawArc(spinPen, cx - midR, cy - midR, midR * 2, midR * 2, deg, 115f);
        }

        float btnR = maxR * 0.64f;
        if (pressed) btnR -= 1.5f;
        var btnRect = new RectangleF(cx - btnR, cy - btnR, btnR * 2, btnR * 2);

        Image customImg = state == PowerState.Connected ? CustomSkin.PowerOnImage : CustomSkin.PowerOffImage;
        if (customImg != null)
        {
            using var circlePath = new GraphicsPath();
            circlePath.AddEllipse(btnRect);
            var st = g.Save();
            g.SetClip(circlePath);
            g.DrawImage(customImg, btnRect);
            if (hoverAnim > 0.02f)
            {
                using var hi = new SolidBrush(Color.FromArgb((int)(34 * hoverAnim), 255, 255, 255));
                g.FillEllipse(hi, btnRect);
            }
            g.Restore(st);
            using var gradPen = new LinearGradientBrush(btnRect, c1, c2, 45f);
            using var borderPen = new Pen(gradPen, 1.8f + hoverAnim * 0.5f);
            g.DrawEllipse(borderPen, btnRect);
        }
        else
        {
            Color diskTop = state switch
            {
                PowerState.Connected => UiTheme.SuccessSolid,
                PowerState.Connecting => UiTheme.InputHover,
                _ => LerpColor(UiTheme.InputBg, UiTheme.InputHover, hoverAnim)
            };
            Color diskBot = state switch
            {
                PowerState.Connected => Color.FromArgb(16, 135, 68),
                PowerState.Connecting => UiTheme.InputBg,
                _ => LerpColor(UiTheme.Card, UiTheme.InputBg, hoverAnim)
            };
            using (var diskBr = new LinearGradientBrush(btnRect, diskTop, diskBot, 90f))
                g.FillEllipse(diskBr, btnRect);

            using (var gradBr = new LinearGradientBrush(btnRect, c1, c2, 45f))
            using (var borderPen = new Pen(gradBr, 1.7f + hoverAnim * 0.5f))
                g.DrawEllipse(borderPen, btnRect);

            Color iconCol = state == PowerState.Connected
                ? Color.White
                : LerpColor(UiTheme.TextMuted, UiTheme.Text, hoverAnim);
            using var pwrPen = new Pen(iconCol, 2.8f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            float ir = btnR * 0.38f;
            g.DrawArc(pwrPen, cx - ir, cy - ir + 1, ir * 2, ir * 2, -52, 284);
            g.DrawLine(pwrPen, cx, cy - ir - 2, cx, cy - 1);
        }
    }
}

public class ServerListView : Control
{
    private readonly List<ServerDropdownItem> items = new();
    private int selectedIndex = -1;
    private int hoverIndex = -1;
    private float scrollY;
    private bool draggingThumb;
    private float dragStartY;
    private float dragStartScroll;
    private bool hoverScroll;

    public int ItemHeight { get; set; } = 42;
    public IReadOnlyList<ServerDropdownItem> Items => items;

    public int SelectedIndex
    {
        get => selectedIndex;
        set
        {
            int next = (value >= 0 && value < items.Count) ? value : -1;
            if (selectedIndex == next) return;
            selectedIndex = next;
            EnsureVisible(selectedIndex);
            Invalidate();
            SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public ServerDropdownItem SelectedItem =>
        (selectedIndex >= 0 && selectedIndex < items.Count) ? items[selectedIndex] : null;

    public event EventHandler SelectedIndexChanged;
    public event Action<string, string> GroupAction; // (subId, "toggle" | "refresh" | "delete")

    public ServerListView()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.Selectable | ControlStyles.ResizeRedraw |
                 ControlStyles.SupportsTransparentBackColor, true);
        DoubleBuffered = true;
        BackColor = Color.Transparent;
        ForeColor = UiTheme.Text;
        Font = UiTheme.FontUi(9.6F);
        Cursor = Cursors.Hand;
    }

    public void SetItems(IEnumerable<ServerDropdownItem> newItems, int selectIdx)
    {
        items.Clear();
        items.AddRange(newItems);
        selectedIndex = (selectIdx >= 0 && selectIdx < items.Count) ? selectIdx : -1;
        hoverIndex = -1;
        ClampScroll();
        EnsureVisible(selectedIndex);
        Invalidate();
    }

    private float MaxScroll => Math.Max(0f, items.Count * ItemHeight - Height);

    private void ClampScroll()
    {
        scrollY = Math.Clamp(scrollY, 0f, MaxScroll);
    }

    private void EnsureVisible(int idx)
    {
        if (idx < 0 || idx >= items.Count) return;
        float top = idx * ItemHeight;
        float bot = top + ItemHeight;
        if (top < scrollY) scrollY = top;
        else if (bot > scrollY + Height) scrollY = bot - Height;
        ClampScroll();
    }

    private RectangleF GetThumbRect()
    {
        float max = MaxScroll;
        if (max <= 0f || Height <= 16) return RectangleF.Empty;
        float totalH = items.Count * (float)ItemHeight;
        float thumbH = Math.Max(28f, (Height / totalH) * (Height - 8f));
        float trackH = Height - 8f - thumbH;
        float thumbY = 4f + (scrollY / max) * trackH;
        return new RectangleF(Width - 7f, thumbY, 4.5f, thumbH);
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        ClampScroll();
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        if (MaxScroll <= 0f) return;
        float step = (e.Delta / 120f) * -36f;
        float next = Math.Clamp(scrollY + step, 0f, MaxScroll);
        if (Math.Abs(next - scrollY) > 0.1f)
        {
            scrollY = next;
            UpdateHoverAt(PointToClient(MousePosition));
            Invalidate();
        }
    }

    private void UpdateHoverAt(Point pt)
    {
        bool onScroll = MaxScroll > 0f && pt.X >= Width - 14;
        int nextHover = -1;
        if (!onScroll && pt.X >= 0 && pt.X < Width - 10 && pt.Y >= 0 && pt.Y < Height)
        {
            int idx = (int)((pt.Y + scrollY) / ItemHeight);
            if (idx >= 0 && idx < items.Count) nextHover = idx;
        }
        if (nextHover != hoverIndex || onScroll != hoverScroll)
        {
            hoverIndex = nextHover;
            hoverScroll = onScroll;
            Invalidate();
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (draggingThumb)
        {
            float max = MaxScroll;
            var thumb = GetThumbRect();
            float trackH = Math.Max(1f, Height - 8f - thumb.Height);
            float dy = e.Y - dragStartY;
            scrollY = Math.Clamp(dragStartScroll + (dy / trackH) * max, 0f, max);
            Invalidate();
            return;
        }
        UpdateHoverAt(e.Location);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        Focus();
        if (e.Button != MouseButtons.Left) return;

        if (MaxScroll > 0f && e.X >= Width - 14)
        {
            var thumb = GetThumbRect();
            if (e.Y >= thumb.Top - 6 && e.Y <= thumb.Bottom + 6)
            {
                draggingThumb = true;
                dragStartY = e.Y;
                dragStartScroll = scrollY;
            }
            else
            {
                float ratio = Math.Clamp((e.Y - 4f) / Math.Max(1f, Height - 8f), 0f, 1f);
                scrollY = ratio * MaxScroll;
                Invalidate();
            }
            return;
        }

        int idx = (int)((e.Y + scrollY - 6f) / ItemHeight);
        if (idx >= 0 && idx < items.Count)
        {
            var item = items[idx];
            if (item.IsGroupHeader)
            {
                int rightMargin = MaxScroll > 0f ? 12 : 4;
                int delX = Width - rightMargin - 26;
                int refX = Width - rightMargin - 52;
                if (e.X >= delX) GroupAction?.Invoke(item.SubId, "delete");
                else if (e.X >= refX) GroupAction?.Invoke(item.SubId, "refresh");
                else GroupAction?.Invoke(item.SubId, "toggle");
                return;
            }
            SelectedIndex = idx;
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (draggingThumb)
        {
            draggingThumb = false;
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (hoverIndex != -1 || hoverScroll)
        {
            hoverIndex = -1;
            hoverScroll = false;
            Invalidate();
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

        var clipRect = new RectangleF(0, 0, Width, Height);
        using var clipPath = UiTheme.RoundedRect(clipRect, 10f);
        var state = g.Save();
        g.SetClip(clipPath);

        Color cardBg = UiTheme.HasCustomBackground ? Color.FromArgb(198, UiTheme.Card) : UiTheme.Card;
        using (var bg = new SolidBrush(cardBg))
            g.FillRectangle(bg, ClientRectangle);

        if (items.Count == 0)
        {
            TextRenderer.DrawText(g, "Нет серверов", Font, ClientRectangle, UiTheme.TextMuted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            g.Restore(state);
            return;
        }

        const float topPad = 6f;
        int first = Math.Max(0, (int)((scrollY - topPad) / ItemHeight));
        int last = Math.Min(items.Count - 1, (int)((scrollY + Height) / ItemHeight) + 1);
        int rightMargin = MaxScroll > 0f ? 12 : 4;

        for (int i = first; i <= last; i++)
        {
            float y = topPad + i * ItemHeight - scrollY;
            var srv = items[i];

            if (srv.IsGroupHeader)
            {
                var grpRect = new RectangleF(4, y + 3, Width - 4 - rightMargin, ItemHeight - 6);
                using var gp = UiTheme.RoundedRect(grpRect, 8);
                using (var gFill = new SolidBrush(hoverIndex == i ? UiTheme.InputHover : UiTheme.InputBg))
                    g.FillPath(gFill, gp);
                using (var gPen = new Pen(UiTheme.CardBorder, 1f))
                    g.DrawPath(gPen, gp);

                string arrow = srv.Collapsed ? "▶" : "▼";
                using (var aFont = UiTheme.FontUi(7.8F, FontStyle.Bold))
                    TextRenderer.DrawText(g, arrow, aFont, new Rectangle(10, (int)y, 18, ItemHeight), UiTheme.Accent,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

                string rawSummary = OutlinedLabel.StripEmoji(srv.Summary ?? "").Trim();
                string rawName = OutlinedLabel.StripEmoji(srv.Name ?? "").Trim();
                string displayName = string.IsNullOrEmpty(rawName) ? "Подписка" : rawName;
                string metaText = "";

                if (!string.IsNullOrEmpty(rawSummary))
                {
                    int dotIdx = rawSummary.IndexOf('•');
                    string firstPart = (dotIdx > 0 ? rawSummary[..dotIdx] : rawSummary).Trim();
                    string restPart = dotIdx > 0 ? rawSummary[(dotIdx + 1)..].Trim() : "";

                    if ((displayName == "Основная подписка" || displayName == "Подписка") && !string.IsNullOrEmpty(firstPart))
                        displayName = firstPart;

                    if (!string.IsNullOrEmpty(restPart))
                        metaText = restPart;
                    else if (!string.Equals(rawSummary, displayName, StringComparison.OrdinalIgnoreCase))
                        metaText = rawSummary;
                }

                string title = $"{displayName} ({srv.ServerCount})";
                int btnZone = 58;
                int availW = Width - rightMargin - btnZone - 32;
                using (var tFont = UiTheme.FontDisplay(9.0F, FontStyle.Bold))
                {
                    if (!string.IsNullOrEmpty(metaText))
                    {
                        using var mFont = UiTheme.FontUi(8.0F);
                        int titleW = Math.Min(availW - 40, TextRenderer.MeasureText(g, title, tFont, new Size(availW, ItemHeight), TextFormatFlags.NoPadding).Width + 8);
                        TextRenderer.DrawText(g, title, tFont, new Rectangle(30, (int)y, titleW, ItemHeight), UiTheme.Text,
                            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                        int metaX = 30 + titleW + 4;
                        int metaW = Width - rightMargin - btnZone - metaX;
                        if (metaW > 36)
                        {
                            TextRenderer.DrawText(g, metaText, mFont, new Rectangle(metaX, (int)y, metaW, ItemHeight), UiTheme.TextMuted,
                                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                        }
                    }
                    else
                    {
                        TextRenderer.DrawText(g, title, tFont, new Rectangle(30, (int)y, availW, ItemHeight), UiTheme.Text,
                            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                    }
                }

                // Кнопки обновить (↻) и удалить (×) справа у группы
                using (var bFont = UiTheme.FontUi(9.5F, FontStyle.Bold))
                {
                    var rRef = new Rectangle(Width - rightMargin - 52, (int)y, 24, ItemHeight);
                    var rDel = new Rectangle(Width - rightMargin - 26, (int)y, 22, ItemHeight);
                    TextRenderer.DrawText(g, "↻", bFont, rRef, UiTheme.TextMuted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                    TextRenderer.DrawText(g, "×", bFont, rDel, UiTheme.TextMuted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                }
                continue;
            }

            var cardRect = new RectangleF(4, y + 2, Width - 4 - rightMargin, ItemHeight - 4);
            using var path = UiTheme.RoundedRect(cardRect, 9);

            bool selected = i == selectedIndex;
            bool hovered = i == hoverIndex && !selected;

            if (selected)
            {
                using var fill = new SolidBrush(Color.FromArgb(48, UiTheme.Accent));
                using var pen = new Pen(UiTheme.Accent, 1.3f);
                g.FillPath(fill, path);
                g.DrawPath(pen, path);
            }
            else if (hovered)
            {
                using var fill = new SolidBrush(UiTheme.InputHover);
                g.FillPath(fill, path);
            }

            var srv2 = items[i]; // уже есть var srv выше
            _ = srv2;
            int flagY = (int)MathF.Round(y + (ItemHeight - 16) / 2f);
            var flagRect = new Rectangle(14, flagY, 22, 16);
            UiTheme.DrawCountryFlag(g, flagRect, srv.CountryCode);

            string pingText = srv.PingMs > 0
                ? (srv.IsTcpOnly ? $"~{srv.PingMs} ms" : $"{srv.PingMs} ms")
                : (srv.PingMs == -1 ? "—" : "");

            int pingW = 0;
            if (pingText.Length > 0)
            {
                Color pCol;
                if (srv.PingMs < 0) pCol = UiTheme.TextMuted;
                else if (srv.IsTcpOnly) pCol = UiTheme.TextMuted;
                else if (srv.PingMs < 180) pCol = UiTheme.Success;
                else if (srv.PingMs < 380) pCol = UiTheme.Warning;
                else pCol = UiTheme.Danger;

                using var pFont = UiTheme.FontMono(8.8F, FontStyle.Bold);
                var sz = TextRenderer.MeasureText(g, pingText, pFont);
                pingW = sz.Width + 12;
                var pingRect = new Rectangle(Width - rightMargin - 12 - sz.Width, (int)y, sz.Width + 2, ItemHeight);
                TextRenderer.DrawText(g, pingText, pFont, pingRect, pCol, TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
            }

            int textX = flagRect.Right + 11;
            int textW = Math.Max(20, Width - rightMargin - 14 - pingW - textX);
            var textRect = new Rectangle(textX, (int)y, textW, ItemHeight);
            TextRenderer.DrawText(g, srv.Name, Font, textRect, UiTheme.Text,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }

        // Мягкое затухание сверху и снизу при скролле (без резких обрывов!)
        if (!UiTheme.HasCustomBackground)
        {
            if (scrollY > 2f)
            {
                var topFade = new RectangleF(0, 0, Width - 12, 16);
                using var tBr = new LinearGradientBrush(topFade, UiTheme.Card, Color.FromArgb(0, UiTheme.Card), 90f);
                g.FillRectangle(tBr, topFade);
            }
            if (scrollY < MaxScroll - 2f)
            {
                var botFade = new RectangleF(0, Height - 18, Width - 12, 18);
                using var bBr = new LinearGradientBrush(botFade, Color.FromArgb(0, UiTheme.Card), UiTheme.Card, 90f);
                g.FillRectangle(bBr, botFade);
            }
        }

        // Тонкий сглаженный скроллбар
        var thumb = GetThumbRect();
        if (!thumb.IsEmpty)
        {
            Color sbCol = draggingThumb || hoverScroll
                ? Color.FromArgb(180, UiTheme.TextMuted)
                : Color.FromArgb(95, UiTheme.TextMuted);
            using var sbPath = UiTheme.RoundedRect(thumb, 2.2f);
            using var sbBr = new SolidBrush(sbCol);
            g.FillPath(sbBr, sbPath);
        }

        g.Restore(state);
    }
}

public class SegmentedSwitch : Control
{
    private string[] options = Array.Empty<string>();
    private int selectedIndex;
    private int hoverIndex = -1;

    public string[] Options
    {
        get => options;
        set { options = value ?? Array.Empty<string>(); Invalidate(); }
    }

    public int SelectedIndex
    {
        get => selectedIndex;
        set
        {
            int next = Math.Clamp(value, 0, Math.Max(0, options.Length - 1));
            if (selectedIndex == next) return;
            selectedIndex = next;
            Invalidate();
            SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public event EventHandler SelectedIndexChanged;
    public event Action<string, string> GroupAction; // (subId, "toggle" | "refresh" | "delete")

    public SegmentedSwitch()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
        DoubleBuffered = true;
        Cursor = Cursors.Hand;
        Font = UiTheme.FontUi(8.8F, FontStyle.Bold);
        BackColor = Color.Transparent;
    }

    private int HitSegment(int x)
    {
        if (options.Length == 0 || Width <= 0) return -1;
        int idx = (int)(x / ((float)Width / options.Length));
        return Math.Clamp(idx, 0, options.Length - 1);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        int idx = HitSegment(e.X);
        if (idx != hoverIndex) { hoverIndex = idx; Invalidate(); }
        base.OnMouseMove(e);
    }

    protected override void OnMouseLeave(EventArgs e) { hoverIndex = -1; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        if (e.Button != MouseButtons.Left) return;
        int idx = HitSegment(e.X);
        if (idx >= 0) SelectedIndex = idx;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

        var outer = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
        using (var path = UiTheme.RoundedRect(outer, 9))
        using (var fill = new SolidBrush(UiTheme.InputBg))
        using (var pen = new Pen(UiTheme.CardBorder, 1f))
        {
            g.FillPath(fill, path);
            g.DrawPath(pen, path);
        }

        if (options.Length == 0) return;
        float segW = (Width - 6f) / options.Length;

        for (int i = 0; i < options.Length; i++)
        {
            var segRect = new RectangleF(3f + i * segW, 3f, segW, Height - 6f);
            if (i == selectedIndex)
            {
                using var p = UiTheme.RoundedRect(segRect, 7);
                using var br = new SolidBrush(UiTheme.AccentSolid);
                g.FillPath(br, p);
            }
            else if (i == hoverIndex)
            {
                using var p = UiTheme.RoundedRect(segRect, 7);
                using var br = new SolidBrush(Color.FromArgb(20, UiTheme.Text));
                g.FillPath(br, p);
            }

            Color fg = i == selectedIndex ? Color.White : (i == hoverIndex ? UiTheme.Text : UiTheme.TextMuted);
            TextRenderer.DrawText(g, options[i], Font, Rectangle.Round(segRect), fg,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }
    }
}

public class SpeedSparkline : Control
{
    private const int MaxPoints = 32;
    private readonly List<double> downHistory = new();
    private readonly List<double> upHistory = new();

    public SpeedSparkline()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
        DoubleBuffered = true;
        BackColor = Color.Transparent;
        for (int i = 0; i < MaxPoints; i++) { downHistory.Add(0); upHistory.Add(0); }
    }

    public void PushSample(double downBps, double upBps)
    {
        downHistory.Add(Math.Max(0, downBps));
        upHistory.Add(Math.Max(0, upBps));
        while (downHistory.Count > MaxPoints) downHistory.RemoveAt(0);
        while (upHistory.Count > MaxPoints) upHistory.RemoveAt(0);
        Invalidate();
    }

    public void Reset()
    {
        for (int i = 0; i < MaxPoints; i++) { downHistory[i] = 0; upHistory[i] = 0; }
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

        var rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
        using var path = UiTheme.RoundedRect(rect, 9);
        using (var bg = new SolidBrush(UiTheme.InputBg))
        using (var pen = new Pen(UiTheme.CardBorder, 1f))
        {
            g.FillPath(bg, path);
            g.DrawPath(pen, path);
        }

        // Тонкая пунктирная направляющая по центру
        using (var gridPen = new Pen(Color.FromArgb(45, UiTheme.TextMuted), 1f) { DashStyle = DashStyle.Dot })
            g.DrawLine(gridPen, 10, Height / 2f, Width - 10, Height / 2f);

        double peak = Math.Max(downHistory.Max(), upHistory.Max());
        if (peak < 1.0)
        {
            using var fnt = UiTheme.FontUi(8F);
            TextRenderer.DrawText(g, "График трафика", fnt, ClientRectangle, UiTheme.TextMuted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            return;
        }

        var state = g.Save();
        g.SetClip(path);
        double maxVal = Math.Max(1024 * 64, peak * 1.18);
        DrawSeries(g, upHistory, maxVal, UiTheme.Accent, 28);
        DrawSeries(g, downHistory, maxVal, UiTheme.Success, 58);
        g.Restore(state);
    }

    private void DrawSeries(Graphics g, List<double> data, double maxVal, Color col, int fillAlpha)
    {
        if (data.Count < 2 || Width < 20 || Height < 14) return;
        float padX = 8f, padY = 7f;
        float w = Width - padX * 2;
        float h = Height - padY * 2;

        var pts = new PointF[data.Count];
        for (int i = 0; i < data.Count; i++)
        {
            float x = padX + (i / (float)(data.Count - 1)) * w;
            float ratio = (float)Math.Clamp(data[i] / maxVal, 0.0, 1.0);
            float y = padY + h - ratio * h;
            pts[i] = new PointF(x, y);
        }

        using var area = new GraphicsPath();
        area.AddLine(pts[0].X, Height - padY, pts[0].X, pts[0].Y);
        area.AddCurve(pts, 0.35f);
        area.AddLine(pts[^1].X, pts[^1].Y, pts[^1].X, Height - padY);
        area.CloseFigure();

        using (var br = new LinearGradientBrush(new RectangleF(0, 0, Width, Height),
            Color.FromArgb(fillAlpha, col), Color.FromArgb(4, col), 90f))
            g.FillPath(br, area);

        using var linePen = new Pen(col, 1.6f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        g.DrawCurve(linePen, pts, 0.35f);
    }
}

public class OutlinedLabel : Control
{
    public ContentAlignment TextAlign { get; set; } = ContentAlignment.MiddleLeft;
    public bool AutoEllipsis { get; set; } = true;

    public OutlinedLabel()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
        DoubleBuffered = true;
        BackColor = Color.Transparent;
        ForeColor = UiTheme.Text;
        Font = UiTheme.FontUi(9F);
    }

    protected override void OnTextChanged(EventArgs e)
    {
        base.OnTextChanged(e);
        Invalidate();
    }

    public static string StripEmoji(string raw)
    {
        if (string.IsNullOrEmpty(raw)) return "";
        var sb = new System.Text.StringBuilder(raw.Length);
        for (int i = 0; i < raw.Length; i++)
        {
            if (char.IsSurrogate(raw[i])) continue;
            if (raw[i] == '\uFE0F' || raw[i] == '\u200D') continue;
            sb.Append(raw[i]);
        }
        return sb.ToString().Trim();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        if (string.IsNullOrEmpty(Text)) return;
        var g = e.Graphics;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

        string clean = StripEmoji(Text);
        if (clean.Length == 0) return;

        TextFormatFlags flags = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine;
        if (AutoEllipsis) flags |= TextFormatFlags.EndEllipsis;
        flags |= TextAlign switch
        {
            ContentAlignment.MiddleRight or ContentAlignment.TopRight or ContentAlignment.BottomRight => TextFormatFlags.Right,
            ContentAlignment.MiddleCenter or ContentAlignment.TopCenter or ContentAlignment.BottomCenter => TextFormatFlags.HorizontalCenter,
            _ => TextFormatFlags.Left
        };

        Color outlineCol = UiTheme.IsDark ? Color.FromArgb(10, 12, 18) : Color.FromArgb(255, 255, 255);
        var baseRect = new Rectangle(1, 0, Math.Max(1, Width - 2), Height);

        // Чёткая 8-сторонняя обводка (не съедает толщину букв на мелких шрифтах!)
        for (int ox = -1; ox <= 1; ox++)
        {
            for (int oy = -1; oy <= 1; oy++)
            {
                if (ox == 0 && oy == 0) continue;
                var r = new Rectangle(baseRect.X + ox, baseRect.Y + oy, baseRect.Width, baseRect.Height);
                TextRenderer.DrawText(g, clean, Font, r, outlineCol, flags);
            }
        }
        TextRenderer.DrawText(g, clean, Font, baseRect, ForeColor, flags);
    }
}

public class ModernSlider : Control
{
    private int min = 15;
    private int max = 85;
    private int value = 55;
    private bool dragging;

    public int Minimum { get => min; set { min = value; Invalidate(); } }
    public int Maximum { get => max; set { max = value; Invalidate(); } }
    public int Value
    {
        get => value;
        set
        {
            int next = Math.Clamp(value, min, max);
            if (this.value == next) return;
            this.value = next;
            Invalidate();
            ValueChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public event EventHandler ValueChanged;

    public ModernSlider()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
        DoubleBuffered = true;
        Cursor = Cursors.Hand;
        BackColor = Color.Transparent;
        Font = UiTheme.FontMono(8.8F, FontStyle.Bold);
    }

    private void SetFromX(int x)
    {
        int trackLeft = 10;
        int trackRight = Math.Max(trackLeft + 20, Width - 48);
        float ratio = Math.Clamp((x - trackLeft) / (float)(trackRight - trackLeft), 0f, 1f);
        Value = min + (int)MathF.Round(ratio * (max - min));
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button == MouseButtons.Left) { dragging = true; Capture = true; SetFromX(e.X); }
    }
    protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); if (dragging) SetFromX(e.X); }
    protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); dragging = false; Capture = false; }
    protected override void OnMouseCaptureChanged(EventArgs e) { base.OnMouseCaptureChanged(e); dragging = false; }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

        int trackLeft = 10;
        int trackRight = Math.Max(trackLeft + 20, Width - 48);
        int trackW = trackRight - trackLeft;
        float cy = Height / 2f;

        using (var bgPath = UiTheme.RoundedRect(new RectangleF(trackLeft, cy - 3f, trackW, 6f), 3f))
        using (var bgBr = new SolidBrush(UiTheme.InputBg))
        using (var bgPen = new Pen(UiTheme.CardBorder, 1f))
        {
            g.FillPath(bgBr, bgPath);
            g.DrawPath(bgPen, bgPath);
        }

        float ratio = (value - min) / (float)Math.Max(1, max - min);
        float fillW = Math.Max(6f, ratio * trackW);
        using (var fillPath = UiTheme.RoundedRect(new RectangleF(trackLeft, cy - 3f, fillW, 6f), 3f))
        using (var fillBr = new SolidBrush(UiTheme.AccentSolid))
            g.FillPath(fillBr, fillPath);

        float kx = trackLeft + ratio * trackW;
        using (var kGlow = new SolidBrush(Color.FromArgb(55, UiTheme.Accent)))
            g.FillEllipse(kGlow, kx - 10, cy - 10, 20, 20);
        using (var kBr = new SolidBrush(Color.White))
            g.FillEllipse(kBr, kx - 7, cy - 7, 14, 14);

        var valRect = new Rectangle(trackRight + 8, 0, Width - trackRight - 8, Height);
        TextRenderer.DrawText(g, $"{value}%", Font, valRect, UiTheme.Text,
            TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
    }
}
