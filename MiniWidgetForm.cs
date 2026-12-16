using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Runtime.InteropServices;

namespace ShieldNet;

public class MiniWidgetForm : Form
{
    private const int WS_EX_LAYERED = 0x80000;
    private const int WS_EX_TOOLWINDOW = 0x80;
    private const byte AC_SRC_OVER = 0x00;
    private const byte AC_SRC_ALPHA = 0x01;
    private const int ULW_ALPHA = 0x02;
    private const int Pad = 8; // Отступ под мягкую тень

    [StructLayout(LayoutKind.Sequential)] private struct POINT { public int x, y; }
    [StructLayout(LayoutKind.Sequential)] private struct SIZE { public int cx, cy; }
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    private struct BLENDFUNCTION
    {
        public byte BlendOp, BlendFlags, SourceConstantAlpha, AlphaFormat;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UpdateLayeredWindow(IntPtr hwnd, IntPtr hdcDst, ref POINT pptDst,
        ref SIZE psize, IntPtr hdcSrc, ref POINT pptSrc, int crKey, ref BLENDFUNCTION pblend, int dwFlags);
    [DllImport("user32.dll")] private static extern IntPtr GetDC(IntPtr hWnd);
    [DllImport("user32.dll")] private static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);
    [DllImport("gdi32.dll")] private static extern IntPtr CreateCompatibleDC(IntPtr hDC);
    [DllImport("gdi32.dll")] private static extern bool DeleteDC(IntPtr hdc);
    [DllImport("gdi32.dll")] private static extern IntPtr SelectObject(IntPtr hdc, IntPtr hObject);
    [DllImport("gdi32.dll")] private static extern bool DeleteObject(IntPtr hObject);

    private bool connected;
    private bool connecting;
    private string serverName = "ShieldNet";
    private string countryCode = "";
    private string subLine = "Отключено";

    private bool dragging;
    private Point dragOffset;
    private int hoverBtn; // 0 = нет, 1 = питание, 2 = развернуть, 3 = закрыть

    public event Action ToggleRequested;
    public event Action OpenMainRequested;
    public event Action CloseWidgetRequested;

