using System.Text.Json.Nodes;

namespace ShieldNet;

public static class CustomSkin
{
    private static readonly string[] ImageExts = { ".png", ".jpg", ".jpeg", ".bmp", ".webp", ".gif" };
    private static readonly string[] MediaExts = { ".png", ".jpg", ".jpeg", ".bmp", ".webp", ".gif", ".mp4", ".mov", ".wmv", ".avi", ".mkv" };

    public static string FolderPath { get; private set; } = "";
    public static string BackgroundPath { get; private set; } = "";
    public static Image PowerOffImage { get; private set; }
    public static Image PowerOnImage { get; private set; }
    public static Image ButtonImage { get; private set; }
    public static Image WidgetBgImage { get; private set; }
    public static Image SidebarImage { get; private set; }
    public static Image CardImage { get; private set; }
    public static Image LogoImage { get; private set; }

    public static Color? CustomAccent { get; private set; }
    public static Color? CustomSuccess { get; private set; }
    public static Color? CustomText { get; private set; }
    public static Color? CustomBorder { get; private set; }
    public static bool HasThemeJson { get; private set; }

    public static void Clear()
    {
        FolderPath = "";
        BackgroundPath = "";
        CustomAccent = null;
        CustomSuccess = null;
        CustomText = null;
        CustomBorder = null;
        HasThemeJson = false;
        DisposeImages();
    }

    private static void DisposeImages()
    {
        PowerOffImage?.Dispose(); PowerOffImage = null;
        PowerOnImage?.Dispose(); PowerOnImage = null;
        ButtonImage?.Dispose(); ButtonImage = null;
        WidgetBgImage?.Dispose(); WidgetBgImage = null;
        SidebarImage?.Dispose(); SidebarImage = null;
        CardImage?.Dispose(); CardImage = null;
        LogoImage?.Dispose(); LogoImage = null;
    }

    private static string FindFile(string folder, string baseName, string[] exts)
    {
        foreach (var ext in exts)
        {
            string p = Path.Combine(folder, baseName + ext);
            if (File.Exists(p)) return p;
        }
        return "";
    }

    private static Image LoadSafeImage(string path)
    {
        if (string.IsNullOrEmpty(path) || !File.Exists(path)) return null;
        try
        {
            using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var tmp = Image.FromStream(fs);
            return new Bitmap(tmp);
        }
        catch { return null; }
    }

    private static Color? ParseHex(JsonObject obj, string key)
    {
        string s = obj?[key]?.ToString()?.Trim();
        if (string.IsNullOrEmpty(s)) return null;
        try { return ColorTranslator.FromHtml(s.StartsWith("#") ? s : "#" + s); }
        catch { return null; }
    }

    public static (bool Ok, string Summary) LoadFromFolder(string folder)
    {
        Clear();
        if (string.IsNullOrWhiteSpace(folder) || !Directory.Exists(folder))
            return (false, "Папка не найдена");

        FolderPath = folder;

        BackgroundPath = FindFile(folder, "background", MediaExts);

        string pwrBase = FindFile(folder, "power", ImageExts);
        string pwrOff = FindFile(folder, "power_off", ImageExts);
        string pwrOn = FindFile(folder, "power_on", ImageExts);
        PowerOffImage = LoadSafeImage(pwrOff.Length > 0 ? pwrOff : pwrBase);
        PowerOnImage = LoadSafeImage(pwrOn.Length > 0 ? pwrOn : pwrBase);

        ButtonImage = LoadSafeImage(FindFile(folder, "button", ImageExts));

        string hudFile = FindFile(folder, "widget_bg", ImageExts);
        if (hudFile.Length == 0) hudFile = FindFile(folder, "hud_bg", ImageExts);
        WidgetBgImage = LoadSafeImage(hudFile);

        SidebarImage = LoadSafeImage(FindFile(folder, "sidebar", ImageExts));
        CardImage = LoadSafeImage(FindFile(folder, "card", ImageExts));
        LogoImage = LoadSafeImage(FindFile(folder, "logo", ImageExts));

        string themeFile = Path.Combine(folder, "theme.json");
        if (File.Exists(themeFile))
        {
            try
            {
                var obj = JsonNode.Parse(File.ReadAllText(themeFile))?.AsObject();
                if (obj != null)
                {
                    CustomAccent = ParseHex(obj, "accent");
                    CustomSuccess = ParseHex(obj, "success");
                    CustomText = ParseHex(obj, "text");
                    CustomBorder = ParseHex(obj, "border");
                    HasThemeJson = CustomAccent.HasValue || CustomSuccess.HasValue || CustomText.HasValue || CustomBorder.HasValue;
                }
            }
            catch { }
        }

        var found = new List<string>();
        if (BackgroundPath.Length > 0) found.Add("background");
        if (PowerOffImage != null || PowerOnImage != null) found.Add("power");
        if (ButtonImage != null) found.Add("button");
        if (WidgetBgImage != null) found.Add("widget_bg");
        if (SidebarImage != null) found.Add("sidebar");
        if (CardImage != null) found.Add("card");
        if (LogoImage != null) found.Add("logo");
        if (HasThemeJson) found.Add("theme.json");

        string summary = found.Count > 0
            ? "Применено: " + string.Join(", ", found)
            : "Подходящих файлов не найдено — всё стандартное";
        return (true, summary);
    }

    public static string GetStatusReport()
    {
        if (string.IsNullOrEmpty(FolderPath))
            return "Папка не выбрана — используются стандартные элементы интерфейса.";

        string Line(string label, bool ok, string extra = "") =>
            $"• {label}: {(ok ? "найден" + (extra.Length > 0 ? $" ({extra})" : "") : "стандарт")}";

        return string.Join("\r\n",
            Line("background.* (фон окна)", BackgroundPath.Length > 0, BackgroundPath.Length > 0 ? Path.GetFileName(BackgroundPath) : ""),
            Line("power_off/on.* (кнопка VPN)", PowerOffImage != null || PowerOnImage != null),
            Line("button.* (кнопки)", ButtonImage != null),
            Line("widget_bg.* (мини-худ)", WidgetBgImage != null),
            Line("sidebar.* / card.* / logo.*", SidebarImage != null || CardImage != null || LogoImage != null),
            Line("theme.json (цвета)", HasThemeJson));
    }
}
