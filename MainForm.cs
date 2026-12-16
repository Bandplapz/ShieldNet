using System.Collections.Concurrent;
using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Win32;

namespace ShieldNet;

public class MainForm : Form
{
    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        TypeInfoResolver = new System.Text.Json.Serialization.Metadata.DefaultJsonTypeInfoResolver()
    };

    private readonly ToolTip tip = new();
    private readonly NotifyIcon tray = new();
    private ToolStripMenuItem trayToggle, trayServersMenu, trayWidgetItem;
    private Icon iconOffline, iconOnline;

    private Panel sidebarPanel;
    private readonly SidebarNavButton[] navButtons = new SidebarNavButton[4];
    private readonly Panel[] pages = new Panel[4];

    // Главная (в стиле Happ): список серверов + панель питания
    private RoundedTextBox txtLink, txtSearch;
    private OutlinedLabel lblSubInfo, lblGifts;
    private Label lblSelectedTitle, lblSpeedIp;
    private ServerListView lstServers;
    private ModernButton btnLoad, btnClip, btnPing, btnAuto, btnSpeedTest;
    private PowerButton btnPower;
    private SpeedSparkline sparkline;
    private SegmentedSwitch swEngine, swRoute;
    private StatusBanner statusBanner;
    private Panel pnlSelectedFlag;

    // Вкладка 1: Маршрутизация
    private readonly List<ModernToggle> srvChecks = new();
    private ModernToggle chkAds;
    private RoundedTextBox txtProxyDom, txtDirectDom, txtProxyProc, txtDirectProc;

    // Вкладка 2: Настройки
    private ModernToggle tglAutoStart, tglAutoStartAdmin, tglStartMinimized, tglAutoConnect;
    private ModernToggle tglFailover, tglKillSwitch, tglToasts, tglSnow, tglRain, tglSounds, tglWidget;
    private ModernComboBox cmbTheme;
    private ModernButton btnPickBg, btnClearBg;
    private ModernSlider sldBgDim;
    private SegmentedSwitch swSettingsTab;
    private Panel pnlSettingsMain, pnlSettingsCustom;
    private RoundedTextBox txtSkinFolder, txtGithubRepo;
    private Label lblAdminState, lblAutoStartInfo, lblSkinStatus;
    private ModernButton btnRestartAdmin, btnCheckUpdate;
    private StatusBanner settingsBanner;
    private SnowOverlayForm snowOverlay;
    private MiniWidgetForm miniWidget;
    private GiftClickFilter giftFilter;
    private BackgroundEngine bgEngine;
    private int bgDimAlpha = 140; // ~55% затемнение

    // Вкладка 3: Логи
    private TextBox txtLogs;

    private Process coreProcess;
    private bool connected;
    private bool busy;
    private bool stopping;
    private bool exiting;
    private bool syncingSettings;
    private bool allowShow = true;
    private string activeEngine = "xray";
    private string subSummary = "";
    private string currentExternalIp = "";
    private string selectedLink = "";
    private int activeApiPort;
    private int activeHttpPort;
    private int failoverFails;
    private long lastUpBytes, lastDownBytes;
    private DateTime lastStatsTime;
    private CancellationTokenSource speedTestCts;
    private List<ServerItem> servers = new();
    private List<SubscriptionProfile> subscriptions = new();

    private readonly ConcurrentQueue<string> logQueue = new();
    private readonly System.Windows.Forms.Timer logFlushTimer = new() { Interval = 80 };
    private readonly System.Windows.Forms.Timer statsTimer = new() { Interval = 1200 };
    private readonly System.Windows.Forms.Timer healthTimer = new() { Interval = 15000 };

    private const int HOTKEY_ID = 0x534E;
    private const int WM_HOTKEY = 0x0312;
    private const uint MOD_ALT = 0x0001;
    private const uint MOD_CONTROL = 0x0002;

    [DllImport("user32.dll")]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll")]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    private static string AppDir => AppContext.BaseDirectory;
    private static string PathIn(string name) => Path.Combine(AppDir, name);
    private static string ExePath => Environment.ProcessPath ?? Application.ExecutablePath;

    public MainForm(bool startMinimized = false)
    {
        allowShow = !startMinimized;

        Text = "ShieldNet";
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        Font = UiTheme.FontUi(9.5F);
        BackColor = UiTheme.Bg;
        ForeColor = UiTheme.Text;
        ClientSize = new Size(920, 640);
        DoubleBuffered = true;

        iconOffline = UiTheme.CreateShieldIcon(false);
        iconOnline = UiTheme.CreateShieldIcon(true);
        Icon = iconOffline;

        BuildUi();
        BuildTray();
        bgEngine = new BackgroundEngine(this);
        bgEngine.SetTargetSize(ClientSize.Width, ClientSize.Height);
        snowOverlay = new SnowOverlayForm(this);
        miniWidget = new MiniWidgetForm();
        miniWidget.ToggleRequested += async () => await ToggleVpnAsync();
        miniWidget.OpenMainRequested += ShowFromTray;
        miniWidget.CloseWidgetRequested += () =>
        {
            if (tglWidget != null) tglWidget.Checked = false;
        };
        giftFilter = new GiftClickFilter(this);
        Application.AddMessageFilter(giftFilter);
        Core.SetKillSwitchFirewall(false, AppDir);
        LoadState();
        SyncAutoStartFromSystem();

        logFlushTimer.Tick += (_, _) => FlushLogs();
        logFlushTimer.Start();
        statsTimer.Tick += async (_, _) => await PollTrafficStatsAsync();
        healthTimer.Tick += async (_, _) => await CheckTunnelHealthAsync();

        SystemEvents.SessionEnding += OnSessionEnding;

        if (tglAutoConnect.Checked && servers.Count > 0)
        {
            var autoTimer = new System.Windows.Forms.Timer { Interval = 250 };
            autoTimer.Tick += async (_, _) =>
            {
                autoTimer.Stop();
                autoTimer.Dispose();
                if (!connected && !exiting) await StartVpnAsync();
            };
            autoTimer.Start();
        }

        if (!string.IsNullOrWhiteSpace(txtGithubRepo?.Text))
        {
            var updTimer = new System.Windows.Forms.Timer { Interval = 4500 };
            updTimer.Tick += async (_, _) =>
            {
                updTimer.Stop();
                updTimer.Dispose();
                if (!exiting) await CheckGitHubUpdatesAsync(silent: true);
            };
            updTimer.Start();
        }
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        if (bgEngine != null && bgEngine.HasMedia)
        {
            using (var baseBr = new SolidBrush(UiTheme.Bg))
                e.Graphics.FillRectangle(baseBr, ClientRectangle);
            bgEngine.PaintBackground(e.Graphics, ClientRectangle, bgDimAlpha);
            return;
        }
        base.OnPaintBackground(e);
    }

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= 0x02000000; // WS_EX_COMPOSITED — плавная композиция прозрачных панелей без мерцания
            return cp;
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        UiTheme.EnableDarkTitleBar(Handle);
        try { RegisterHotKey(Handle, HOTKEY_ID, MOD_CONTROL | MOD_ALT, (uint)Keys.V); } catch { }
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WM_HOTKEY && m.WParam.ToInt32() == HOTKEY_ID)
        {
            _ = ToggleVpnAsync();
            return;
        }
        base.WndProc(ref m);
    }

    protected override void SetVisibleCore(bool value)
    {
        if (!allowShow)
        {
            value = false;
            if (!IsHandleCreated) CreateHandle();
        }
        base.SetVisibleCore(value);
    }

    private void OnSessionEnding(object sender, SessionEndingEventArgs e)
    {
        try { StopVpn(); } catch { }
    }

    // ---------- Построение UI (Happ-стиль: сайдбар + 2 панели) ----------
    private T Add<T>(Control parent, T c, int x, int y, int w, int h) where T : Control
    {
        c.SetBounds(x, y, w, h);
        parent.Controls.Add(c);
        return c;
    }

    private Label FieldLabel(Control parent, string text, int x, int y, int w = 560) =>
        Add(parent, new Label
        {
            Text = text,
            Tag = "muted",
            ForeColor = UiTheme.TextMuted,
            BackColor = Color.Transparent,
            Font = UiTheme.FontUi(9F),
            AutoSize = false
        }, x, y, w, 19);

    private OutlinedLabel SectionTitle(Control parent, string text, int x, int y, int w = 560) =>
        Add(parent, new OutlinedLabel
        {
            Text = text,
            Tag = "title",
            ForeColor = UiTheme.Text,
            Font = UiTheme.FontDisplay(11.5F, FontStyle.Bold)
        }, x, y, w, 28);

    private void BuildUi()
    {
        // --- Левый узкий сайдбар ---
        sidebarPanel = Add(this, new BufferedPanel { BackColor = Color.Transparent }, 0, 0, 64, ClientSize.Height);
        sidebarPanel.Paint += SidebarPanel_Paint;

        var navDefs = new[]
        {
            (SidebarIcon.Globe, "Подключение и серверы"),
            (SidebarIcon.Route, "Маршрутизация"),
            (SidebarIcon.Settings, "Настройки и кастомизация"),
            (SidebarIcon.Logs, "Логи ядра")
        };
        for (int i = 0; i < 4; i++)
        {
            int idx = i;
            var btn = Add(sidebarPanel, new SidebarNavButton
            {
                IconType = navDefs[i].Item1,
                Active = i == 0
            }, 5, 72 + i * 54, 54, 44);
            btn.Click += (_, _) => SwitchPage(idx);
            tip.SetToolTip(btn, navDefs[i].Item2);
            navButtons[i] = btn;
        }

        var btnTraySide = Add(sidebarPanel, new SidebarNavButton { IconType = SidebarIcon.Tray }, 5, ClientSize.Height - 104, 54, 44);
        btnTraySide.Click += (_, _) => MinimizeToTray();
        tip.SetToolTip(btnTraySide, "Свернуть в трей");

        var btnExitSide = Add(sidebarPanel, new SidebarNavButton { IconType = SidebarIcon.Exit }, 5, ClientSize.Height - 54, 54, 44);
        btnExitSide.Click += (_, _) => ExitApp();
        tip.SetToolTip(btnExitSide, "Выйти полностью");

        // --- Контейнеры страниц справа от сайдбара ---
        for (int i = 0; i < 4; i++)
        {
            pages[i] = Add(this, new BufferedPanel
            {
                Tag = "page",
                BackColor = Color.Transparent,
                Visible = i == 0
            }, 64, 0, ClientSize.Width - 64, ClientSize.Height);
        }

        BuildMainSplitPage(pages[0]);
        BuildRoutingPage(pages[1]);
        BuildSettingsPage(pages[2]);
        BuildLogsPage(pages[3]);
    }

    private void SidebarPanel_Paint(object sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        if (CustomSkin.SidebarImage != null)
        {
            g.DrawImage(CustomSkin.SidebarImage, sidebarPanel.ClientRectangle);
            using var dim = new SolidBrush(Color.FromArgb(120, 10, 12, 18));
            g.FillRectangle(dim, sidebarPanel.ClientRectangle);
        }
        else
        {
            Color sideBg = UiTheme.HasCustomBackground ? Color.FromArgb(200, UiTheme.HeaderBg) : UiTheme.HeaderBg;
            using var bg = new SolidBrush(sideBg);
            g.FillRectangle(bg, sidebarPanel.ClientRectangle);
        }
        using (var sep = new Pen(UiTheme.CardBorder, 1f))
            g.DrawLine(sep, sidebarPanel.Width - 1, 0, sidebarPanel.Width - 1, sidebarPanel.Height);

        if (CustomSkin.LogoImage != null)
        {
            var lr = new RectangleF(15, 16, 34, 34);
            using var lp = UiTheme.RoundedRect(lr, 8f);
            var st = g.Save();
            g.SetClip(lp);
            g.DrawImage(CustomSkin.LogoImage, lr);
            g.Restore(st);
        }
        else
        {
            UiTheme.DrawShieldEmblem(g, new RectangleF(16, 16, 32, 34), connected);
        }
    }

    private void SwitchPage(int idx)
    {
        for (int i = 0; i < 4; i++)
        {
            pages[i].Visible = i == idx;
            navButtons[i].Active = i == idx;
            navButtons[i].Invalidate();
        }
        if (idx == 2) RefreshSettingsInfo();
    }

    private void BuildMainSplitPage(Panel p)
    {
        // === ЛЕВАЯ КОЛОНКА: СЕРВЕРЫ (x=18..448, w=430) ===
        SectionTitle(p, "Серверы", 20, 16, 100);
        lblSubInfo = Add(p, new OutlinedLabel
        {
            Text = "",
            Tag = "muted",
            ForeColor = UiTheme.TextMuted,
            Font = UiTheme.FontUi(8.8F),
            TextAlign = ContentAlignment.MiddleRight,
            AutoEllipsis = true
        }, 120, 18, 328, 22);

        txtSearch = Add(p, new RoundedTextBox { Placeholder = "Поиск сервера..." }, 18, 52, 272, 36);
        txtSearch.Inner.TextChanged += (_, _) => PopulateServerList();

        btnPing = Add(p, new ModernButton { Text = "Пинг", Style = ModernButtonStyle.Secondary }, 298, 52, 72, 36);
        btnPing.Click += async (_, _) => await OnPing();
        tip.SetToolTip(btnPing, "Проверить реальную задержку через туннель");

        btnAuto = Add(p, new ModernButton { Text = "Авто", Style = ModernButtonStyle.Secondary }, 376, 52, 72, 36);
        btnAuto.Click += async (_, _) => await OnAutoFastest();
        tip.SetToolTip(btnAuto, "Найти самый быстрый сервер и подключиться");

        var listCard = Add(p, new RoundedCard(), 18, 98, 430, 444);
        lstServers = Add(listCard, new ServerListView(), 4, 6, 422, 432);
        lstServers.SelectedIndexChanged += async (_, _) => await OnServerListSelectionChanged();
        lstServers.GroupAction += async (subId, act) => await OnSubscriptionGroupAction(subId, act);

        txtLink = Add(p, new RoundedTextBox { Placeholder = "Добавить подписку (https://) или ключ..." }, 18, 554, 260, 36);
        txtLink.Inner.KeyDown += async (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                if (btnLoad.Enabled) await OnLoad();
            }
        };
        btnLoad = Add(p, new ModernButton { Text = "+ Добавить", Style = ModernButtonStyle.Secondary }, 286, 554, 94, 36);
        btnLoad.Click += async (_, _) => await OnLoad();

        btnClip = Add(p, new ModernButton { Text = "Буфер", Style = ModernButtonStyle.Secondary }, 386, 554, 62, 36);
        btnClip.Click += async (_, _) => await OnPasteFromClipboard();
        tip.SetToolTip(btnClip, "Вставить ссылку/ключ из буфера и добавить подписку");

        lblSubInfo.Text = "Ctrl+Alt+V — быстрый старт";

        // === ПРАВАЯ КОЛОНКА: ПОДКЛЮЧЕНИЕ И ПИТАНИЕ (x=464..838, w=374) ===
        var rightCard = Add(p, new RoundedCard(), 464, 16, 374, 574);

        btnSpeedTest = Add(rightCard, new ModernButton
        {
            Text = "Спидтест",
            Style = ModernButtonStyle.Secondary,
            Font = UiTheme.FontUi(8.6F, FontStyle.Bold)
        }, 18, 14, 96, 28);
        btnSpeedTest.Click += async (_, _) => await OnSpeedTestAsync();
        tip.SetToolTip(btnSpeedTest, "Измерить скорость скачивания выбранного сервера (Мбит/с)");

        bool isAdmin = Core.IsAdmin();
        var admLbl = Add(rightCard, new Label
        {
            Text = isAdmin ? "ADMIN • TUN" : "USER MODE",
            ForeColor = isAdmin ? UiTheme.Success : UiTheme.TextMuted,
            BackColor = Color.Transparent,
            Font = UiTheme.FontMono(8.5F, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleRight,
            AutoSize = false
        }, 210, 16, 146, 22);
        if (isAdmin) admLbl.Tag = null;
        else admLbl.Tag = "muted";

        btnPower = Add(rightCard, new PowerButton(), 111, 56, 152, 152);
        btnPower.Click += async (_, _) => await ToggleVpnAsync();
        tip.SetToolTip(btnPower, "Подключить / Отключить (Ctrl+Alt+V)");

        pnlSelectedFlag = Add(rightCard, new Panel { BackColor = Color.Transparent }, 36, 226, 24, 18);
        pnlSelectedFlag.Paint += PnlSelectedFlag_Paint;

        lblSelectedTitle = Add(rightCard, new Label
        {
            Text = "Выберите сервер",
            Tag = "title",
            ForeColor = UiTheme.Text,
            BackColor = Color.Transparent,
            Font = UiTheme.FontDisplay(11.5F, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleLeft,
            AutoSize = false
        }, 68, 222, 286, 26);

        lblSpeedIp = Add(rightCard, new Label
        {
            Text = "Нажмите кнопку питания для запуска",
            Tag = "muted",
            ForeColor = UiTheme.TextMuted,
            BackColor = Color.Transparent,
            Font = UiTheme.FontUi(9F),
            TextAlign = ContentAlignment.MiddleCenter,
            AutoSize = false
        }, 18, 256, 338, 22);

        statusBanner = Add(rightCard, new StatusBanner
        {
            Text = "Отключено",
            DotColor = UiTheme.TextMuted
        }, 20, 288, 334, 42);

        sparkline = Add(rightCard, new SpeedSparkline(), 20, 342, 334, 54);
        tip.SetToolTip(sparkline, "Живой график скорости: зелёный — загрузка, синий — отдача");

        FieldLabel(rightCard, "Режим перехвата", 20, 412, 334);
        swEngine = Add(rightCard, new SegmentedSwitch
        {
            Options = new[] { "Proxy (Xray)", "TUN (sing-box)" },
            SelectedIndex = 0
        }, 20, 434, 334, 36);
        swEngine.SelectedIndexChanged += async (_, _) => await OnConnectionOptionChanged();

        FieldLabel(rightCard, "Маршрутизация", 20, 484, 334);
        swRoute = Add(rightCard, new SegmentedSwitch
        {
            Options = new[] { "Умный РФ", "Global", "Точечный" },
            SelectedIndex = 0
        }, 20, 506, 334, 36);
        swRoute.SelectedIndexChanged += async (_, _) => await OnConnectionOptionChanged();

        Add(p, new OutlinedLabel
        {
            Text = "ShieldNet • Трей в 1 клик • Горячая клавиша Ctrl+Alt+V",
            Tag = "muted",
            ForeColor = UiTheme.TextMuted,
            Font = UiTheme.FontUi(8.8F),
            TextAlign = ContentAlignment.MiddleLeft
        }, 18, 602, 620, 24);

        lblGifts = Add(p, new OutlinedLabel
        {
            Text = "",
            ForeColor = UiTheme.Warning,
            Font = UiTheme.FontMono(8.8F, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleRight
        }, 650, 602, 188, 24);
    }

    private void PnlSelectedFlag_Paint(object sender, PaintEventArgs e)
    {
        var srv = GetSelectedServer();
        if (srv != null)
            UiTheme.DrawCountryFlag(e.Graphics, new Rectangle(0, 1, 22, 16), srv.CountryCode);
    }

    private static void AttachDomainAutoExtract(RoundedTextBox box)
    {
        box.Inner.TextChanged += (_, _) =>
        {
            string val = box.Inner.Text;
            if (val.Contains("http://", StringComparison.OrdinalIgnoreCase) ||
                val.Contains("https://", StringComparison.OrdinalIgnoreCase))
            {
                string norm = Core.NormalizeDomainsText(val);
                if (!string.Equals(val, norm, StringComparison.Ordinal))
                {
                    box.Inner.Text = norm;
                    box.Inner.SelectionStart = norm.Length;
                }
            }
        };
    }

    private void BuildRoutingPage(Panel p)
    {
        SectionTitle(p, "Маршрутизация трафика", 24, 18, 780);

        var cardSrv = Add(p, new RoundedCard(), 24, 54, 808, 224);
        FieldLabel(cardSrv, "Сервисы всегда через VPN", 20, 14, 740);

        for (int i = 0; i < Core.SERVICE_NAMES.Length; i++)
        {
            int col = (i % 2) * 388;
            int row = (i / 2) * 34;
            var tgl = Add(cardSrv, new ModernToggle
            {
                Text = Core.SERVICE_NAMES[i],
                Checked = i < 3
            }, 20 + col, 44 + row, 360, 28);
            tgl.CheckedChanged += (_, _) => { if (!syncingSettings) SaveState(); };
            srvChecks.Add(tgl);
        }

        chkAds = Add(cardSrv, new ModernToggle
        {
            Text = "Блокировать рекламу и трекеры",
            Tag = "accent_success",
            Checked = true,
            ActiveColor = UiTheme.Success
        }, 20, 184, 740, 28);
        chkAds.CheckedChanged += (_, _) => { if (!syncingSettings) SaveState(); };

        var cardRules = Add(p, new RoundedCard(), 24, 294, 808, 320);
        FieldLabel(cardRules, "Всегда через VPN (домены, ссылки, geosite: или IP через запятую — ссылки преобразуются в домен)", 20, 16, 768);
        txtProxyDom = Add(cardRules, new RoundedTextBox { Placeholder = "Вставьте ссылку (https://...) или домен: example.com, 1.1.1.1" }, 20, 40, 768, 34);
        AttachDomainAutoExtract(txtProxyDom);

        FieldLabel(cardRules, "Всегда напрямую без VPN (домены, ссылки или IP через запятую)", 20, 88, 768);
        txtDirectDom = Add(cardRules, new RoundedTextBox { Placeholder = "например: gosuslugi.ru, 192.168.1.0/24" }, 20, 112, 768, 34);
        AttachDomainAutoExtract(txtDirectDom);

        FieldLabel(cardRules, "Приложения через VPN (.exe через запятую — только TUN-режим)", 20, 160, 768);
        txtProxyProc = Add(cardRules, new RoundedTextBox { Placeholder = "например: discord.exe, chrome.exe" }, 20, 184, 768, 34);

        FieldLabel(cardRules, "Приложения напрямую (.exe через запятую — только TUN-режим)", 20, 232, 768);
        txtDirectProc = Add(cardRules, new RoundedTextBox { Placeholder = "например: steam.exe, cs2.exe" }, 20, 256, 768, 34);
    }

    private void BuildSettingsPage(Panel p)
    {
        SectionTitle(p, "Настройки приложения", 24, 16, 300);

        swSettingsTab = Add(p, new SegmentedSwitch
        {
            Options = new[] { "Основные", "Полная кастомизация" },
            SelectedIndex = 0
        }, 452, 12, 380, 34);
        swSettingsTab.SelectedIndexChanged += (_, _) =>
        {
            pnlSettingsMain.Visible = swSettingsTab.SelectedIndex == 0;
            pnlSettingsCustom.Visible = swSettingsTab.SelectedIndex == 1;
        };

        pnlSettingsMain = Add(p, new BufferedPanel { Tag = "page", BackColor = Color.Transparent, Visible = true }, 0, 54, p.Width, p.Height - 108);
        pnlSettingsCustom = Add(p, new BufferedPanel { Tag = "page", BackColor = Color.Transparent, Visible = false }, 0, 54, p.Width, p.Height - 108);

        // === ПОД-ВКЛАДКА 1: ОСНОВНЫЕ (без кастомизации — только система и VPN) ===
        var cardBoot = Add(pnlSettingsMain, new RoundedCard(), 24, 2, 808, 196);
        tglAutoStart = Add(cardBoot, new ModernToggle
        {
            Text = "Автозапуск при старте системы",
            Subtitle = "Запускать ShieldNet после входа в Windows",
            SwitchOnRight = true
        }, 20, 8, 768, 42);
        tglAutoStart.CheckedChanged += (_, _) => OnAutoStartToggled(fromAdminToggle: false);

        tglAutoStartAdmin = Add(cardBoot, new ModernToggle
        {
            Text = "Автозапуск от имени администратора",
            Subtitle = "Через Планировщик задач без окна UAC — готов для TUN-режима",
            Tag = "accent_success",
            SwitchOnRight = true,
            ActiveColor = UiTheme.Success
        }, 20, 54, 768, 42);
        tglAutoStartAdmin.CheckedChanged += (_, _) => OnAutoStartToggled(fromAdminToggle: true);

        tglStartMinimized = Add(cardBoot, new ModernToggle
        {
            Text = "Запускать свёрнутым в трей",
            Subtitle = "Не открывать окно поверх рабочего стола при автозапуске",
            SwitchOnRight = true,
            Checked = true
        }, 20, 100, 768, 42);
        tglStartMinimized.CheckedChanged += (_, _) => OnMinimizedToggled();

        tglAutoConnect = Add(cardBoot, new ModernToggle
        {
            Text = "Автоподключение при запуске",
            Subtitle = "Сразу подключаться к последнему выбранному серверу",
            SwitchOnRight = true
        }, 20, 146, 768, 42);
        tglAutoConnect.CheckedChanged += (_, _) => { if (!syncingSettings) SaveState(); };

        var cardVpn = Add(pnlSettingsMain, new RoundedCard(), 24, 204, 808, 196);
        tglFailover = Add(cardVpn, new ModernToggle
        {
            Text = "Авто-фейловер при обрыве",
            Subtitle = "При потере связи переключаться на следующий сервер с уведомлением",
            Tag = "accent_success",
            SwitchOnRight = true,
            Checked = true,
            ActiveColor = UiTheme.Success
        }, 20, 8, 768, 42);
        tglFailover.CheckedChanged += (_, _) => { if (!syncingSettings) SaveState(); };

        tglKillSwitch = Add(cardVpn, new ModernToggle
        {
            Text = "Kill Switch (защита от утечек трафика)",
            Subtitle = "Блокировать прямой выход в сеть при внезапном обрыве VPN",
            SwitchOnRight = true,
            Checked = false
        }, 20, 54, 768, 42);
        tglKillSwitch.CheckedChanged += (_, _) => { if (!syncingSettings) SaveState(); };

        tglToasts = Add(cardVpn, new ModernToggle
        {
            Text = "Тихие уведомления в трее",
            Subtitle = "Уведомления при подключении, переподключении и хоткее",
            SwitchOnRight = true,
            Checked = true
        }, 20, 100, 768, 42);
        tglToasts.CheckedChanged += (_, _) => { if (!syncingSettings) SaveState(); };

        tglSounds = Add(cardVpn, new ModernToggle
        {
            Text = "Звуковые эффекты",
            Subtitle = "Мягкие звуки при подключении, отключении и ловле подарков",
            SwitchOnRight = true,
            Checked = true
        }, 20, 146, 768, 42);
        tglSounds.CheckedChanged += (_, _) => OnSoundsToggled();

        var cardSys = Add(pnlSettingsMain, new RoundedCard(), 24, 406, 808, 52);
        lblAdminState = Add(cardSys, new Label
        {
            BackColor = Color.Transparent,
            Font = UiTheme.FontUi(9.2F, FontStyle.Bold),
            AutoSize = false
        }, 20, 6, 480, 20);

        lblAutoStartInfo = Add(cardSys, new Label
        {
            Tag = "muted",
            BackColor = Color.Transparent,
            ForeColor = UiTheme.TextMuted,
            Font = UiTheme.FontUi(8.3F),
            AutoSize = false
        }, 20, 27, 480, 18);

        btnRestartAdmin = Add(cardSys, new ModernButton
        {
            Text = Core.IsAdmin() ? "Права администратора активны" : "Перезапустить от Администратора",
            Style = ModernButtonStyle.Secondary,
            Enabled = !Core.IsAdmin()
        }, 522, 10, 266, 32);
        btnRestartAdmin.Click += (_, _) => RestartAsAdmin();

        var cardUpdate = Add(pnlSettingsMain, new RoundedCard(), 24, 464, 808, 54);
        Add(cardUpdate, new Label
        {
            Text = $"Обновления (v{GitHubUpdater.AppVersion}) • GitHub:",
            Tag = "muted",
            BackColor = Color.Transparent,
            ForeColor = UiTheme.TextMuted,
            Font = UiTheme.FontUi(9F, FontStyle.Bold),
            AutoSize = false,
            TextAlign = ContentAlignment.MiddleLeft
        }, 20, 11, 240, 32);
        txtGithubRepo = Add(cardUpdate, new RoundedTextBox { Text = GitHubUpdater.DefaultRepo, Placeholder = "owner/ShieldNet" }, 264, 10, 360, 34);
        txtGithubRepo.Inner.TextChanged += (_, _) => { if (!syncingSettings) SaveState(); };
        btnCheckUpdate = Add(cardUpdate, new ModernButton
        {
            Text = "Проверить обновления",
            Style = ModernButtonStyle.Secondary
        }, 632, 10, 156, 34);
        btnCheckUpdate.Click += async (_, _) => await CheckGitHubUpdatesAsync(silent: false);

        // === ПОД-ВКЛАДКА 2: ПОЛНАЯ КАСТОМИЗАЦИЯ ===
        var cardSkinFolder = Add(pnlSettingsCustom, new RoundedCard(), 24, 6, 808, 266);
        SectionTitle(cardSkinFolder, "Пакет кастомизации (из папки)", 20, 12, 760);
        FieldLabel(cardSkinFolder, "Укажите папку с файлами. Найденные файлы заменят стандартные элементы, отсутствующие — не меняются:", 20, 42, 768);

        txtSkinFolder = Add(cardSkinFolder, new RoundedTextBox { Placeholder = "Папка не выбрана..." }, 20, 68, 488, 34);
        txtSkinFolder.Inner.ReadOnly = true;

        var btnPickSkin = Add(cardSkinFolder, new ModernButton { Text = "Выбрать папку...", Style = ModernButtonStyle.Primary }, 516, 68, 134, 34);
        btnPickSkin.Click += (_, _) => OnPickSkinFolder();

        var btnReloadSkin = Add(cardSkinFolder, new ModernButton { Text = "Обновить", Style = ModernButtonStyle.Secondary }, 658, 68, 74, 34);
        btnReloadSkin.Click += (_, _) => ApplySkinFolder(CustomSkin.FolderPath);

        var btnResetSkin = Add(cardSkinFolder, new ModernButton { Text = "Сброс", Style = ModernButtonStyle.Danger }, 738, 68, 50, 34);
        btnResetSkin.Click += (_, _) => OnResetSkinFolder();

        FieldLabel(cardSkinFolder, "Имена файлов в папке (.png, .jpg, .gif, а для background ещё .mp4 / .mov / .avi / .mkv):", 20, 114, 768);
        Add(cardSkinFolder, new Label
        {
            Text = "• background.* — фон окна  |  sidebar.* — фон сайдбара\r\n• power_off.* / power_on.* (или power.*) — кнопка VPN\r\n• button.* — кнопки  |  card.* — карточки  |  logo.* — иконка\r\n• widget_bg.* — фон мини-худа  |  theme.json — цвета",
            Tag = "muted",
            ForeColor = UiTheme.TextMuted,
            BackColor = Color.Transparent,
            Font = UiTheme.FontMono(8.2F),
            AutoSize = false
        }, 20, 136, 435, 86);

        lblSkinStatus = Add(cardSkinFolder, new Label
        {
            Text = CustomSkin.GetStatusReport(),
            Tag = "muted",
            ForeColor = UiTheme.TextMuted,
            BackColor = Color.Transparent,
            Font = UiTheme.FontUi(8.4F),
            AutoSize = false
        }, 465, 136, 323, 122);

        // Карточка темы + одиночного фона + плавного ползунка затемнения (от 15%)
        var cardThemeBg = Add(pnlSettingsCustom, new RoundedCard(), 24, 286, 808, 102);
        FieldLabel(cardThemeBg, "Тема оформления", 20, 14, 250);
        cmbTheme = Add(cardThemeBg, new ModernComboBox(), 20, 38, 250, 34);
        foreach (var t in UiTheme.Themes) cmbTheme.Items.Add(t.Name);
        cmbTheme.SelectedIndex = 0;
        cmbTheme.SelectedIndexChanged += (_, _) => OnThemeChanged();

        FieldLabel(cardThemeBg, "Отдельный файл фона (Фото / GIF / Видео)", 294, 14, 270);
        btnPickBg = Add(cardThemeBg, new ModernButton { Text = "Выбрать файл...", Style = ModernButtonStyle.Secondary }, 294, 38, 134, 34);
        btnPickBg.Click += (_, _) => OnPickBackground();
        btnClearBg = Add(cardThemeBg, new ModernButton { Text = "Убрать фон", Style = ModernButtonStyle.Danger }, 436, 38, 104, 34);
        btnClearBg.Click += (_, _) => OnClearBackground();

        FieldLabel(cardThemeBg, "Затемнение фона (15% – 85%)", 564, 14, 224);
        sldBgDim = Add(cardThemeBg, new ModernSlider { Minimum = 15, Maximum = 85, Value = 55 }, 564, 38, 224, 34);
        sldBgDim.ValueChanged += (_, _) => OnBgDimChanged();

        // Карточка визуальных эффектов и мини-худа
        var cardFx = Add(pnlSettingsCustom, new RoundedCard(), 24, 402, 808, 122);
        FieldLabel(cardFx, "Визуальные эффекты и мини-худ", 20, 12, 740);
        tglSnow = Add(cardFx, new ModernToggle
        {
            Text = "Снег, Санта и подарки",
            SwitchOnRight = true,
            Checked = true
        }, 20, 40, 350, 32);
        tglSnow.CheckedChanged += (_, _) => OnEffectsToggled();

        tglRain = Add(cardFx, new ModernToggle
        {
            Text = "Эффект дождя",
            SwitchOnRight = true,
            Checked = false
        }, 436, 40, 352, 32);
        tglRain.CheckedChanged += (_, _) => OnEffectsToggled();

        tglWidget = Add(cardFx, new ModernToggle
        {
            Text = "Плавающий мини-виджет (появляется при сворачивании в трей)",
            SwitchOnRight = true,
            Checked = false
        }, 20, 78, 768, 32);
        tglWidget.CheckedChanged += (_, _) => OnWidgetToggled();

        settingsBanner = Add(p, new StatusBanner
        {
            Text = "Настройки синхронизированы",
            DotColor = UiTheme.Accent
        }, 24, 588, 808, 36);
    }

    private void BuildLogsPage(Panel p)
    {
        SectionTitle(p, "Логи ядра", 24, 18, 780);

        var cardLogs = Add(p, new RoundedCard { Tag = "log_card", FillColor = UiTheme.LogBg }, 24, 54, 808, 514);
        txtLogs = Add(cardLogs, new TextBox
        {
            Multiline = true,
            ReadOnly = true,
            BorderStyle = BorderStyle.None,
            ScrollBars = ScrollBars.Vertical,
            BackColor = UiTheme.LogBg,
            ForeColor = UiTheme.LogText,
            Font = UiTheme.FontMono(9.2F)
        }, 16, 14, 776, 486);

        var btnCopyLogs = Add(p, new ModernButton { Text = "Копировать логи", Style = ModernButtonStyle.Secondary }, 24, 582, 180, 40);
        btnCopyLogs.Click += (_, _) => { if (txtLogs.TextLength > 0) Clipboard.SetText(txtLogs.Text); };
        var btnClearLogs = Add(p, new ModernButton { Text = "Очистить", Style = ModernButtonStyle.Danger }, 672, 582, 160, 40);
        btnClearLogs.Click += (_, _) => txtLogs.Clear();
    }

    private void BuildTray()
    {
        var menu = new ContextMenuStrip { Renderer = new DarkMenuRenderer(), ShowImageMargin = false };
        menu.Items.Add("Открыть ShieldNet", null, (_, _) => ShowFromTray());
        trayToggle = new ToolStripMenuItem("Подключить VPN", null, async (_, _) => await ToggleVpnAsync());
        menu.Items.Add(trayToggle);
        trayServersMenu = new ToolStripMenuItem("Серверы");
        menu.Items.Add(trayServersMenu);
        trayWidgetItem = new ToolStripMenuItem("Плавающий мини-виджет", null, (_, _) => { tglWidget.Checked = !tglWidget.Checked; });
        menu.Items.Add(trayWidgetItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Выйти полностью", null, (_, _) => ExitApp());

        tray.Icon = iconOffline;
        tray.Text = "ShieldNet — Отключено";
        tray.ContextMenuStrip = menu;
        tray.Visible = true;
        tray.MouseClick += (_, e) => { if (e.Button == MouseButtons.Left) ShowFromTray(); };
    }

    private void ShowFromTray()
    {
        allowShow = true;
        Show();
        WindowState = FormWindowState.Normal;
        Activate();
        SyncWidgetVisibility();
    }

    private void MinimizeToTray()
    {
        Hide();
        SyncWidgetVisibility();
    }

    private void SyncWidgetVisibility()
    {
        if (miniWidget == null || miniWidget.IsDisposed) return;
        bool shouldShow = tglWidget.Checked && (!Visible || !allowShow);
        if (shouldShow)
        {
            SyncWidgetState();
            if (!miniWidget.Visible) miniWidget.Show();
        }
        else if (miniWidget.Visible)
        {
            miniWidget.Hide();
        }
    }

    private void SetTrayTip(string text) => tray.Text = text.Length > 63 ? text.Substring(0, 63) : text;

    private void SetStatus(string text, Color? dotColor = null)
    {
        statusBanner.Text = text;
        statusBanner.DotColor = dotColor ?? UiTheme.TextMuted;
        statusBanner.Invalidate();
        tip.SetToolTip(statusBanner, text);
    }

    private void SetSettingsStatus(string text, Color dotColor)
    {
        settingsBanner.Text = text;
        settingsBanner.DotColor = dotColor;
        settingsBanner.Invalidate();
        tip.SetToolTip(settingsBanner, text);
    }

    private void SetControlsEnabled(bool enabled)
    {
        txtLink.Enabled = enabled;
        btnLoad.Enabled = enabled;
        btnClip.Enabled = enabled;
        btnPing.Enabled = enabled;
        btnAuto.Enabled = enabled;
    }

    private void AppendLog(string line)
    {
        if (IsDisposed || string.IsNullOrEmpty(line)) return;
        logQueue.Enqueue(line);
    }

    private void FlushLogs()
    {
        if (IsDisposed || logQueue.IsEmpty) return;
        var sb = new StringBuilder();
        while (logQueue.TryDequeue(out string line))
            sb.AppendLine(line);
        if (sb.Length == 0) return;

        if (txtLogs.TextLength > 200_000)
            txtLogs.Text = txtLogs.Text.Substring(txtLogs.TextLength - 100_000);
        txtLogs.AppendText(sb.ToString());
    }

    private ServerItem GetSelectedServer()
    {
        if (lstServers.SelectedItem is ServerDropdownItem item && item.Index >= 0 && item.Index < servers.Count)
            return servers[item.Index];
        if (!string.IsNullOrEmpty(selectedLink))
            return servers.FirstOrDefault(s => s.Link == selectedLink);
        return servers.FirstOrDefault();
    }

    private void UpdateSelectedServerCard()
    {
        var srv = GetSelectedServer();
        lblSelectedTitle.Text = srv != null ? srv.Name : "Выберите сервер";
        pnlSelectedFlag.Invalidate();
        SyncWidgetState();
    }

    private void SyncWidgetState(string speedText = null)
    {
        if (miniWidget == null || miniWidget.IsDisposed) return;
        var srv = GetSelectedServer();
        string text = speedText ?? (connected ? $"Подключено ({activeEngine})" : (busy ? "Подключение..." : "Отключено"));
        miniWidget.UpdateState(connected, busy, srv?.Name ?? "ShieldNet", srv?.CountryCode ?? "", text);
    }

    private void RebuildFlatServers()
    {
        servers = subscriptions.SelectMany(sub => sub.Servers).ToList();
    }

    private void PopulateServerList(string preferLink = null)
    {
        if (preferLink != null) selectedLink = preferLink;
        RebuildFlatServers();
        string q = (txtSearch?.Text ?? "").Trim();

        bool prevSync = syncingSettings;
        syncingSettings = true;
        try
        {
            var viewItems = new List<ServerDropdownItem>();
            int selIdx = -1;
            int flatIdx = 0;

            foreach (var sub in subscriptions)
            {
                bool showGroupHeader = subscriptions.Count > 1 || !string.IsNullOrWhiteSpace(sub.Name);
                if (showGroupHeader && q.Length == 0)
                {
                    viewItems.Add(new ServerDropdownItem
                    {
                        IsGroupHeader = true,
                        SubId = sub.Id,
                        Name = string.IsNullOrWhiteSpace(sub.Name) ? "Подписка" : sub.Name,
                        Collapsed = sub.Collapsed,
                        ServerCount = sub.Servers.Count,
                        Summary = sub.Summary
                    });
                }

                for (int j = 0; j < sub.Servers.Count; j++)
                {
                    var s = sub.Servers[j];
                    int curFlat = flatIdx++;
                    if (sub.Collapsed && q.Length == 0) continue;
                    if (q.Length > 0 && !s.Name.Contains(q, StringComparison.OrdinalIgnoreCase) &&
                        !s.CountryCode.Contains(q, StringComparison.OrdinalIgnoreCase))
                        continue;

                    int addedAt = viewItems.Count;
                    viewItems.Add(new ServerDropdownItem
                    {
                        Index = curFlat,
                        Name = s.Name,
                        CountryCode = s.CountryCode,
                        PingMs = s.PingMs,
                        IsTcpOnly = s.IsTcpOnly
                    });
                    if (s.Link == selectedLink) selIdx = addedAt;
                }
            }

            if (selIdx < 0)
            {
                int firstSrv = viewItems.FindIndex(x => !x.IsGroupHeader);
                if (firstSrv >= 0)
                {
                    selIdx = firstSrv;
                    selectedLink = servers[viewItems[firstSrv].Index].Link;
                }
            }
            lstServers.SetItems(viewItems, selIdx);
        }
        finally
        {
            syncingSettings = prevSync;
        }
        UpdateSelectedServerCard();
        RebuildTrayServers();
    }

    private void RebuildTrayServers()
    {
        if (trayServersMenu == null) return;
        trayServersMenu.DropDownItems.Clear();
        if (servers.Count == 0)
        {
            trayServersMenu.DropDownItems.Add(new ToolStripMenuItem("Нет загруженных серверов") { Enabled = false });
            return;
        }
        for (int i = 0; i < servers.Count; i++)
        {
            var s = servers[i];
            string p = s.PingMs > 0 ? $" [{s.PingMs} ms]" : "";
            var item = new ToolStripMenuItem($"{i + 1}. {s.Name}{p}")
            {
                Checked = s.Link == selectedLink
            };
            item.Click += async (_, _) =>
            {
                selectedLink = s.Link;
                PopulateServerList(s.Link);
                await OnConnectionOptionChanged();
            };
            trayServersMenu.DropDownItems.Add(item);
        }
    }

    // ---------- Темы и снег ----------
    private void NotifyToast(string title, string text, ToolTipIcon icon = ToolTipIcon.Info)
    {
        if (!tglToasts.Checked) return;
        try { tray.ShowBalloonTip(2500, title, text, icon); } catch { }
    }

    internal void HandleGiftClick(Point screenPt)
    {
        if (snowOverlay != null && snowOverlay.TryCatchGiftAtScreenPoint(screenPt))
        {
            lblGifts.Text = $"Подарков: {snowOverlay.CaughtGifts}";
            SoundEffects.PlayGiftCatch();
        }
    }

    private async Task OnSpeedTestAsync()
    {
        if (speedTestCts != null)
        {
            speedTestCts.Cancel();
            return;
        }
        var srv = GetSelectedServer();
        if (srv == null)
        {
            SetStatus("Сначала выберите сервер", UiTheme.Danger);
            return;
        }

        speedTestCts = new CancellationTokenSource();
        btnSpeedTest.Text = "Стоп";
        SetStatus($"Спидтест: {srv.Name}...", UiTheme.Warning);
        try
        {
            double mbps = await Core.RunSpeedTestAsync(srv, AppDir, live =>
            {
                if (!IsDisposed)
                    BeginInvoke(new Action(() => SetStatus($"Спидтест: {live:0.0} Мбит/с ({srv.Name})", UiTheme.Accent)));
            }, speedTestCts.Token);

            SetStatus($"Скорость ({srv.Name}): {mbps:0.0} Мбит/с", mbps >= 10 ? UiTheme.Success : UiTheme.Warning);
            AppendLog($"[SPEED] {srv.Name}: {mbps:0.0} Мбит/с");
        }
        catch (OperationCanceledException)
        {
            SetStatus("Спидтест отменён", UiTheme.TextMuted);
        }
        catch (Exception ex)
        {
            SetStatus("Спидтест: " + ex.Message, UiTheme.Danger);
            AppendLog("[SPEED ERROR] " + ex.Message);
        }
        finally
        {
            speedTestCts.Dispose();
            speedTestCts = null;
            btnSpeedTest.Text = "Спидтест";
        }
    }
    private void OnPickSkinFolder()
    {
        using var dlg = new FolderBrowserDialog
        {
            Description = "Выберите папку с файлами кастомизации (background, power_off, power_on, button, widget_bg)",
            UseDescriptionForTitle = true
        };
        if (!string.IsNullOrEmpty(CustomSkin.FolderPath) && Directory.Exists(CustomSkin.FolderPath))
            dlg.SelectedPath = CustomSkin.FolderPath;
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        ApplySkinFolder(dlg.SelectedPath);
    }

    private void ApplySkinFolder(string folder)
    {
        if (string.IsNullOrWhiteSpace(folder))
        {
            SetSettingsStatus("Сначала выберите папку кастомизации", UiTheme.Warning);
            return;
        }
        var (ok, summary) = CustomSkin.LoadFromFolder(folder);
        txtSkinFolder.Text = CustomSkin.FolderPath;
        lblSkinStatus.Text = CustomSkin.GetStatusReport();

        if (!ok)
        {
            SetSettingsStatus(summary, UiTheme.Danger);
            return;
        }

        if (!string.IsNullOrEmpty(CustomSkin.BackgroundPath))
        {
            if (bgEngine.Load(CustomSkin.BackgroundPath, out _))
                UiTheme.HasCustomBackground = true;
        }
        else
        {
            bgEngine.Clear();
            UiTheme.HasCustomBackground = false;
        }

        Invalidate(true);
        miniWidget?.Invalidate();
        SetSettingsStatus(summary, UiTheme.Success);
        SaveState();
    }

    private void OnResetSkinFolder()
    {
        CustomSkin.Clear();
        txtSkinFolder.Text = "";
        lblSkinStatus.Text = CustomSkin.GetStatusReport();
        bgEngine.Clear();
        UiTheme.HasCustomBackground = false;
        Invalidate(true);
        miniWidget?.Invalidate();
        SetSettingsStatus("Кастомизация сброшена к стандартному виду", UiTheme.TextMuted);
        SaveState();
    }

    private void OnPickBackground()
    {
        using var dlg = new OpenFileDialog
        {
            Title = "Выберите фото, GIF или видео для фона",
            Filter = "Фото и видео|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.webp;*.mp4;*.mov;*.wmv;*.avi;*.mkv|Все файлы|*.*"
        };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        if (bgEngine.Load(dlg.FileName, out string err))
        {
            UiTheme.HasCustomBackground = true;
            Invalidate(true);
            SetSettingsStatus("Фон применён: " + Path.GetFileName(dlg.FileName), UiTheme.Success);
            SaveState();
        }
        else
        {
            SetSettingsStatus("Ошибка фона: " + err, UiTheme.Danger);
        }
    }

    private void OnClearBackground()
    {
        bgEngine.Clear();
        UiTheme.HasCustomBackground = false;
        Invalidate(true);
        SetSettingsStatus("Стандартный фон восстановлен", UiTheme.TextMuted);
        SaveState();
    }

    private System.Windows.Forms.Timer bgDimSaveTimer;

    private void OnBgDimChanged()
    {
        bgDimAlpha = (int)Math.Round((sldBgDim.Value / 100.0) * 255.0);
        if (bgEngine.HasMedia)
        {
            Invalidate(false);
            sidebarPanel?.Invalidate();
            foreach (var p in pages)
                if (p != null && p.Visible) p.Invalidate(true);
            Update();
        }
        if (syncingSettings) return;
        if (bgDimSaveTimer == null)
        {
            bgDimSaveTimer = new System.Windows.Forms.Timer { Interval = 300 };
            bgDimSaveTimer.Tick += (_, _) =>
            {
                bgDimSaveTimer.Stop();
                SaveState();
            };
        }
        bgDimSaveTimer.Stop();
        bgDimSaveTimer.Start();
    }

    private void OnThemeChanged()
    {
        if (syncingSettings || cmbTheme.SelectedIndex < 0 || cmbTheme.SelectedIndex >= UiTheme.Themes.Length) return;
        var theme = UiTheme.Themes[cmbTheme.SelectedIndex];
        ApplySelectedTheme(theme.Id);
        SetSettingsStatus($"Тема изменена: {theme.Name}", UiTheme.Accent);
        SaveState();
    }

    private void ApplySelectedTheme(string themeId)
    {
        UiTheme.ApplyTheme(themeId);
        BackColor = UiTheme.Bg;
        ForeColor = UiTheme.Text;
        UiTheme.EnableDarkTitleBar(Handle);
        UiTheme.RefreshControlTree(this);
        sidebarPanel.Invalidate();
        Invalidate(true);
        miniWidget?.Invalidate();
    }

    private void OnEffectsToggled()
    {
        snowOverlay?.SetEffects(tglSnow.Checked, tglRain.Checked);
        if (syncingSettings) return;
        SaveState();
    }

    private void OnSoundsToggled()
    {
        SoundEffects.Enabled = tglSounds.Checked;
        if (syncingSettings) return;
        if (SoundEffects.Enabled) SoundEffects.PlayConnect();
        SaveState();
    }

    private void OnWidgetToggled()
    {
        bool show = tglWidget.Checked;
        if (trayWidgetItem != null) trayWidgetItem.Checked = show;
        SyncWidgetVisibility();
        if (syncingSettings) return;
        SaveState();
    }

    // ---------- Автозапуск и права ----------
    private void SyncAutoStartFromSystem()
    {
        syncingSettings = true;
        try
        {
            var (enabled, asAdmin) = Core.GetAutoStartStatus();
            tglAutoStart.Checked = enabled;
            tglAutoStartAdmin.Checked = enabled && asAdmin;
        }
        finally { syncingSettings = false; }
        RefreshSettingsInfo();
    }

    private void RefreshSettingsInfo()
    {
        bool isAdmin = Core.IsAdmin();
        lblAdminState.Text = isAdmin
            ? "Текущий режим: Администратор (TUN-режим доступен)"
            : "Текущий режим: Обычный пользователь (для TUN нужны права администратора)";
        lblAdminState.ForeColor = isAdmin ? UiTheme.Success : UiTheme.Warning;

        var (enabled, asAdmin) = Core.GetAutoStartStatus();
        lblAutoStartInfo.Text = !enabled
            ? "Автозапуск Windows: отключён"
            : asAdmin
                ? "Автозапуск Windows: Планировщик задач (от имени администратора, без UAC)"
                : "Автозапуск Windows: Реестр текущего пользователя (обычный запуск)";
    }

    private void OnAutoStartToggled(bool fromAdminToggle)
    {
        if (syncingSettings) return;
        var (prevAuto, prevAdmin) = Core.GetAutoStartStatus();
        bool wantAuto = tglAutoStart.Checked;
        bool wantAdmin = tglAutoStartAdmin.Checked;

        if (fromAdminToggle && wantAdmin && !wantAuto)
        {
            syncingSettings = true;
            tglAutoStart.Checked = true;
            syncingSettings = false;
            wantAuto = true;
        }
        else if (!fromAdminToggle && !wantAuto && wantAdmin)
        {
            syncingSettings = true;
            tglAutoStartAdmin.Checked = false;
            syncingSettings = false;
            wantAdmin = false;
        }

        if (!Core.ApplyAutoStart(wantAuto, wantAdmin, tglStartMinimized.Checked, ExePath, out string err))
        {
            syncingSettings = true;
            tglAutoStart.Checked = prevAuto;
            tglAutoStartAdmin.Checked = prevAuto && prevAdmin;
            syncingSettings = false;
            SetSettingsStatus("Ошибка: " + err, UiTheme.Danger);
            AppendLog("[ERROR] Автозапуск: " + err);
            RefreshSettingsInfo();
            return;
        }

        string msg = !wantAuto
            ? "Автозапуск отключён"
            : wantAdmin
                ? "Включён автозапуск от имени администратора (без UAC)"
                : "Включён обычный автозапуск при старте Windows";
        SetSettingsStatus(msg, wantAuto ? UiTheme.Success : UiTheme.TextMuted);
        AppendLog("[INFO] " + msg);
        RefreshSettingsInfo();
        SaveState();
    }

    private void OnMinimizedToggled()
    {
        if (syncingSettings) return;
        SaveState();
        if (tglAutoStart.Checked)
        {
            if (Core.ApplyAutoStart(true, tglAutoStartAdmin.Checked, tglStartMinimized.Checked, ExePath, out string err))
                SetSettingsStatus("Параметр автозапуска обновлён", UiTheme.Success);
            else
                SetSettingsStatus("Не удалось обновить автозапуск: " + err, UiTheme.Danger);
        }
    }

    // ---------- Действия ----------
    private async Task OnPasteFromClipboard()
    {
        try
        {
            if (Clipboard.ContainsText())
            {
                txtLink.Text = Clipboard.GetText().Trim();
                await OnLoad();
            }
        }
        catch { }
    }

    private async Task OnSubscriptionGroupAction(string subId, string action)
    {
        var sub = subscriptions.FirstOrDefault(s => s.Id == subId);
        if (sub == null) return;

        if (action == "toggle")
        {
            sub.Collapsed = !sub.Collapsed;
            PopulateServerList(selectedLink);
            SaveState();
        }
        else if (action == "refresh")
        {
            if (string.IsNullOrWhiteSpace(sub.Url)) return;
            await LoadSubscriptionUrlAsync(sub.Url, existingSub: sub);
        }
        else if (action == "delete")
        {
            subscriptions.Remove(sub);
            PopulateServerList(selectedLink);
            lblSubInfo.Text = subscriptions.Count > 1 ? $"Подписок: {subscriptions.Count} • Ctrl+Alt+V" : "Ctrl+Alt+V — быстрый старт";
            SaveState();
        }
    }

    private async Task OnLoad() => await LoadSubscriptionUrlAsync(txtLink.Text, existingSub: null);

    private async Task LoadSubscriptionUrlAsync(string rawInput, SubscriptionProfile existingSub)
    {
        string input = (rawInput ?? "").Trim();
        if (string.IsNullOrEmpty(input)) return;

        btnLoad.Enabled = false;
        btnClip.Enabled = false;
        btnPing.Enabled = false;
        btnAuto.Enabled = false;
        SetStatus("Загрузка подписки...", UiTheme.Warning);
        try
        {
            var res = await Core.FetchServers(input);
            string summary = Core.FormatSubscriptionSummary(res.ProfileTitle, res.UserInfo);
            string cleanName = !string.IsNullOrWhiteSpace(res.ProfileTitle)
                ? Core.ParseServerDisplay(res.ProfileTitle).CleanName
                : (Uri.TryCreate(input, UriKind.Absolute, out var u) ? u.Host : "Ключ / Подписка");

            var target = existingSub ?? subscriptions.FirstOrDefault(s => string.Equals(s.Url, input, StringComparison.OrdinalIgnoreCase));
            if (target == null)
            {
                target = new SubscriptionProfile
                {
                    Name = cleanName,
                    Url = input,
                    Summary = summary,
                    Servers = res.Servers,
                    Collapsed = false
                };
                subscriptions.Add(target);
            }
            else
            {
                target.Name = cleanName;
                target.Summary = summary;
                target.Servers = res.Servers;
                target.Collapsed = false;
            }

            PopulateServerList(selectedLink);
            subSummary = summary;
            lblSubInfo.Text = subscriptions.Count > 1 ? $"Подписок: {subscriptions.Count} • Ctrl+Alt+V" : "Ctrl+Alt+V — быстрый старт";

            SetStatus($"Подписка «{target.Name}»: {res.Servers.Count} серв.", UiTheme.Success);
            AppendLog($"[INFO] Загружена подписка «{target.Name}»: {res.Servers.Count} серв.");
            if (!string.IsNullOrEmpty(summary))
                AppendLog($"[INFO] {summary}");
            SaveState();
        }
        catch (Exception ex)
        {
            SetStatus("Ошибка: " + ex.Message, UiTheme.Danger);
            AppendLog("[ERROR] " + ex.Message);
        }
        finally
        {
            if (!connected) SetControlsEnabled(true);
        }
    }

    private async Task OnPing()
    {
        RebuildFlatServers();
        if (servers.Count == 0) return;
        SetControlsEnabled(false);
        SetStatus("Проверка задержки серверов через туннель...", UiTheme.Warning);
        try
        {
            var list = servers.ToList();
            var (results, isTcp) = await Core.MeasureLatenciesSmartAsync(list, AppDir);
            for (int i = 0; i < list.Count; i++)
            {
                list[i].PingMs = results[i];
                list[i].IsTcpOnly = isTcp[i];
            }
            foreach (var sub in subscriptions)
            {
                sub.Servers = sub.Servers
                    .OrderBy(s => s.PingMs <= 0 ? 2 : (s.IsTcpOnly ? 1 : 0))
                    .ThenBy(s => s.PingMs <= 0 ? 999999 : s.PingMs)
                    .ToList();
            }
            PopulateServerList(selectedLink);
            int realOk = servers.Count(s => s.PingMs > 0 && !s.IsTcpOnly);
            int tcpOk = servers.Count(s => s.PingMs > 0 && s.IsTcpOnly);
            SetStatus($"Пинг завершён — быстрых: {realOk}, доступно по порту: {realOk + tcpOk}/{servers.Count}",
                realOk > 0 ? UiTheme.Success : UiTheme.Warning);
            AppendLog($"[PING] Проверка завершена: HTTP={realOk}, TCP={tcpOk}, всего {servers.Count}.");
            SaveState();
        }
        finally
        {
            if (!connected) SetControlsEnabled(true);
        }
    }

    private async Task OnAutoFastest()
    {
        if (servers.Count == 0)
        {
            SetStatus("Сначала загрузите список серверов", UiTheme.Danger);
            return;
        }
        await OnPing();
        if (servers.Count > 0 && servers[0].PingMs > 0)
        {
            PopulateServerList(servers[0].Link);
            await StartVpnAsync(hotSwap: connected);
        }
        else
        {
            SetStatus("Не найдено серверов, ответивших на URL-тест", UiTheme.Danger);
        }
    }

    private async Task OnServerListSelectionChanged()
    {
        if (syncingSettings) return;
        if (lstServers.SelectedItem is ServerDropdownItem item && item.Index >= 0 && item.Index < servers.Count)
        {
            if (servers[item.Index].Link == selectedLink) return;
            selectedLink = servers[item.Index].Link;
            UpdateSelectedServerCard();
            RebuildTrayServers();
            await OnConnectionOptionChanged();
        }
    }

    private async Task OnConnectionOptionChanged()
    {
        if (syncingSettings) return;
        SaveState();
        if (connected && !busy)
        {
            AppendLog("[INFO] Переключение параметров на лету...");
            await StartVpnAsync(hotSwap: true);
        }
    }

    private async Task ToggleVpnAsync()
    {
        if (busy) return;
        if (connected) StopVpn();
        else await StartVpnAsync();
    }

    private void RestartAsAdmin()
    {
        SaveState();
        Program.ReleaseSingleInstanceMutex();
        try
        {
            Process.Start(new ProcessStartInfo(ExePath) { UseShellExecute = true, Verb = "runas" });
            exiting = true;
            tray.Visible = false;
            tray.Dispose();
            Close();
        }
        catch (Exception ex)
        {
            SetStatus("Перезапуск отменён: " + ex.Message, UiTheme.Danger);
        }
    }

    private async Task StartVpnAsync(bool hotSwap = false)
    {
        if (busy) return;
        var srv = GetSelectedServer();
        if (srv == null)
        {
            SetStatus("Сначала загрузите список серверов", UiTheme.Danger);
            return;
        }

        selectedLink = srv.Link;
        string activeLink = srv.Link;
        string serverName = srv.Name;
        bool useTun = swEngine.SelectedIndex == 1;
        string routeMode = swRoute.SelectedIndex switch { 0 => "ru_bypass", 1 => "global", _ => "selective" };

        if (useTun && !File.Exists(PathIn("sing-box.exe"))) { SetStatus("Ошибка: нет sing-box.exe", UiTheme.Danger); return; }
        if (!useTun && !File.Exists(PathIn("xray.exe"))) { SetStatus("Ошибка: нет xray.exe", UiTheme.Danger); return; }

        if (useTun && !Core.IsAdmin())
        {
            var ans = MessageBox.Show(
                "Для TUN-режима требуются права администратора.\nПерезапустить ShieldNet от имени администратора?",
                "ShieldNet — TUN-режим", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (ans == DialogResult.Yes) RestartAsAdmin();
            else SetStatus("Для TUN запустите ShieldNet от Администратора", UiTheme.Danger);
            return;
        }

        busy = true;
        SetControlsEnabled(false);
        btnPower.State = PowerState.Connecting;
        lblSpeedIp.Text = hotSwap ? "Переключение..." : "Подключение...";
        SetStatus(hotSwap ? $"Переключение на {serverName}..." : $"Подключение к {serverName}...", UiTheme.Warning);

        var selected = new List<string>();
        for (int i = 0; i < Core.SERVICE_NAMES.Length; i++)
            if (srvChecks[i].Checked) selected.Add(Core.SERVICE_NAMES[i]);

        bool blockAds = chkAds.Checked;
        var prxDom = Core.SplitCsv(txtProxyDom.Text);
        var dirDom = Core.SplitCsv(txtDirectDom.Text);
        var prxPrc = Core.SplitCsv(txtProxyProc.Text);
        var dirPrc = Core.SplitCsv(txtDirectProc.Text);

        var swTotal = Stopwatch.StartNew();

        bool keepProxy = hotSwap && activeEngine == "xray" && !useTun;
        if (coreProcess != null)
        {
            stopping = true;
            if (!keepProxy && activeEngine == "xray")
                _ = Task.Run(() => Core.SetWindowsProxy(false));

            var old = coreProcess;
            coreProcess = null;
            await Task.Run(() =>
            {
                try { if (!old.HasExited) old.Kill(true); } catch { }
                try { old.Dispose(); } catch { }
            });
        }

        string exe, args, engineName;
        int httpPort = Core.HTTP_PORT;
        int socksPort = Core.SOCKS_PORT;
        int apiPort = 0;

        try
        {
            (exe, args, engineName, socksPort, httpPort, apiPort) = await Task.Run(() =>
            {
                if (useTun)
                {
                    int cp = Core.FindFreePort(18700);
                    var cfg = Core.BuildSingboxConfig(activeLink, routeMode, selected, prxDom, dirDom, prxPrc, dirPrc, blockAds, cp);
                    File.WriteAllText(PathIn("config_singbox.json"), cfg.ToJsonString(JsonOpts), new UTF8Encoding(false));
                    return (PathIn("sing-box.exe"), "run -c config_singbox.json", "sing-box", 0, 0, cp);
                }
                else
                {
                    int sp = Core.FindFreePort(Core.SOCKS_PORT);
                    int hp = Core.FindFreePort(Core.HTTP_PORT, exclude: sp);
                    int mp = Core.FindFreePort(18700, exclude: hp);
                    var cfg = Core.BuildXrayConfig(activeLink, routeMode, selected, prxDom, dirDom, prxPrc, dirPrc, blockAds, sp, hp, mp);
                    File.WriteAllText(PathIn("config_xray.json"), cfg.ToJsonString(JsonOpts), new UTF8Encoding(false));
                    return (PathIn("xray.exe"), "run -c config_xray.json", "xray", sp, hp, mp);
                }
            });
        }
        catch (Exception ex)
        {
            busy = false;
            btnPower.State = PowerState.Disconnected;
            lblSpeedIp.Text = "Ошибка конфигурации";
            if (!connected) SetControlsEnabled(true);
            SetStatus("Ошибка: " + ex.Message, UiTheme.Danger);
            AppendLog("[ERROR] " + ex.Message);
            return;
        }

        activeEngine = engineName;
        stopping = false;
        Process startedProc;
        try
        {
            var psi = new ProcessStartInfo(exe, args)
            {
                WorkingDirectory = AppDir,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8
            };
            var p = new Process { StartInfo = psi, EnableRaisingEvents = true };
            p.OutputDataReceived += (_, e) => { if (e.Data != null) AppendLog(e.Data); };
            p.ErrorDataReceived += (_, e) => { if (e.Data != null) AppendLog(e.Data); };
            p.Exited += (_, _) => OnCoreExited(p);
            p.Start();
            p.BeginOutputReadLine();
            p.BeginErrorReadLine();
            startedProc = p;
            coreProcess = p;
        }
        catch (Exception ex)
        {
            busy = false;
            btnPower.State = PowerState.Disconnected;
            lblSpeedIp.Text = "Ошибка запуска ядра";
            SetControlsEnabled(true);
            SetStatus("Не удалось запустить ядро: " + ex.Message, UiTheme.Danger);
            AppendLog("[ERROR] Не удалось запустить ядро: " + ex.Message);
            return;
        }

        if (!useTun)
        {
            bool ready = await Core.WaitForPortReadyAsync(httpPort, startedProc, 2500);
            if (!ready || startedProc.HasExited)
            {
                busy = false;
                if (connected) StopVpn();
                else
                {
                    btnPower.State = PowerState.Disconnected;
                    lblSpeedIp.Text = "Ядро не запустилось";
                    SetControlsEnabled(true);
                }
                SetStatus("Ядро не смогло открыть локальный порт — см. «Логи ядра»", UiTheme.Danger);
                return;
            }
            await Task.Run(() => Core.SetWindowsProxy(true, httpPort));
        }
        else
        {
            await Task.Delay(120);
            if (startedProc.HasExited)
            {
                busy = false;
                btnPower.State = PowerState.Disconnected;
                lblSpeedIp.Text = "sing-box завершился";
                SetControlsEnabled(true);
                SetStatus("sing-box завершился при старте — см. «Логи ядра»", UiTheme.Danger);
                return;
            }
        }

        swTotal.Stop();
        SaveState();

        connected = true;
        busy = false;
        activeApiPort = apiPort;
        activeHttpPort = useTun ? 0 : httpPort;
        failoverFails = 0;
        currentExternalIp = "";
        lastUpBytes = 0;
        lastDownBytes = 0;
        lastStatsTime = DateTime.UtcNow;
        sparkline.Reset();
        statsTimer.Start();
        healthTimer.Start();
        if (tglKillSwitch.Checked) _ = Task.Run(() => Core.SetKillSwitchFirewall(false, AppDir));

        btnPower.State = PowerState.Connected;
        trayToggle.Text = "Отключить VPN";
        RebuildTrayServers();
        Icon = iconOnline;
        tray.Icon = iconOnline;
        sidebarPanel.Invalidate();
        lblSpeedIp.Text = $"Подключено за {swTotal.ElapsedMilliseconds} мс";
        SetStatus($"Подключено ({activeEngine}): {serverName}", UiTheme.Success);
        SetTrayTip("ShieldNet — Подключено: " + serverName);
        SyncWidgetState($"Подключено ({activeEngine})");
        if (!hotSwap)
        {
            SoundEffects.PlayConnect();
            NotifyToast("ShieldNet подключён", $"{serverName} ({activeEngine})");
        }
        if (!useTun) AppendLog($"[INFO] Локальные порты Xray: SOCKS={socksPort}, HTTP={httpPort}");
        AppendLog($"[INFO] Ядро {activeEngine} готово за {swTotal.ElapsedMilliseconds} мс ({serverName})");

        int proxyPortForIp = useTun ? 0 : httpPort;
        _ = Task.Run(async () =>
        {
            string extIp = await Core.FetchExternalIpAsync(proxyPortForIp);
            if (!IsDisposed && connected && extIp.Length > 0)
            {
                BeginInvoke(new Action(() =>
                {
                    if (!connected) return;
                    currentExternalIp = extIp;
                    lblSpeedIp.Text = $"IP: {extIp}";
                }));
            }
        });
    }

    private static string FormatSpeed(double bytesPerSec)
    {
        if (bytesPerSec >= 1024 * 1024) return $"{bytesPerSec / (1024 * 1024):0.0} МБ/с";
        if (bytesPerSec >= 1024) return $"{bytesPerSec / 1024:0} КБ/с";
        return $"{bytesPerSec:0} Б/с";
    }

    private async Task PollTrafficStatsAsync()
    {
        if (!connected || busy || activeApiPort <= 0) return;
        var (up, down) = await Core.QueryTrafficTotalsAsync(activeEngine, activeApiPort);
        if (!connected || IsDisposed) return;

        var now = DateTime.UtcNow;
        double dt = (now - lastStatsTime).TotalSeconds;
        if (dt < 0.2) return;

        double upSpd = Math.Max(0, (up - lastUpBytes) / dt);
        double downSpd = Math.Max(0, (down - lastDownBytes) / dt);
        lastUpBytes = up;
        lastDownBytes = down;
        lastStatsTime = now;

        string ipPart = currentExternalIp.Length > 0 ? $"IP: {currentExternalIp}" : $"Подключено ({activeEngine})";
        lblSpeedIp.Text = ipPart;
        sparkline.PushSample(downSpd, upSpd);
        string spdText = $"↓ {FormatSpeed(downSpd)}   ↑ {FormatSpeed(upSpd)}";
        SetStatus(spdText, UiTheme.Success);
        SyncWidgetState(spdText);
    }

    private async Task CheckTunnelHealthAsync()
    {
        if (!connected || busy || !tglFailover.Checked || servers.Count < 2) return;
        try
        {
            using var h = new HttpClientHandler
            {
                UseProxy = activeHttpPort > 0,
                Proxy = activeHttpPort > 0 ? new System.Net.WebProxy($"http://127.0.0.1:{activeHttpPort}") : null
            };
            using var http = new HttpClient(h) { Timeout = TimeSpan.FromSeconds(3) };
            using var resp = await http.GetAsync("http://connectivitycheck.gstatic.com/generate_204");
            if (resp.IsSuccessStatusCode)
            {
                failoverFails = 0;
                return;
            }
        }
        catch { }

        failoverFails++;
        if (failoverFails >= 2)
        {
            failoverFails = 0;
            await TriggerFailoverAsync("сервер перестал отвечать");
        }
    }

    private async Task TriggerFailoverAsync(string reason)
    {
        if (busy || servers.Count < 2) return;
        int curIdx = servers.FindIndex(s => s.Link == selectedLink);
        if (curIdx < 0) curIdx = 0;
        int nextIdx = (curIdx + 1) % servers.Count;
        var nextSrv = servers[nextIdx];

        if (tglKillSwitch.Checked)
            _ = Task.Run(() => Core.SetKillSwitchFirewall(true, AppDir));

        string oldName = servers[curIdx].Name;
        AppendLog($"[FAILOVER] {oldName}: {reason} -> переключение на {nextSrv.Name}");
        SoundEffects.PlayReconnect();
        try { tray.ShowBalloonTip(3500, "ShieldNet — Реконнект", $"{oldName} ({reason}) → {nextSrv.Name}", ToolTipIcon.Warning); } catch { }

        PopulateServerList(nextSrv.Link);
        await StartVpnAsync(hotSwap: true);
    }

    private void OnCoreExited(Process exitedProc)
    {
        if (IsDisposed) return;
        if (InvokeRequired) { BeginInvoke(new Action(() => OnCoreExited(exitedProc))); return; }

        int code = -1;
        try { code = exitedProc.ExitCode; } catch { }
        AppendLog($"[INFO] Процесс ядра завершился (код {code}).");

        if (exitedProc != coreProcess || stopping) return;

        if (tglKillSwitch.Checked)
            _ = Task.Run(() => Core.SetKillSwitchFirewall(true, AppDir));

        if (tglFailover.Checked && servers.Count >= 2 && !exiting)
        {
            try { coreProcess.Dispose(); } catch { }
            coreProcess = null;
            _ = TriggerFailoverAsync($"ядро завершилось (код {code})");
            return;
        }

        if (activeEngine == "xray" && !tglKillSwitch.Checked) Core.SetWindowsProxy(false);
        try { coreProcess.Dispose(); } catch { }
        coreProcess = null;

        statsTimer.Stop();
        healthTimer.Stop();
        sparkline.Reset();
        activeApiPort = 0;
        activeHttpPort = 0;
        currentExternalIp = "";
        connected = false;
        SetControlsEnabled(true);
        btnPower.State = PowerState.Disconnected;
        lblSpeedIp.Text = tglKillSwitch.Checked ? "Kill Switch активен — сеть заблокирована" : "Соединение разорвано";
        trayToggle.Text = "Подключить VPN";
        Icon = iconOffline;
        tray.Icon = iconOffline;
        sidebarPanel.Invalidate();
        SetStatus($"Ядро завершилось с ошибкой (код {code}) — см. «Логи ядра»", UiTheme.Danger);
        SetTrayTip("ShieldNet — Ошибка ядра");
        NotifyToast("ShieldNet: обрыв соединения", $"Код {code}" + (tglKillSwitch.Checked ? " (Kill Switch активен)" : ""), ToolTipIcon.Error);
    }

    private void StopVpn()
    {
        stopping = true;
        statsTimer.Stop();
        healthTimer.Stop();
        sparkline.Reset();
        activeApiPort = 0;
        activeHttpPort = 0;
        currentExternalIp = "";
        if (activeEngine == "xray") Core.SetWindowsProxy(false);
        _ = Task.Run(() => Core.SetKillSwitchFirewall(false, AppDir));
        if (coreProcess != null)
        {
            var p = coreProcess;
            coreProcess = null;
            try { if (!p.HasExited) p.Kill(true); } catch { }
            try { p.Dispose(); } catch { }
        }
        connected = false;
        SetControlsEnabled(true);
        btnPower.State = PowerState.Disconnected;
        lblSpeedIp.Text = "Нажмите кнопку питания для запуска";
        trayToggle.Text = "Подключить VPN";
        Icon = iconOffline;
        tray.Icon = iconOffline;
        sidebarPanel.Invalidate();
        SetStatus("Отключено", UiTheme.TextMuted);
        SetTrayTip("ShieldNet — Отключено");
        SyncWidgetState("Отключено");
        SoundEffects.PlayDisconnect();
        AppendLog("[INFO] Соединение остановлено.");
    }

    private void ExitApp()
    {
        SystemEvents.SessionEnding -= OnSessionEnding;
        try { UnregisterHotKey(Handle, HOTKEY_ID); } catch { }
        if (giftFilter != null) Application.RemoveMessageFilter(giftFilter);
        logFlushTimer.Stop();
        logFlushTimer.Dispose();
        statsTimer.Stop();
        statsTimer.Dispose();
        healthTimer.Stop();
        healthTimer.Dispose();
        speedTestCts?.Cancel();
        StopVpn();
        bgEngine?.Dispose();
        miniWidget?.Close();
        miniWidget?.Dispose();
        SaveState();
        exiting = true;
        tray.Visible = false;
        tray.Dispose();
        iconOffline?.Dispose();
        iconOnline?.Dispose();
        Close();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (!exiting && e.CloseReason == CloseReason.UserClosing)
        {
            e.Cancel = true;
            MinimizeToTray();
            return;
        }
        if (!exiting)
        {
            SystemEvents.SessionEnding -= OnSessionEnding;
            try { UnregisterHotKey(Handle, HOTKEY_ID); } catch { }
            try { StopVpn(); } catch { }
            tray.Visible = false;
        }
        base.OnFormClosing(e);
    }

    // ---------- Сохранение состояния ----------
    private async Task CheckGitHubUpdatesAsync(bool silent)
    {
        string repo = (txtGithubRepo?.Text ?? "").Trim();
        if (string.IsNullOrEmpty(repo))
        {
            if (!silent)
                SetSettingsStatus("Укажите репозиторий GitHub в формате owner/repo", UiTheme.Warning);
            return;
        }

        if (!silent && btnCheckUpdate != null)
        {
            btnCheckUpdate.Enabled = false;
            btnCheckUpdate.Text = "Проверка...";
            SetSettingsStatus("Проверка обновлений на GitHub...", UiTheme.Accent);
        }

        try
        {
            var res = await GitHubUpdater.CheckForUpdateAsync(repo);
            if (!res.HasUpdate)
            {
                if (!silent)
                    SetSettingsStatus($"Установлена актуальная версия v{GitHubUpdater.AppVersion}", UiTheme.Success);
                return;
            }

            AppendLog($"[UPDATE] Найдена новая версия ShieldNet v{res.LatestVersion}");
            if (silent)
            {
                NotifyToast("Доступно обновление", $"Вышла версия ShieldNet v{res.LatestVersion}. Откройте Настройки для установки.");
                SetStatus($"Доступна версия v{res.LatestVersion}", UiTheme.Accent);
                return;
            }

            var msg = $"Доступна новая версия ShieldNet v{res.LatestVersion} (текущая v{GitHubUpdater.AppVersion}).\n\n" +
                      (!string.IsNullOrEmpty(res.DownloadUrl)
                          ? "Скачать и установить обновление сейчас?"
                          : "Открыть страницу релиза на GitHub?");
            var dlg = MessageBox.Show(this, msg, "Обновление ShieldNet", MessageBoxButtons.YesNo, MessageBoxIcon.Information);
            if (dlg != DialogResult.Yes) return;

            if (string.IsNullOrEmpty(res.DownloadUrl))
            {
                Process.Start(new ProcessStartInfo(res.ReleaseUrl) { UseShellExecute = true });
                return;
            }

            SetSettingsStatus("Скачивание обновления...", UiTheme.Accent);
            var prog = new Progress<int>(pct =>
            {
                if (!IsDisposed) SetSettingsStatus($"Скачивание обновления: {pct}%", UiTheme.Accent);
            });
            string setupPath = await GitHubUpdater.DownloadAssetAsync(res.DownloadUrl, res.AssetName, prog);
            SetSettingsStatus("Запуск установщика...", UiTheme.Success);

            string args = res.AssetName.Contains("Setup", StringComparison.OrdinalIgnoreCase)
                ? $"/silent /dir=\"{AppDir}\""
                : "";
            Process.Start(new ProcessStartInfo(setupPath, args) { UseShellExecute = true });
            ExitApp();
        }
        catch (Exception ex)
        {
            if (!silent)
                SetSettingsStatus("Ошибка обновления: " + ex.Message, UiTheme.Danger);
            AppendLog("[UPDATE] " + ex.Message);
        }
        finally
        {
            if (!silent && btnCheckUpdate != null && !btnCheckUpdate.IsDisposed)
            {
                btnCheckUpdate.Enabled = true;
                btnCheckUpdate.Text = "Проверить обновления";
            }
        }
    }

    private void SaveState()
    {
        try
        {
            var srvs = new JsonObject();
            for (int i = 0; i < Core.SERVICE_NAMES.Length; i++) srvs[Core.SERVICE_NAMES[i]] = srvChecks[i].Checked;
            var cachedSubs = new JsonArray();
            foreach (var sub in subscriptions)
            {
                var subSrvs = new JsonArray();
                foreach (var s in sub.Servers)
                    subSrvs.Add(new JsonObject { ["name"] = s.Name, ["link"] = s.Link, ["ping"] = s.PingMs, ["tcp"] = s.IsTcpOnly });
                cachedSubs.Add(new JsonObject
                {
                    ["id"] = sub.Id,
                    ["name"] = sub.Name,
                    ["url"] = sub.Url,
                    ["summary"] = sub.Summary,
                    ["collapsed"] = sub.Collapsed,
                    ["servers"] = subSrvs
                });
            }

            var st = new JsonObject
            {
                ["raw_input"] = txtLink.Text,
                ["engine_idx"] = swEngine.SelectedIndex,
                ["route_idx"] = swRoute.SelectedIndex,
                ["block_ads"] = chkAds.Checked,
                ["proxy_dom"] = txtProxyDom.Text,
                ["direct_dom"] = txtDirectDom.Text,
                ["proxy_proc"] = txtProxyProc.Text,
                ["direct_proc"] = txtDirectProc.Text,
                ["start_minimized"] = tglStartMinimized.Checked,
                ["auto_connect"] = tglAutoConnect.Checked,
                ["auto_failover"] = tglFailover.Checked,
                ["kill_switch"] = tglKillSwitch.Checked,
                ["toasts_enabled"] = tglToasts.Checked,
                ["theme"] = UiTheme.Current.Id,
                ["snow_enabled"] = tglSnow.Checked,
                ["rain_enabled"] = tglRain.Checked,
                ["sounds_enabled"] = tglSounds.Checked,
                ["widget_enabled"] = tglWidget.Checked,
                ["widget_x"] = miniWidget?.Left ?? -1,
                ["widget_y"] = miniWidget?.Top ?? -1,
                ["custom_bg"] = bgEngine?.CurrentPath ?? "",
                ["skin_folder"] = CustomSkin.FolderPath,
                ["github_repo"] = (txtGithubRepo?.Text ?? "").Trim(),
                ["bg_dim_pct"] = sldBgDim.Value,
                ["sub_summary"] = subSummary,
                ["services"] = srvs,
                ["subscriptions"] = cachedSubs,
                ["selected_link"] = selectedLink
            };
            File.WriteAllText(PathIn("app_state.json"), st.ToJsonString(JsonOpts), new UTF8Encoding(false));
        }
        catch { }
    }

    private void LoadState()
    {
        string f = PathIn("app_state.json");
        if (!File.Exists(f)) return;
        syncingSettings = true;
        try
        {
            var st = JsonNode.Parse(File.ReadAllText(f))?.AsObject();
            if (st == null) return;
            string S(string k) => st[k]?.GetValue<string>() ?? "";
            int I(string k, int max) { int v = st[k]?.GetValue<int>() ?? 0; return v >= 0 && v < max ? v : 0; }

            txtLink.Text = S("raw_input");
            if (txtGithubRepo != null)
            {
                string ghRepo = S("github_repo");
                txtGithubRepo.Text = string.IsNullOrWhiteSpace(ghRepo) ? GitHubUpdater.DefaultRepo : ghRepo;
            }
            swEngine.SelectedIndex = I("engine_idx", swEngine.Options.Length);
            swRoute.SelectedIndex = I("route_idx", swRoute.Options.Length);
            chkAds.Checked = st["block_ads"]?.GetValue<bool>() ?? true;
            txtProxyDom.Text = S("proxy_dom");
            txtDirectDom.Text = S("direct_dom");
            txtProxyProc.Text = S("proxy_proc");
            txtDirectProc.Text = S("direct_proc");
            tglStartMinimized.Checked = st["start_minimized"]?.GetValue<bool>() ?? true;
            tglAutoConnect.Checked = st["auto_connect"]?.GetValue<bool>() ?? false;
            tglFailover.Checked = st["auto_failover"]?.GetValue<bool>() ?? true;
            tglKillSwitch.Checked = st["kill_switch"]?.GetValue<bool>() ?? false;
            tglToasts.Checked = st["toasts_enabled"]?.GetValue<bool>() ?? true;

            string themeId = S("theme");
            if (themeId.Length > 0)
            {
                int tIdx = Array.FindIndex(UiTheme.Themes, t => string.Equals(t.Id, themeId, StringComparison.OrdinalIgnoreCase));
                if (tIdx >= 0) cmbTheme.SelectedIndex = tIdx;
                ApplySelectedTheme(themeId);
            }

            bool snowOn = st["snow_enabled"]?.GetValue<bool>() ?? true;
            bool rainOn = st["rain_enabled"]?.GetValue<bool>() ?? false;
            tglSnow.Checked = snowOn;
            tglRain.Checked = rainOn;
            snowOverlay?.SetEffects(snowOn, rainOn);

            bool soundsOn = st["sounds_enabled"]?.GetValue<bool>() ?? true;
            tglSounds.Checked = soundsOn;
            SoundEffects.Enabled = soundsOn;

            int wx = st["widget_x"]?.GetValue<int>() ?? -1;
            int wy = st["widget_y"]?.GetValue<int>() ?? -1;
            if (wx >= 0 && wy >= 0 && miniWidget != null)
                miniWidget.Location = new Point(wx, wy);

            bool widgetOn = st["widget_enabled"]?.GetValue<bool>() ?? false;
            tglWidget.Checked = widgetOn;
            if (trayWidgetItem != null) trayWidgetItem.Checked = widgetOn;
            SyncWidgetVisibility();

            int dimPct = st["bg_dim_pct"]?.GetValue<int>() ?? 55;
            sldBgDim.Value = Math.Clamp(dimPct, 15, 85);
            bgDimAlpha = (int)Math.Round((sldBgDim.Value / 100.0) * 255.0);

            string skinFolder = S("skin_folder");
            if (!string.IsNullOrEmpty(skinFolder) && Directory.Exists(skinFolder))
            {
                txtSkinFolder.Text = skinFolder;
                CustomSkin.LoadFromFolder(skinFolder);
                lblSkinStatus.Text = CustomSkin.GetStatusReport();
                if (!string.IsNullOrEmpty(CustomSkin.BackgroundPath) && bgEngine.Load(CustomSkin.BackgroundPath, out _))
                    UiTheme.HasCustomBackground = true;
            }

            string customBg = S("custom_bg");
            if (!string.IsNullOrEmpty(customBg) && File.Exists(customBg))
            {
                if (bgEngine.Load(customBg, out _))
                    UiTheme.HasCustomBackground = true;
            }

            subSummary = Core.ParseServerDisplay(S("sub_summary")).CleanName;

            if (st["services"] is JsonObject srvs)
                for (int i = 0; i < Core.SERVICE_NAMES.Length; i++)
                    srvChecks[i].Checked = srvs[Core.SERVICE_NAMES[i]]?.GetValue<bool>() ?? i < 3;

            selectedLink = S("selected_link");
            subscriptions = new List<SubscriptionProfile>();

            if (st["subscriptions"] is JsonArray subsArr && subsArr.Count > 0)
            {
                foreach (var sNode in subsArr)
                {
                    if (sNode is not JsonObject so) continue;
                    var prof = new SubscriptionProfile
                    {
                        Id = so["id"]?.GetValue<string>() ?? Guid.NewGuid().ToString("N")[..8],
                        Name = Core.ParseServerDisplay(so["name"]?.GetValue<string>() ?? "Подписка").CleanName,
                        Url = so["url"]?.GetValue<string>() ?? "",
                        Summary = Core.ParseServerDisplay(so["summary"]?.GetValue<string>() ?? "").CleanName,
                        Collapsed = so["collapsed"]?.GetValue<bool>() ?? false
                    };
                    if (so["servers"] is JsonArray sArr)
                    {
                        foreach (var item in sArr)
                        {
                            if (item is JsonObject o)
                            {
                                string link = o["link"]?.GetValue<string>() ?? "";
                                string rawName = o["name"]?.GetValue<string>() ?? "";
                                int ping = o["ping"]?.GetValue<int>() ?? -2;
                                bool isTcp = o["tcp"]?.GetValue<bool>() ?? false;
                                if (link.Length > 0)
                                {
                                    var (code, cleanName) = Core.ParseServerDisplay(rawName);
                                    prof.Servers.Add(new ServerItem { Name = cleanName, CountryCode = code, Link = link, PingMs = ping, IsTcpOnly = isTcp });
                                }
                            }
                        }
                    }
                    if (prof.Servers.Count > 0) subscriptions.Add(prof);
                }
            }
            else if (st["servers"] is JsonArray arr && arr.Count > 0)
            {
                // Миграция старого одиночного списка в первую подписку
                var prof = new SubscriptionProfile
                {
                    Name = "Основная подписка",
                    Url = txtLink.Text,
                    Summary = subSummary
                };
                foreach (var item in arr)
                {
                    if (item is JsonObject o)
                    {
                        string link = o["link"]?.GetValue<string>() ?? "";
                        string rawName = o["name"]?.GetValue<string>() ?? "";
                        int ping = o["ping"]?.GetValue<int>() ?? -2;
                        bool isTcp = o["tcp"]?.GetValue<bool>() ?? false;
                        if (link.Length > 0)
                        {
                            var (code, cleanName) = Core.ParseServerDisplay(rawName);
                            prof.Servers.Add(new ServerItem { Name = cleanName, CountryCode = code, Link = link, PingMs = ping, IsTcpOnly = isTcp });
                        }
                    }
                }
                if (prof.Servers.Count > 0) subscriptions.Add(prof);
            }

            if (subscriptions.Count > 0)
            {
                PopulateServerList(selectedLink);
                SetStatus($"Готово к запуску ({servers.Count} серв.)", UiTheme.Accent);
            }
        }
        catch { }
        finally { syncingSettings = false; }
    }
}

internal class GiftClickFilter : IMessageFilter
{
    private const int WM_LBUTTONDOWN = 0x0201;
    private readonly MainForm form;

    public GiftClickFilter(MainForm form) => this.form = form;

    public bool PreFilterMessage(ref Message m)
    {
        if (m.Msg == WM_LBUTTONDOWN && form.Visible)
        {
            form.HandleGiftClick(Cursor.Position);
        }
        return false; // Никогда не блокируем обычные клики
    }
}