    public MiniWidgetForm()
    {
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
        ClientSize = new Size(356, 94);

        var wa = Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(0, 0, 1280, 720);
        Location = new Point(wa.Right - Width - 18, wa.Bottom - Height - 18);
    }

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= WS_EX_LAYERED | WS_EX_TOOLWINDOW;
            return cp;
        }
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        RenderLayered();
    }

    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        if (Visible) RenderLayered();
    }

    public new void Invalidate()
    {
        if (Visible && IsHandleCreated) RenderLayered();
    }

    public void UpdateState(bool isConnected, bool isConnecting, string srvName, string cc, string speedOrStatus)
    {
        connected = isConnected;
        connecting = isConnecting;
        serverName = string.IsNullOrWhiteSpace(srvName) ? "ShieldNet" : srvName;
        countryCode = cc ?? "";
        subLine = string.IsNullOrWhiteSpace(speedOrStatus) ? (isConnected ? "Подключено" : "Отключено") : speedOrStatus;
        if (Visible && IsHandleCreated) RenderLayered();
    }

    private Rectangle PowerRect => new(Pad + 14, Pad + 16, 46, 46);
    private Rectangle OpenRect => new(Width - Pad - 62, Pad + 24, 24, 28);
    private Rectangle CloseRect => new(Width - Pad - 34, Pad + 24, 24, 28);

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left) return;
        if (PowerRect.Contains(e.Location) || OpenRect.Contains(e.Location) || CloseRect.Contains(e.Location))
            return;
        dragging = true;
        dragOffset = e.Location;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (dragging)
        {
            Location = new Point(Left + e.X - dragOffset.X, Top + e.Y - dragOffset.Y);
            return;
        }
        int next = PowerRect.Contains(e.Location) ? 1 : (OpenRect.Contains(e.Location) ? 2 : (CloseRect.Contains(e.Location) ? 3 : 0));
        if (next != hoverBtn)
        {
            hoverBtn = next;
            Cursor = hoverBtn > 0 ? Cursors.Hand : Cursors.SizeAll;
            RenderLayered();
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (dragging) { dragging = false; return; }
        if (e.Button != MouseButtons.Left) return;

        if (PowerRect.Contains(e.Location)) ToggleRequested?.Invoke();
        else if (OpenRect.Contains(e.Location)) OpenMainRequested?.Invoke();
        else if (CloseRect.Contains(e.Location)) CloseWidgetRequested?.Invoke();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (hoverBtn != 0) { hoverBtn = 0; Cursor = Cursors.Default; RenderLayered(); }
    }

    private void RenderLayered()
    {
        if (Width <= 0 || Height <= 0 || IsDisposed) return;

        using var bmp = new Bitmap(Width, Height, PixelFormat.Format32bppPArgb);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            g.Clear(Color.Transparent);

            var cardRect = new RectangleF(Pad, Pad, Width - Pad * 2, Height - Pad * 2);

            // Мягкая многослойная внешняя тень (без пиксельных лесенок!)
            for (int s = 5; s >= 1; s--)
            {
                var sr = new RectangleF(cardRect.X - s * 0.8f, cardRect.Y + s * 0.9f, cardRect.Width + s * 1.6f, cardRect.Height + s * 1.2f);
                using var sp = UiTheme.RoundedRect(sr, 18f + s);
                using var sbr = new SolidBrush(Color.FromArgb(18 - s * 2, 0, 0, 0));
                g.FillPath(sbr, sp);
            }

            using var path = UiTheme.RoundedRect(cardRect, 17f);
            if (CustomSkin.WidgetBgImage != null)
            {
                var st = g.Save();
                g.SetClip(path);
                g.DrawImage(CustomSkin.WidgetBgImage, cardRect);
                using var dim = new SolidBrush(Color.FromArgb(145, 10, 12, 18));
                g.FillPath(dim, path);
                g.Restore(st);
            }
            else
            {
                Color cTop = UiTheme.IsDark ? Color.FromArgb(242, 26, 30, 40) : Color.FromArgb(245, 255, 255, 255);
                Color cBot = UiTheme.IsDark ? Color.FromArgb(242, 18, 21, 29) : Color.FromArgb(245, 241, 245, 249);
                using var bgBr = new LinearGradientBrush(cardRect, cTop, cBot, 90f);
                g.FillPath(bgBr, path);
            }

            // Тонкий верхний стеклянный блик + обводка
            var clipState = g.Save();
            g.SetClip(path);
            using (var hiPen = new Pen(Color.FromArgb(UiTheme.IsDark ? 36 : 120, Color.White), 1.1f))
                g.DrawLine(hiPen, cardRect.X + 16, cardRect.Y + 1f, cardRect.Right - 16, cardRect.Y + 1f);
            g.Restore(clipState);

            Color borderCol = connected
                ? Color.FromArgb(190, UiTheme.Success)
                : Color.FromArgb(180, UiTheme.CardBorder);
            using (var borderPen = new Pen(borderCol, 1.3f))
                g.DrawPath(borderPen, path);

            // Кнопка питания слева с мягким внешним свечением
            var pr = PowerRect;
            if (connected || hoverBtn == 1)
            {
                var auraR = new RectangleF(pr.X - 4, pr.Y - 4, pr.Width + 8, pr.Height + 8);
                using var auraBr = new SolidBrush(Color.FromArgb(45, connected ? UiTheme.Success : UiTheme.Accent));
                g.FillEllipse(auraBr, auraR);
            }

            Image customPwr = connected ? CustomSkin.PowerOnImage : CustomSkin.PowerOffImage;
            if (customPwr != null)
            {
                using var cp = new GraphicsPath();
                cp.AddEllipse(pr);
                var st = g.Save();
                g.SetClip(cp);
                g.DrawImage(customPwr, pr);
                if (hoverBtn == 1)
                {
                    using var hi = new SolidBrush(Color.FromArgb(30, 255, 255, 255));
                    g.FillEllipse(hi, pr);
                }
                g.Restore(st);
                using var pPen = new Pen(connected ? UiTheme.Success : (hoverBtn == 1 ? UiTheme.Accent : UiTheme.CardBorder), 1.5f);
                g.DrawEllipse(pPen, pr);
            }
            else
            {
                Color pwrBg = connecting
                    ? UiTheme.Warning
                    : (connected ? UiTheme.SuccessSolid : (hoverBtn == 1 ? UiTheme.AccentSolid : UiTheme.InputBg));
                using (var pBr = new SolidBrush(pwrBg))
                    g.FillEllipse(pBr, pr);
                using (var pPen = new Pen(connected ? UiTheme.Success : (hoverBtn == 1 ? UiTheme.Accent : UiTheme.CardBorder), 1.3f))
                    g.DrawEllipse(pPen, pr);

                float cx = pr.X + pr.Width / 2f, cy = pr.Y + pr.Height / 2f;
                using var icPen = new Pen(connected || hoverBtn == 1 ? Color.White : UiTheme.Text, 2.3f)
                { StartCap = LineCap.Round, EndCap = LineCap.Round };
                g.DrawArc(icPen, cx - 8, cy - 7, 16, 16, -50, 280);
                g.DrawLine(icPen, cx, cy - 9, cx, cy - 1);
            }

            // Флаг + название сервера + статус/скорость
            int textX = Pad + 72;
            if (!string.IsNullOrEmpty(countryCode))
            {
                UiTheme.DrawCountryFlag(g, new Rectangle(textX, Pad + 17, 21, 15), countryCode);
                textX += 29;
            }
            int rightBtnsX = Width - Pad - 68;
            int maxTextW = Math.Max(40, rightBtnsX - textX);
            using (var titleFont = UiTheme.FontDisplay(10F, FontStyle.Bold))
                TextRenderer.DrawText(g, serverName, titleFont, new Rectangle(textX, Pad + 13, maxTextW, 22), UiTheme.Text,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

            // Статус-пилюля / скорость на нижней строке с хорошим отступом
            Color dotCol = connected ? UiTheme.Success : (connecting ? UiTheme.Warning : UiTheme.TextMuted);
            using (var dotBr = new SolidBrush(dotCol))
                g.FillEllipse(dotBr, Pad + 73, Pad + 48, 7, 7);

            using (var subFont = UiTheme.FontMono(8.4F))
                TextRenderer.DrawText(g, subLine, subFont, new Rectangle(Pad + 86, Pad + 41, rightBtnsX - (Pad + 86), 22),
                    connected ? UiTheme.Success : UiTheme.TextMuted,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

            // Тонкий разделитель перед кнопками
            using (var divPen = new Pen(Color.FromArgb(90, UiTheme.CardBorder), 1f))
                g.DrawLine(divPen, rightBtnsX - 2, Pad + 18, rightBtnsX - 2, Height - Pad - 18);

            // Кнопки справа в скруглённых пилюлях
            void DrawMiniBtn(Rectangle r, string sym, bool isHover, Color hoverCol)
            {
                if (isHover)
                {
                    using var bp = UiTheme.RoundedRect(r, 7f);
                    using var bbr = new SolidBrush(Color.FromArgb(35, hoverCol));
                    g.FillPath(bbr, bp);
                }
                using var bf = UiTheme.FontUi(10.5F, FontStyle.Bold);
                TextRenderer.DrawText(g, sym, bf, r, isHover ? hoverCol : UiTheme.TextMuted,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }

            DrawMiniBtn(OpenRect, "↗", hoverBtn == 2, UiTheme.Accent);
            DrawMiniBtn(CloseRect, "×", hoverBtn == 3, UiTheme.Danger);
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
}
