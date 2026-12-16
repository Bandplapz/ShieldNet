using System.Diagnostics;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Security;
using System.Security.Principal;
using System.Text;
using System.Text.Json.Nodes;
using Microsoft.Win32;

namespace ShieldNet;

// --- СТРУКТУРЫ СЕРВЕРА ---
public class LinkDetails
{
    public string Scheme = "", Remark = "", Id = "", Address = "", Security = "", Network = "", Sni = "", Fp = "",
        Pbk = "", Sid = "", Spx = "", Flow = "", Encryption = "", Path = "", Host = "", ServiceName = "",
        Alpn = "", GrpcMode = "", Vcn = "", Method = "", Obfs = "", ObfsPassword = "";
    // Фрагментация TLS ClientHello (параметр fm из подписки), null = нет
    public string FragPackets, FragLength, FragDelay;
    public string FinalMask; // исходный JSON fm для streamSettings.finalmask (Xray 26+)
    public int Port = 443;
    public int AlterId = 0;
    public bool AllowInsecure;
}

public class ServerItem
{
    public string Name = "";
    public string Link = "";
    public string CountryCode = "";
    public int PingMs = -2; // -2 = не проверялся, -1 = недоступен, >0 = мс
    public bool IsTcpOnly;
}

public class SubscriptionResult
{
    public List<ServerItem> Servers = new();
    public string ProfileTitle = "";
    public string UserInfo = "";
}

public class SubscriptionProfile
{
    public string Id = Guid.NewGuid().ToString("N")[..8];
    public string Name = "Подписка";
    public string Url = "";
    public string Summary = "";
    public bool Collapsed;
    public List<ServerItem> Servers = new();
}

public static class Core
{
    public const int SOCKS_PORT = 10808;
    public const int HTTP_PORT = 10809;

    // --- УТИЛИТЫ ---
    public static List<string> SplitCsv(string s) =>
        (s ?? "").Split(new[] { ',', ';', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(x => ExtractDomainOrRule(x.Trim()))
            .Where(x => x.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

    public static string ExtractDomainOrRule(string raw)
    {
        string s = (raw ?? "").Trim();
        if (s.Length == 0) return "";
        if (s.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
            s.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            if (Uri.TryCreate(s, UriKind.Absolute, out var uri) && !string.IsNullOrEmpty(uri.Host))
            {
                string host = uri.Host;
                if (host.StartsWith("www.", StringComparison.OrdinalIgnoreCase) && host.Length > 4)
                    host = host.Substring(4);
                return host;
            }
        }
        return s;
    }

    public static string NormalizeDomainsText(string raw)
    {
        var items = (raw ?? "").Split(new[] { ',', ';', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(x => ExtractDomainOrRule(x.Trim()))
            .Where(x => x.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase);
        return string.Join(", ", items);
    }

    public static string UrlDecode(string s)
    {
        var bytes = new List<byte>();
        for (int i = 0; i < s.Length; i++)
        {
            char c = s[i];
            if (c == '%' && i + 2 < s.Length)
            {
                try { bytes.Add(Convert.ToByte(s.Substring(i + 1, 2), 16)); }
                catch { bytes.Add(0); }
                i += 2;
            }
            else if (c == '+') bytes.Add((byte)' ');
            else bytes.AddRange(Encoding.UTF8.GetBytes(c.ToString()));
        }
        return Encoding.UTF8.GetString(bytes.ToArray());
    }

    public static string Base64Decode(string input)
    {
        try
        {
            string s = new string(input.Where(c => !char.IsWhiteSpace(c)).ToArray())
                .Replace('-', '+').Replace('_', '/');
            while (s.Length % 4 != 0) s += "=";
            return Encoding.UTF8.GetString(Convert.FromBase64String(s));
        }
        catch { return ""; }
    }

    public static bool IsIpv4OrCidr(string s)
    {
        int slash = s.IndexOf('/');
        string ip = slash >= 0 ? s.Substring(0, slash) : s;
        if (ip.Count(c => c == '.') != 3) return false;
        return IPAddress.TryParse(ip, out var a) && a.AddressFamily == AddressFamily.InterNetwork;
    }

    // --- СИСТЕМНЫЙ ПРОКСИ WINDOWS ---
    [DllImport("wininet.dll", SetLastError = true)]
    private static extern bool InternetSetOption(IntPtr hInternet, int dwOption, IntPtr lpBuffer, int dwBufferLength);
    private const int INTERNET_OPTION_SETTINGS_CHANGED = 39;
    private const int INTERNET_OPTION_REFRESH = 37;

    public static int FindFreePort(int preferred, int exclude = -1)
    {
        for (int p = preferred; p < preferred + 200; p++)
        {
            if (p == exclude) continue;
            try
            {
                var l = new TcpListener(IPAddress.Loopback, p);
                l.Start();
                l.Stop();
                return p;
            }
            catch { }
        }
        var any = new TcpListener(IPAddress.Loopback, 0);
        any.Start();
        int free = ((IPEndPoint)any.LocalEndpoint).Port;
        any.Stop();
        return free;
    }

    public static void SetWindowsProxy(bool enable, int httpPort = HTTP_PORT)
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Internet Settings", true);
            if (key == null) return;
            key.SetValue("ProxyEnable", enable ? 1 : 0, RegistryValueKind.DWord);
            if (enable)
            {
                key.SetValue("ProxyServer", $"127.0.0.1:{httpPort}", RegistryValueKind.String);
                key.SetValue("ProxyOverride", "localhost;127.*;10.*;172.16.*;192.168.*;<local>", RegistryValueKind.String);
            }
            InternetSetOption(IntPtr.Zero, INTERNET_OPTION_SETTINGS_CHANGED, IntPtr.Zero, 0);
            InternetSetOption(IntPtr.Zero, INTERNET_OPTION_REFRESH, IntPtr.Zero, 0);
        }
        catch { }
    }

    // --- АВТОЗАПУСК WINDOWS (ОБЫЧНЫЙ + ОТ ИМЕНИ АДМИНИСТРАТОРА ЧЕРЕЗ ПЛАНИРОВЩИК) ---
    private const string RUN_REG_PATH = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string AUTOSTART_NAME = "ShieldNet";
    private const string ADMIN_TASK_NAME = "ShieldNet_AutoStart";

    public static bool IsAdmin()
    {
        using var id = WindowsIdentity.GetCurrent();
        return new WindowsPrincipal(id).IsInRole(WindowsBuiltInRole.Administrator);
    }

    public static bool HasAdminAutoStartTask()
    {
        try
        {
            var psi = new ProcessStartInfo("schtasks.exe", $"/Query /TN \"{ADMIN_TASK_NAME}\"")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            using var p = Process.Start(psi);
            p?.WaitForExit(3000);
            return p != null && p.ExitCode == 0;
        }
        catch { return false; }
    }

    public static bool HasRegistryAutoStart()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RUN_REG_PATH, false);
            return key?.GetValue(AUTOSTART_NAME) != null;
        }
        catch { return false; }
    }

    public static (bool Enabled, bool AsAdmin) GetAutoStartStatus()
    {
        if (HasAdminAutoStartTask()) return (true, true);
        if (HasRegistryAutoStart()) return (true, false);
        return (false, false);
    }

    private static void SetRegistryAutoStart(bool enable, string exePath, bool startMinimized)
    {
        using var key = Registry.CurrentUser.OpenSubKey(RUN_REG_PATH, true);
        if (key == null) return;
        if (enable)
        {
            string args = startMinimized ? " --minimized" : "";
            key.SetValue(AUTOSTART_NAME, $"\"{exePath}\"{args}", RegistryValueKind.String);
        }
        else
        {
            key.DeleteValue(AUTOSTART_NAME, false);
        }
    }

    private static bool RunSchtasks(string arguments, bool elevateIfNeeded, out string error)
    {
        error = "";
        try
        {
            bool needElevate = elevateIfNeeded && !IsAdmin();
            var psi = new ProcessStartInfo("schtasks.exe", arguments)
            {
                UseShellExecute = needElevate,
                Verb = needElevate ? "runas" : "",
                CreateNoWindow = !needElevate,
                WindowStyle = ProcessWindowStyle.Hidden,
                RedirectStandardOutput = !needElevate,
                RedirectStandardError = !needElevate
            };
            using var p = Process.Start(psi);
            if (p == null) { error = "Не удалось запустить schtasks.exe"; return false; }
            string stderr = needElevate ? "" : p.StandardError.ReadToEnd();
            p.WaitForExit(15000);
            if (p.ExitCode != 0)
            {
                error = string.IsNullOrWhiteSpace(stderr) ? $"Код ошибки schtasks: {p.ExitCode}" : stderr.Trim();
                return false;
            }
            return true;
        }
        catch (System.ComponentModel.Win32Exception ex) when (ex.NativeErrorCode == 1223)
        {
            error = "Запрос прав администратора (UAC) отменён пользователем.";
            return false;
        }
        catch (Exception ex)
        {
            error = ex.Message;
            return false;
        }
    }

    public static bool ApplyAutoStart(bool enable, bool asAdmin, bool startMinimized, string exePath, out string error)
    {
        error = "";
        if (!enable)
        {
            SetRegistryAutoStart(false, exePath, false);
            if (HasAdminAutoStartTask())
            {
                if (!RunSchtasks($"/Delete /F /TN \"{ADMIN_TASK_NAME}\"", elevateIfNeeded: true, out error))
                    return false;
            }
            return true;
        }

        if (!asAdmin)
        {
            if (HasAdminAutoStartTask())
            {
                if (!RunSchtasks($"/Delete /F /TN \"{ADMIN_TASK_NAME}\"", elevateIfNeeded: true, out error))
                    return false;
            }
            SetRegistryAutoStart(true, exePath, startMinimized);
            return true;
        }

        // Автозапуск от имени администратора без UAC при входе в систему через Планировщик задач
        string userId = SecurityElement.Escape(WindowsIdentity.GetCurrent().Name);
        string cmd = SecurityElement.Escape(exePath);
        string workDir = SecurityElement.Escape(Path.GetDirectoryName(exePath) ?? AppContext.BaseDirectory);
        string argsXml = startMinimized ? "\n      <Arguments>--minimized</Arguments>" : "";

        string xml = $@"<?xml version=""1.0"" encoding=""UTF-16""?>
<Task version=""1.2"" xmlns=""http://schemas.microsoft.com/windows/2004/02/mit/task"">
  <RegistrationInfo>
    <Description>Автозапуск ShieldNet от имени администратора</Description>
  </RegistrationInfo>
  <Triggers>
    <LogonTrigger>
      <Enabled>true</Enabled>
      <UserId>{userId}</UserId>
    </LogonTrigger>
  </Triggers>
  <Principals>
    <Principal id=""Author"">
      <UserId>{userId}</UserId>
      <LogonType>InteractiveToken</LogonType>
      <RunLevel>HighestAvailable</RunLevel>
    </Principal>
  </Principals>
  <Settings>
    <MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy>
    <DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries>
    <StopIfGoingOnBatteries>false</StopIfGoingOnBatteries>
    <AllowHardTerminate>true</AllowHardTerminate>
    <StartWhenAvailable>true</StartWhenAvailable>
    <RunOnlyIfNetworkAvailable>false</RunOnlyIfNetworkAvailable>
    <AllowStartOnDemand>true</AllowStartOnDemand>
    <Enabled>true</Enabled>
    <Hidden>false</Hidden>
    <RunOnlyIfIdle>false</RunOnlyIfIdle>
    <WakeToRun>false</WakeToRun>
    <ExecutionTimeLimit>PT0S</ExecutionTimeLimit>
    <Priority>7</Priority>
  </Settings>
  <Actions Context=""Author"">
    <Exec>
      <Command>{cmd}</Command>{argsXml}
      <WorkingDirectory>{workDir}</WorkingDirectory>
    </Exec>
  </Actions>
</Task>";

        string tmpXml = Path.Combine(Path.GetTempPath(), "ShieldNet_AutoStart.xml");
        try
        {
            File.WriteAllText(tmpXml, xml, Encoding.Unicode);
            if (!RunSchtasks($"/Create /F /TN \"{ADMIN_TASK_NAME}\" /XML \"{tmpXml}\"", elevateIfNeeded: true, out error))
                return false;
            // Убираем дубль из обычного Run-реестра
            SetRegistryAutoStart(false, exePath, false);
            return true;
        }
        finally
        {
            try { if (File.Exists(tmpXml)) File.Delete(tmpXml); } catch { }
        }
    }

    // --- ПАРСЕР ССЫЛОК ---
    public static LinkDetails ParseLinkDetails(string raw)
    {
        string link = raw.Trim();
        var d = new LinkDetails();
        int schemePos = link.IndexOf("://", StringComparison.Ordinal);
        if (schemePos < 0) throw new Exception("Неверный формат ссылки");

        d.Scheme = link.Substring(0, schemePos).ToLowerInvariant();
        if (d.Scheme == "hysteria2") d.Scheme = "hy2";

        if (d.Scheme == "vmess")
        {
            string b64 = link.Substring(schemePos + 3).Trim();
            int hashIdx = b64.IndexOf('#');
            if (hashIdx >= 0) b64 = b64.Substring(0, hashIdx);
            string jsonStr = Base64Decode(b64);
            var obj = JsonNode.Parse(jsonStr)?.AsObject() ?? throw new Exception("Неверный формат vmess://");
            string J(string k, string def = "") => obj[k]?.ToString() ?? def;
            d.Address = J("add");
            d.Port = int.TryParse(J("port", "443"), out int vp) ? vp : 443;
            d.Id = J("id");
            d.AlterId = int.TryParse(J("aid", "0"), out int aid) ? aid : 0;
            d.Network = J("net", "tcp");
            if (string.IsNullOrEmpty(d.Network)) d.Network = "tcp";
            d.Host = J("host");
            d.Path = J("path", "/");
            if (string.IsNullOrEmpty(d.Path)) d.Path = "/";
            d.Sni = J("sni", string.IsNullOrEmpty(d.Host) ? d.Address : d.Host);
            d.Security = J("tls") == "tls" ? "tls" : "none";
            d.Fp = J("fp", "chrome");
            d.Alpn = J("alpn");
            d.Encryption = J("scy", "auto");
            d.Remark = J("ps", $"{d.Address}:{d.Port}");
            return d;
        }

        if (d.Scheme != "vless" && d.Scheme != "trojan" && d.Scheme != "ss" && d.Scheme != "hy2")
            throw new Exception("Поддерживаются vless://, trojan://, vmess://, ss://, hy2://");

        string rest = link.Substring(schemePos + 3);
        int hashPos = rest.IndexOf('#');
        if (hashPos >= 0)
        {
            d.Remark = UrlDecode(rest.Substring(hashPos + 1)).Trim();
            rest = rest.Substring(0, hashPos);
        }

        var prm = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        int qPos = rest.IndexOf('?');
        if (qPos >= 0)
        {
            string query = rest.Substring(qPos + 1);
            rest = rest.Substring(0, qPos);
            foreach (var kv in query.Split('&'))
            {
                int eq = kv.IndexOf('=');
                if (eq >= 0) prm[kv.Substring(0, eq)] = UrlDecode(kv.Substring(eq + 1));
            }
        }

        int atPos = rest.IndexOf('@');
        if (d.Scheme == "ss" && atPos < 0)
        {
            string decodedSs = Base64Decode(rest);
            atPos = decodedSs.IndexOf('@');
            if (atPos < 0) throw new Exception("Неверный формат ss://");
            rest = decodedSs;
        }
        if (atPos < 0) throw new Exception("Отсутствует UUID/пароль");

        string userPart = rest.Substring(0, atPos);
        if (d.Scheme == "ss")
        {
            string cred = userPart.Contains(':') ? userPart : Base64Decode(UrlDecode(userPart));
            int colonCred = cred.IndexOf(':');
            if (colonCred < 0) throw new Exception("Неверный формат метода/пароля ss://");
            d.Method = cred.Substring(0, colonCred);
            d.Id = cred.Substring(colonCred + 1);
        }
        else
        {
            d.Id = UrlDecode(userPart);
        }

        string hostport = rest.Substring(atPos + 1);

        int colonPos = hostport.LastIndexOf(':');
        int bracketClose = hostport.LastIndexOf(']');
        if (colonPos >= 0 && colonPos > bracketClose)
        {
            d.Address = hostport.Substring(0, colonPos);
            string portStr = hostport.Substring(colonPos + 1).Trim('/');
            if (!int.TryParse(portStr, out d.Port) || d.Port <= 0 || d.Port > 65535)
                throw new Exception("Неверный порт: " + portStr);
        }
        else
        {
            d.Address = hostport.Trim('/');
            d.Port = 443;
        }
        // IPv6 в квадратных скобках: [::1]
        if (d.Address.StartsWith("[") && d.Address.EndsWith("]"))
            d.Address = d.Address.Substring(1, d.Address.Length - 2);

        if (string.IsNullOrEmpty(d.Remark)) d.Remark = $"{d.Address}:{d.Port}";

        string P(string k, string def) => prm.TryGetValue(k, out var v) && !string.IsNullOrEmpty(v) ? v : def;

        d.Security = P("security", (d.Scheme == "trojan" || d.Scheme == "hy2") ? "tls" : "none");
        d.Network = P("type", "tcp");
        d.Sni = P("sni", d.Address);
        d.Fp = P("fp", "chrome");
        d.Pbk = P("pbk", "");
        d.Sid = P("sid", "");
        d.Spx = P("spx", "/");
        d.Flow = P("flow", "");
        d.Encryption = P("encryption", "none");
        d.Path = P("path", "/");
        d.Host = P("host", d.Sni);
        d.ServiceName = P("serviceName", "");
        d.AllowInsecure = P("allowInsecure", "0") == "1" || P("insecure", "0") == "1";
        d.Alpn = P("alpn", "");
        d.GrpcMode = P("mode", "");
        d.Vcn = P("vcn", "");
        d.Obfs = P("obfs", "");
        d.ObfsPassword = P("obfs-password", "");

        // fm={"tcp":[{"type":"fragment","settings":{"delay":"0","length":"11-24","packets":"tlshello"}}]}
        string fm = P("fm", "");
        if (fm.Length > 0)
        {
            try
            {
                var root = JsonNode.Parse(fm);
                if (root is JsonObject) d.FinalMask = fm;
                if (root?["tcp"] is JsonArray tcp)
                    foreach (var item in tcp)
                        if (item?["type"]?.ToString() == "fragment" && item["settings"] is JsonObject fs)
                        {
                            d.FragPackets = fs["packets"]?.ToString() ?? "tlshello";
                            d.FragLength = fs["length"]?.ToString() ?? "10-20";
                            d.FragDelay = fs["delay"]?.ToString() ?? "0";
                        }
            }
            catch { }
        }
        return d;
    }

    // --- ЗАГРУЗКА ПОДПИСКИ ---
    // Стабильный идентификатор устройства (панели Remnawave и др. без него отдают
    // заглушку "Приложение не поддерживается")
    public static string GetHwid()
    {
        string mg = "";
        try
        {
            using var k = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64)
                .OpenSubKey(@"SOFTWARE\Microsoft\Cryptography");
            mg = k?.GetValue("MachineGuid")?.ToString() ?? "";
        }
        catch { }
        if (mg.Length == 0) mg = Environment.MachineName + Environment.UserName;
        var hash = System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes("MyVPN:" + mg));
        return Convert.ToHexString(hash).ToLowerInvariant().Substring(0, 16);
    }

    private static async Task<(string Body, string ProfileTitle, string UserInfo)> HttpGetInternal(string url, bool useProxy)
    {
        using var handler = new HttpClientHandler { UseProxy = useProxy };
        using var http = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(20) };
        http.DefaultRequestHeaders.UserAgent.ParseAdd("v2rayN/6.0");
        http.DefaultRequestHeaders.Add("x-hwid", GetHwid());
        http.DefaultRequestHeaders.Add("x-device-os", "Windows");
        http.DefaultRequestHeaders.Add("x-ver-os", Environment.OSVersion.Version.Major.ToString());
        http.DefaultRequestHeaders.Add("x-device-model", Environment.MachineName);

        using var resp = await http.GetAsync(url);
        resp.EnsureSuccessStatusCode();
        string body = await resp.Content.ReadAsStringAsync();

        string title = "";
        if (resp.Headers.TryGetValues("Profile-Title", out var tVals))
        {
            string rawTitle = tVals.FirstOrDefault() ?? "";
            if (rawTitle.StartsWith("base64:", StringComparison.OrdinalIgnoreCase))
                title = Base64Decode(rawTitle.Substring(7)).Trim();
            else
                title = rawTitle.Trim();
        }

        string userInfo = "";
        if (resp.Headers.TryGetValues("Subscription-Userinfo", out var uVals))
            userInfo = uVals.FirstOrDefault() ?? "";

        return (body, title, userInfo);
    }

    public static async Task<(string Body, string ProfileTitle, string UserInfo)> HttpGet(string url)
    {
        try
        {
            // Сначала напрямую (чтобы не сломаться о зависший системный прокси), при ошибке — через системный прокси
            return await HttpGetInternal(url, useProxy: false);
        }
        catch (Exception firstEx)
        {
            try
            {
                return await HttpGetInternal(url, useProxy: true);
            }
            catch
            {
                throw new Exception("Не удалось скачать подписку: " + firstEx.Message);
            }
        }
    }

    public static async Task<SubscriptionResult> FetchServers(string rawInput)
    {
        var result = new SubscriptionResult();
        string content = (rawInput ?? "").Trim();
        if (content.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
            content.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            var (body, title, userInfo) = await HttpGet(content);
            result.ProfileTitle = title;
            result.UserInfo = userInfo;
            content = body.Trim();
            string decoded = Base64Decode(content);
            if (decoded.Contains("://")) content = decoded;
        }

        foreach (var l in content.Split('\n'))
        {
            string line = l.Trim();
            if (line.StartsWith("vless://", StringComparison.OrdinalIgnoreCase) ||
                line.StartsWith("trojan://", StringComparison.OrdinalIgnoreCase) ||
                line.StartsWith("vmess://", StringComparison.OrdinalIgnoreCase) ||
                line.StartsWith("ss://", StringComparison.OrdinalIgnoreCase) ||
                line.StartsWith("hy2://", StringComparison.OrdinalIgnoreCase) ||
                line.StartsWith("hysteria2://", StringComparison.OrdinalIgnoreCase))
            {
                try
                {
                    var d = ParseLinkDetails(line);
                    var (code, cleanName) = ParseServerDisplay(d.Remark);
                    result.Servers.Add(new ServerItem
                    {
                        Name = cleanName,
                        CountryCode = code,
                        Link = line,
                        PingMs = -2
                    });
                }
                catch { }
            }
        }
        if (result.Servers.Count == 0) throw new Exception("Не найдено рабочих ключей (vless/trojan/vmess/ss/hy2)");
        return result;
    }

    public static string FormatSubscriptionSummary(string title, string userInfo)
    {
        var parts = new List<string>();
        if (!string.IsNullOrWhiteSpace(title))
        {
            string cleanTitle = ParseServerDisplay(title).CleanName;
            if (!string.IsNullOrWhiteSpace(cleanTitle)) parts.Add(cleanTitle);
        }

        if (!string.IsNullOrWhiteSpace(userInfo))
        {
            long upload = 0, download = 0, total = 0, expire = 0;
            foreach (var kv in userInfo.Split(';'))
            {
                var p = kv.Trim().Split('=', 2);
                if (p.Length != 2) continue;
                long.TryParse(p[1].Trim(), out long val);
                switch (p[0].Trim().ToLowerInvariant())
                {
                    case "upload": upload = val; break;
                    case "download": download = val; break;
                    case "total": total = val; break;
                    case "expire": expire = val; break;
                }
            }

            string FmtBytes(long b) => b >= 1024L * 1024 * 1024
                ? $"{b / (1024.0 * 1024 * 1024):0.#} ГБ"
                : $"{b / (1024.0 * 1024):0} МБ";

            long used = upload + download;
            if (total > 0)
            {
                long left = Math.Max(0, total - used);
                parts.Add($"Осталось {FmtBytes(left)} из {FmtBytes(total)}");
            }
            else if (used > 0)
            {
                parts.Add(FmtBytes(used));
            }

            if (expire > 0)
            {
                var dt = DateTimeOffset.FromUnixTimeSeconds(expire).LocalDateTime;
                parts.Add($"до {dt:dd.MM.yyyy}");
            }
        }
        return string.Join(" • ", parts);
    }

    public static async Task<string> FetchExternalIpAsync(int httpProxyPort = 0)
    {
        try
        {
            using var handler = new HttpClientHandler
            {
                UseProxy = httpProxyPort > 0,
                Proxy = httpProxyPort > 0 ? new WebProxy($"http://127.0.0.1:{httpProxyPort}") : null
            };
            using var http = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(4) };
            try
            {
                string json = await http.GetStringAsync("http://ip-api.com/json/?fields=status,countryCode,query");
                var node = JsonNode.Parse(json);
                if (node?["status"]?.ToString() == "success")
                {
                    string ip = node["query"]?.ToString() ?? "";
                    string cc = node["countryCode"]?.ToString() ?? "";
                    if (ip.Length > 0) return cc.Length > 0 ? $"{ip} ({cc})" : ip;
                }
            }
            catch { }
            return (await http.GetStringAsync("https://api.ipify.org")).Trim();
        }
        catch { return ""; }
    }

    public static async Task<(long UpBytes, long DownBytes)> QueryTrafficTotalsAsync(string engine, int apiPort)
    {
        if (apiPort <= 0) return (0, 0);
        try
        {
            using var http = new HttpClient { Timeout = TimeSpan.FromMilliseconds(700) };
            if (engine == "xray")
            {
                string json = await http.GetStringAsync($"http://127.0.0.1:{apiPort}/debug/vars");
                var node = JsonNode.Parse(json)?["stats"]?["outbound"]?["proxy"];
                if (node == null) return (0, 0);
                long up = node["uplink"]?.GetValue<long>() ?? 0;
                long down = node["downlink"]?.GetValue<long>() ?? 0;
                return (up, down);
            }
            else
            {
                string json = await http.GetStringAsync($"http://127.0.0.1:{apiPort}/connections");
                var node = JsonNode.Parse(json);
                if (node == null) return (0, 0);
                long up = node["uploadTotal"]?.GetValue<long>() ?? 0;
                long down = node["downloadTotal"]?.GetValue<long>() ?? 0;
                return (up, down);
            }
        }
        catch { return (0, 0); }
    }

    // --- KILL SWITCH (БЛОКИРОВКА ТРАФИКА ЧЕРЕЗ WINDOWS FIREWALL ПРИ ОБРЫВЕ VPN) ---
    private const string KS_RULE_BLOCK = "ShieldNet_KillSwitch_Block";
    private const string KS_RULE_ALLOW_XRAY = "ShieldNet_KillSwitch_AllowXray";
    private const string KS_RULE_ALLOW_SB = "ShieldNet_KillSwitch_AllowSingBox";

    public static void SetKillSwitchFirewall(bool enable, string appDir)
    {
        try
        {
            if (!IsAdmin()) return;
            void RunNetsh(string args)
            {
                using var p = Process.Start(new ProcessStartInfo("netsh.exe", args)
                {
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                });
                p?.WaitForExit(3000);
            }

            RunNetsh($"advfirewall firewall delete rule name=\"{KS_RULE_BLOCK}\"");
            RunNetsh($"advfirewall firewall delete rule name=\"{KS_RULE_ALLOW_XRAY}\"");
            RunNetsh($"advfirewall firewall delete rule name=\"{KS_RULE_ALLOW_SB}\"");

            if (enable)
            {
                string xrayExe = Path.Combine(appDir, "xray.exe");
                string sbExe = Path.Combine(appDir, "sing-box.exe");
                if (File.Exists(xrayExe))
                    RunNetsh($"advfirewall firewall add rule name=\"{KS_RULE_ALLOW_XRAY}\" dir=out action=allow program=\"{xrayExe}\" enable=yes");
                if (File.Exists(sbExe))
                    RunNetsh($"advfirewall firewall add rule name=\"{KS_RULE_ALLOW_SB}\" dir=out action=allow program=\"{sbExe}\" enable=yes");
                // Разрешаем loopback и локальную сеть, остальной исходящий трафик блокируем до восстановления VPN
                RunNetsh($"advfirewall firewall add rule name=\"{KS_RULE_BLOCK}\" dir=out action=block remoteip=0.0.0.0-9.255.255.255,11.0.0.0-126.255.255.255,128.0.0.0-169.253.255.255,169.255.0.0-172.15.255.255,172.32.0.0-192.167.255.255,192.169.0.0-255.255.255.255 enable=yes");
            }
        }
        catch { }
    }

    // --- ВСТРОЕННЫЙ СПИДТЕСТ (МБИТ/С) ---
    public static async Task<double> RunSpeedTestAsync(ServerItem server, string appDir, Action<double> onLiveMbps, CancellationToken ct)
    {
        string xrayPath = Path.Combine(appDir, "xray.exe");
        if (!File.Exists(xrayPath)) throw new Exception("Для спидтеста нужен xray.exe");

        int sp = FindFreePort(18820);
        int hp = FindFreePort(18821, exclude: sp);
        var cfg = BuildXrayConfig(server.Link, "global", new(), new(), new(), new(), new(), false, sp, hp);
        string cfgPath = Path.Combine(Path.GetTempPath(), $"shieldnet_spd_{Environment.ProcessId}.json");
        Process proc = null;

        try
        {
            File.WriteAllText(cfgPath, cfg.ToJsonString(), new UTF8Encoding(false));
            proc = Process.Start(new ProcessStartInfo(xrayPath, $"run -c \"{cfgPath}\"")
            {
                WorkingDirectory = appDir,
                UseShellExecute = false,
                CreateNoWindow = true
            });
            if (proc == null) throw new Exception("Не удалось запустить xray.exe");
            if (!await WaitForPortReadyAsync(hp, proc, 2500))
                throw new Exception("Не удалось открыть порт теста");

            using var handler = new HttpClientHandler
            {
                Proxy = new WebProxy($"http://127.0.0.1:{hp}"),
                UseProxy = true,
                AutomaticDecompression = DecompressionMethods.None
            };
            using var http = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(12) };
            HttpResponseMessage resp = null;
            foreach (var testUrl in new[]
            {
                "http://speed.cloudflare.com/__down?bytes=10485760",
                "http://cachefly.cachefly.net/10mb.test"
            })
            {
                try
                {
                    var r = await http.GetAsync(testUrl, HttpCompletionOption.ResponseHeadersRead, ct);
                    if (r.IsSuccessStatusCode) { resp = r; break; }
                    r.Dispose();
                }
                catch when (!ct.IsCancellationRequested) { }
            }
            if (resp == null) throw new Exception("Сервер не ответил на тестовый запрос");
            using var _ = resp;

            using var stream = await resp.Content.ReadAsStreamAsync(ct);
            var buf = new byte[65536];
            long totalBytes = 0;
            var sw = Stopwatch.StartNew();
            var lastReport = 0L;

            while (!ct.IsCancellationRequested)
            {
                int read = await stream.ReadAsync(buf, 0, buf.Length, ct);
                if (read <= 0) break;
                totalBytes += read;
                long elapsed = sw.ElapsedMilliseconds;
                if (elapsed - lastReport >= 180 && elapsed > 80)
                {
                    lastReport = elapsed;
                    double mbps = (totalBytes * 8.0) / (elapsed / 1000.0) / 1_000_000.0;
                    onLiveMbps?.Invoke(mbps);
                }
                if (elapsed >= 7000) break; // Ограничиваем замер 7 секундами для комфорта
            }
            sw.Stop();
            double sec = Math.Max(0.1, sw.Elapsed.TotalSeconds);
            return (totalBytes * 8.0) / sec / 1_000_000.0;
        }
        finally
        {
            if (proc != null)
            {
                try { if (!proc.HasExited) proc.Kill(true); } catch { }
                try { proc.Dispose(); } catch { }
            }
            try { if (File.Exists(cfgPath)) File.Delete(cfgPath); } catch { }
        }
    }

    // --- ОПРЕДЕЛЕНИЕ СТРАНЫ И ОЧИСТКА НАЗВАНИЯ ---
    public static (string CountryCode, string CleanName) ParseServerDisplay(string rawName)
    {
        string s = rawName ?? "";
        string code = "";

        // 1. Вытаскиваем флаг-эмодзи (Regional Indicator Symbols: U+1F1E6..U+1F1FF)
        var sb = new StringBuilder(s.Length);
        var ri = new List<char>();
        for (int i = 0; i < s.Length; i++)
        {
            if (char.IsHighSurrogate(s[i]) && i + 1 < s.Length && char.IsLowSurrogate(s[i + 1]))
            {
                int cp = char.ConvertToUtf32(s[i], s[i + 1]);
                i++;
                if (cp >= 0x1F1E6 && cp <= 0x1F1FF)
                {
                    ri.Add((char)('A' + (cp - 0x1F1E6)));
                    if (ri.Count == 2 && code.Length == 0)
                        code = new string(ri.ToArray());
                    continue;
                }
                // Пропускаем декоративные эмодзи (ракета, палочка, телефон и т.д.), которые в GDI+ рисуются криво
                if (cp >= 0x1F300) continue;
            }
            // Пропускаем символы-молнии, variation selectors и прочий мусор
            if (s[i] == '\u26A1' || s[i] == '\uFE0F' || s[i] == '\u200D') continue;
            sb.Append(s[i]);
        }

        string clean = string.Join(" ", sb.ToString().Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries)).Trim();
        if (clean.Length == 0) clean = rawName?.Trim() ?? "Сервер";

        // 2. Если флага не было, определяем страну по названию
        if (code.Length == 0)
        {
            string low = clean.ToLowerInvariant();
            if (low.Contains("герман") || low.Contains("germany") || low.Contains("frankfurt")) code = "DE";
            else if (low.Contains("нидерланд") || low.Contains("netherland") || low.Contains("amsterdam")) code = "NL";
            else if (low.Contains("польш") || low.Contains("poland") || low.Contains("warsaw")) code = "PL";
            else if (low.Contains("финлянд") || low.Contains("finland") || low.Contains("helsinki")) code = "FI";
            else if (low.Contains("швец") || low.Contains("sweden") || low.Contains("stockholm")) code = "SE";
            else if (low.Contains("росси") || low.Contains("рф") || low.Contains("russia") || low.Contains("москв")) code = "RU";
            else if (low.Contains("сша") || low.Contains("usa") || low.Contains("united states")) code = "US";
            else if (low.Contains("великобрит") || low.Contains("uk") || low.Contains("london")) code = "GB";
            else if (low.Contains("франц") || low.Contains("france") || low.Contains("paris")) code = "FR";
            else if (low.Contains("турц") || low.Contains("turkey")) code = "TR";
            else if (low.Contains("казах") || low.Contains("kazakh")) code = "KZ";
            else if (low.Contains("белые списки") || low.Contains("whitelist")) code = "WL";
        }

        return (code, clean);
    }

    // --- ПИНГ: РЕАЛЬНЫЙ URL-ТЕСТ ЧЕРЕЗ XRAY (С FALLBACK НА TCP) ---
    public static async Task<int[]> MeasureRealLatenciesAsync(IReadOnlyList<ServerItem> servers, string appDir)
    {
        var results = Enumerable.Repeat(-1, servers.Count).ToArray();
        if (servers.Count == 0) return results;

        string xrayPath = Path.Combine(appDir, "xray.exe");
        if (!File.Exists(xrayPath))
        {
            var tcp = await Task.WhenAll(servers.Select(s => MeasureTcpPing(s.Link)));
            return tcp;
        }

        int basePort = FindFreePort(18500);
        var inbounds = new JsonArray();
        var outbounds = new JsonArray();
        var rules = new JsonArray();
        var validIndices = new List<int>();

        for (int i = 0; i < servers.Count; i++)
        {
            try
            {
                int port = basePort + i;
                var single = BuildXrayConfig(servers[i].Link, "global", new(), new(), new(), new(), new(), false, port + 1000, port);
                var inb = single["inbounds"]![1]!.DeepClone().AsObject();
                inb["tag"] = $"in-{i}";
                inb["port"] = port;
                inbounds.Add(inb);

                var outb = single["outbounds"]![0]!.DeepClone().AsObject();
                outb["tag"] = $"out-{i}";
                outbounds.Add(outb);

                rules.Add(new JsonObject
                {
                    ["type"] = "field",
                    ["inboundTag"] = new JsonArray($"in-{i}"),
                    ["outboundTag"] = $"out-{i}"
                });
                validIndices.Add(i);
            }
            catch { }
        }

        if (validIndices.Count == 0) return results;

        var multiCfg = new JsonObject
        {
            ["log"] = new JsonObject { ["loglevel"] = "none" },
            ["inbounds"] = inbounds,
            ["outbounds"] = outbounds,
            ["routing"] = new JsonObject { ["rules"] = rules }
        };

        string cfgPath = Path.Combine(Path.GetTempPath(), $"shieldnet_ping_{Environment.ProcessId}.json");
        Process proc = null;
        try
        {
            File.WriteAllText(cfgPath, multiCfg.ToJsonString(), new UTF8Encoding(false));
            proc = Process.Start(new ProcessStartInfo(xrayPath, $"run -c \"{cfgPath}\"")
            {
                WorkingDirectory = appDir,
                UseShellExecute = false,
                CreateNoWindow = true
            });
            if (proc == null) return results;

            await Task.Delay(700);
            if (proc.HasExited) return results;

            // Ограничиваем параллельность до 4 одновременных туннелей, чтобы не душить CPU/DNS
            using var sem = new SemaphoreSlim(4);
            var tasks = validIndices.Select(async i =>
            {
                await sem.WaitAsync();
                try
                {
                    using var handler = new HttpClientHandler
                    {
                        Proxy = new WebProxy($"http://127.0.0.1:{basePort + i}"),
                        UseProxy = true,
                        AutomaticDecompression = DecompressionMethods.None
                    };
                    using var http = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(7) };

                    // Первый запрос прогревает туннель; второй измеряет чистую задержку без лишнего двойного TLS
                    using var r1 = await http.GetAsync("http://connectivitycheck.gstatic.com/generate_204");
                    if (!r1.IsSuccessStatusCode) return (i, -1);

                    using var cts2 = new CancellationTokenSource(TimeSpan.FromSeconds(4));
                    var sw = Stopwatch.StartNew();
                    using var r2 = await http.GetAsync("http://connectivitycheck.gstatic.com/generate_204", cts2.Token);
                    sw.Stop();
                    return (i, r2.IsSuccessStatusCode ? Math.Max(1, (int)sw.ElapsedMilliseconds) : -1);
                }
                catch
                {
                    return (i, -1);
                }
                finally
                {
                    sem.Release();
                }
            });

            foreach (var (idx, ms) in await Task.WhenAll(tasks))
                results[idx] = ms;
        }
        catch { }
        finally
        {
            if (proc != null)
            {
                try { if (!proc.HasExited) proc.Kill(true); } catch { }
                try { proc.Dispose(); } catch { }
            }
            try { if (File.Exists(cfgPath)) File.Delete(cfgPath); } catch { }
        }

        return results;
    }

    public static async Task<(int[] Pings, bool[] IsTcp)> MeasureLatenciesSmartAsync(IReadOnlyList<ServerItem> servers, string appDir)
    {
        int[] real = await MeasureRealLatenciesAsync(servers, appDir);
        bool[] isTcp = new bool[servers.Count];

        // Для серверов, не ответивших на gstatic (например, мобильные/особые ноды), проверяем TCP доступность порта
        var tcpTasks = new List<Task<(int idx, int tcp)>>();
        for (int i = 0; i < servers.Count; i++)
        {
            if (real[i] <= 0)
            {
                int idx = i;
                tcpTasks.Add(Task.Run(async () => (idx, await MeasureTcpPing(servers[idx].Link))));
            }
        }
        if (tcpTasks.Count > 0)
        {
            foreach (var (idx, tcp) in await Task.WhenAll(tcpTasks))
            {
                if (tcp > 0)
                {
                    real[idx] = tcp;
                    isTcp[idx] = true;
                }
            }
        }
        return (real, isTcp);
    }

    public static async Task<bool> WaitForPortReadyAsync(int port, Process proc, int timeoutMs = 2500)
    {
        var sw = Stopwatch.StartNew();
        while (sw.ElapsedMilliseconds < timeoutMs)
        {
            if (proc == null || proc.HasExited) return false;
            try
            {
                using var c = new TcpClient();
                using var cts = new CancellationTokenSource(120);
                await c.ConnectAsync(IPAddress.Loopback, port, cts.Token);
                return true;
            }
            catch { }
            await Task.Delay(20);
        }
        return proc != null && !proc.HasExited;
    }

    // --- ПИНГ (TCP-подключение, таймаут 2 сек) ---
    public static async Task<int> MeasureTcpPing(string link)
    {
        try
        {
            var d = ParseLinkDetails(link);
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(2));
            var addrs = await Dns.GetHostAddressesAsync(d.Address, cts.Token);
            if (addrs.Length == 0) return -1;
            var target = addrs.FirstOrDefault(a => a.AddressFamily == AddressFamily.InterNetwork) ?? addrs[0];
            using var client = new TcpClient(target.AddressFamily);
            var sw = System.Diagnostics.Stopwatch.StartNew();
            await client.ConnectAsync(target, d.Port, cts.Token);
            return Math.Max(1, (int)sw.ElapsedMilliseconds);
        }
        catch { return -1; }
    }

    // --- СПИСКИ СЕРВИСОВ ---
    public static readonly string[] SERVICE_NAMES =
    {
        "YouTube", "Discord", "ChatGPT / OpenAI", "Telegram",
        "Instagram / Facebook", "X (Twitter)", "Steam", "Twitch"
    };

    public static readonly Dictionary<string, string[]> XRAY_GEOSITES = new()
    {
        ["YouTube"] = new[] { "geosite:youtube" },
        ["Discord"] = new[] { "geosite:discord" },
        ["ChatGPT / OpenAI"] = new[] { "geosite:openai" },
        ["Telegram"] = new[] { "geosite:telegram" },
        ["Instagram / Facebook"] = new[] { "geosite:instagram", "geosite:facebook" },
        ["X (Twitter)"] = new[] { "geosite:twitter" },
        ["Steam"] = new[] { "geosite:steam" },
        ["Twitch"] = new[] { "geosite:twitch" },
    };

    public static readonly Dictionary<string, string[]> SINGBOX_DOMAINS = new()
    {
        ["YouTube"] = new[] { "youtube.com", "youtu.be", "googlevideo.com", "ytimg.com" },
        ["Discord"] = new[] { "discord.com", "discordapp.com", "discord.gg", "discord.media" },
        ["ChatGPT / OpenAI"] = new[] { "openai.com", "chatgpt.com", "oaistatic.com", "oaiusercontent.com" },
        ["Telegram"] = new[] { "telegram.org", "t.me", "tdesktop.com", "telegra.ph" },
        ["Instagram / Facebook"] = new[] { "instagram.com", "cdninstagram.com", "facebook.com", "fbcdn.net" },
        ["X (Twitter)"] = new[] { "x.com", "twitter.com", "twimg.com" },
        ["Steam"] = new[] { "steampowered.com", "steamcommunity.com", "steamstatic.com" },
        ["Twitch"] = new[] { "twitch.tv", "ttvnw.net", "jtvnw.net" },
    };

    private static JsonArray Arr(IEnumerable<string> items)
    {
        var a = new JsonArray();
        foreach (var i in items) a.Add(i);
        return a;
    }
    private static JsonArray Arr(params string[] items) => Arr((IEnumerable<string>)items);

    // --- ГЕНЕРАЦИЯ КОНФИГА XRAY ---
    public static JsonObject BuildXrayConfig(string link, string routeMode, List<string> services,
        List<string> customProxy, List<string> customDirect, List<string> proxyProcs, List<string> directProcs,
        bool blockAds, int socksPort = SOCKS_PORT, int httpPort = HTTP_PORT, int metricsPort = 0)
    {
        var d = ParseLinkDetails(link);
        var stream = new JsonObject { ["network"] = d.Network, ["security"] = d.Security };
        if (d.Security == "reality")
        {
            stream["realitySettings"] = new JsonObject
            {
                ["show"] = false, ["fingerprint"] = d.Fp, ["serverName"] = d.Sni,
                ["publicKey"] = d.Pbk, ["shortId"] = d.Sid, ["spiderX"] = d.Spx
            };
        }
        else if (d.Security == "tls")
        {
            var tlsS = new JsonObject { ["serverName"] = d.Sni, ["fingerprint"] = d.Fp, ["allowInsecure"] = d.AllowInsecure };
            if (d.Alpn.Length > 0) tlsS["alpn"] = Arr(SplitCsv(d.Alpn));
            if (d.Vcn.Length > 0) tlsS["verifyPeerCertByName"] = d.Vcn;
            stream["tlsSettings"] = tlsS;
        }
        if (d.Network == "ws")
        {
            var ws = new JsonObject { ["path"] = d.Path };
            if (d.Host.Length > 0) ws["host"] = d.Host;
            stream["wsSettings"] = ws;
        }
        else if (d.Network == "grpc")
            stream["grpcSettings"] = new JsonObject { ["serviceName"] = d.ServiceName, ["multiMode"] = d.GrpcMode == "multi" };
        if (d.FinalMask != null) stream["finalmask"] = JsonNode.Parse(d.FinalMask);
        stream["sockopt"] = new JsonObject
        {
            ["tcpFastOpen"] = true,
            ["tcpNoDelay"] = true,
            ["tcpKeepAliveInterval"] = 30
        };

        JsonObject proxyOut;
        if (d.Scheme == "vless")
        {
            var userObj = new JsonObject { ["id"] = d.Id, ["encryption"] = d.Encryption };
            if (!string.IsNullOrEmpty(d.Flow)) userObj["flow"] = d.Flow;
            proxyOut = new JsonObject
            {
                ["tag"] = "proxy", ["protocol"] = "vless",
                ["settings"] = new JsonObject
                {
                    ["vnext"] = new JsonArray(new JsonObject
                    {
                        ["address"] = d.Address, ["port"] = d.Port,
                        ["users"] = new JsonArray(userObj)
                    })
                },
                ["streamSettings"] = stream
            };
        }
        else if (d.Scheme == "vmess")
        {
            proxyOut = new JsonObject
            {
                ["tag"] = "proxy", ["protocol"] = "vmess",
                ["settings"] = new JsonObject
                {
                    ["vnext"] = new JsonArray(new JsonObject
                    {
                        ["address"] = d.Address, ["port"] = d.Port,
                        ["users"] = new JsonArray(new JsonObject
                        {
                            ["id"] = d.Id, ["alterId"] = d.AlterId, ["security"] = string.IsNullOrEmpty(d.Encryption) ? "auto" : d.Encryption
                        })
                    })
                },
                ["streamSettings"] = stream
            };
        }
        else if (d.Scheme == "ss")
        {
            proxyOut = new JsonObject
            {
                ["tag"] = "proxy", ["protocol"] = "shadowsocks",
                ["settings"] = new JsonObject
                {
                    ["servers"] = new JsonArray(new JsonObject
                    {
                        ["address"] = d.Address, ["port"] = d.Port, ["method"] = d.Method, ["password"] = d.Id
                    })
                }
            };
        }
        else if (d.Scheme == "hy2")
        {
            throw new Exception("Протокол Hysteria2 (hy2://) поддерживается в TUN-режиме (sing-box).");
        }
        else
        {
            proxyOut = new JsonObject
            {
                ["tag"] = "proxy", ["protocol"] = "trojan",
                ["settings"] = new JsonObject
                {
                    ["servers"] = new JsonArray(new JsonObject { ["address"] = d.Address, ["port"] = d.Port, ["password"] = d.Id })
                },
                ["streamSettings"] = stream
            };
        }

        var rules = new JsonArray();
        JsonObject Rule(string key, JsonNode val, string tag) =>
            new JsonObject { ["type"] = "field", [key] = val, ["outboundTag"] = tag };

        rules.Add(Rule("ip", Arr("geoip:private"), "direct"));
        if (blockAds) rules.Add(Rule("domain", Arr("geosite:category-ads-all"), "block"));
        if (directProcs.Count > 0) rules.Add(Rule("process", Arr(directProcs), "direct"));
        if (proxyProcs.Count > 0) rules.Add(Rule("process", Arr(proxyProcs), "proxy"));

        void AddCustom(List<string> items, string tag)
        {
            var doms = new List<string>(); var ips = new List<string>();
            foreach (var it in items)
            {
                if (IsIpv4OrCidr(it) || it.StartsWith("geoip:")) ips.Add(it);
                else if (it.Contains(':')) doms.Add(it);
                else doms.Add("domain:" + it);
            }
            if (doms.Count > 0) rules.Add(Rule("domain", Arr(doms), tag));
            if (ips.Count > 0) rules.Add(Rule("ip", Arr(ips), tag));
        }
        AddCustom(customDirect, "direct");
        AddCustom(customProxy, "proxy");

        var srvGeo = services.Where(XRAY_GEOSITES.ContainsKey).SelectMany(s => XRAY_GEOSITES[s]).ToList();
        if (srvGeo.Count > 0) rules.Add(Rule("domain", Arr(srvGeo), "proxy"));

        if (routeMode == "ru_bypass")
        {
            rules.Add(Rule("domain", Arr(@"regexp:.*\.ru$", @"regexp:.*\.xn--p1ai$", "geosite:category-ru"), "direct"));
            rules.Add(Rule("ip", Arr("geoip:ru"), "direct"));
            rules.Add(Rule("port", "0-65535", "proxy"));
        }
        else if (routeMode == "selective")
        {
            rules.Add(Rule("port", "0-65535", "direct"));
        }
        else
        {
            rules.Add(Rule("port", "0-65535", "proxy"));
        }

        var xrayRoot = new JsonObject
        {
            ["log"] = new JsonObject { ["loglevel"] = "warning" },
            ["inbounds"] = new JsonArray(
                new JsonObject
                {
                    ["tag"] = "socks-in", ["port"] = socksPort, ["listen"] = "127.0.0.1", ["protocol"] = "socks",
                    ["settings"] = new JsonObject { ["udp"] = true },
                    ["sniffing"] = new JsonObject { ["enabled"] = true, ["destOverride"] = Arr("http", "tls", "quic") }
                },
                new JsonObject
                {
                    ["tag"] = "http-in", ["port"] = httpPort, ["listen"] = "127.0.0.1", ["protocol"] = "http",
                    ["sniffing"] = new JsonObject { ["enabled"] = true, ["destOverride"] = Arr("http", "tls") }
                }),
            ["outbounds"] = new JsonArray(
                proxyOut,
                new JsonObject { ["tag"] = "direct", ["protocol"] = "freedom" },
                new JsonObject { ["tag"] = "block", ["protocol"] = "blackhole" }),
            ["routing"] = new JsonObject { ["domainStrategy"] = "IPIfNonMatch", ["domainMatcher"] = "hybrid", ["rules"] = rules }
        };
        if (metricsPort > 0)
        {
            xrayRoot["stats"] = new JsonObject();
            xrayRoot["metrics"] = new JsonObject { ["tag"] = "metrics-out", ["listen"] = $"127.0.0.1:{metricsPort}" };
            xrayRoot["policy"] = new JsonObject
            {
                ["system"] = new JsonObject { ["statsOutboundUplink"] = true, ["statsOutboundDownlink"] = true }
            };
        }
        return xrayRoot;
    }

    // --- ГЕНЕРАЦИЯ КОНФИГА SING-BOX ---
    public static JsonObject BuildSingboxConfig(string link, string routeMode, List<string> services,
        List<string> customProxy, List<string> customDirect, List<string> proxyProcs, List<string> directProcs,
        bool blockAds, int clashPort = 0)
    {
        var d = ParseLinkDetails(link);
        JsonObject proxyOut;
        if (d.Scheme == "ss")
        {
            proxyOut = new JsonObject
            {
                ["type"] = "shadowsocks", ["tag"] = "proxy", ["server"] = d.Address, ["server_port"] = d.Port,
                ["method"] = d.Method, ["password"] = d.Id, ["tcp_fast_open"] = true
            };
        }
        else if (d.Scheme == "hy2")
        {
            proxyOut = new JsonObject
            {
                ["type"] = "hysteria2", ["tag"] = "proxy", ["server"] = d.Address, ["server_port"] = d.Port,
                ["password"] = d.Id
            };
            if (!string.IsNullOrEmpty(d.Obfs))
                proxyOut["obfs"] = new JsonObject { ["type"] = d.Obfs, ["password"] = d.ObfsPassword };
        }
        else
        {
            proxyOut = new JsonObject
            {
                ["type"] = d.Scheme, ["tag"] = "proxy", ["server"] = d.Address, ["server_port"] = d.Port,
                ["tcp_fast_open"] = true
            };
            if (d.Scheme == "vless")
            {
                proxyOut["uuid"] = d.Id;
                if (!string.IsNullOrEmpty(d.Flow)) proxyOut["flow"] = d.Flow;
            }
            else if (d.Scheme == "vmess")
            {
                proxyOut["uuid"] = d.Id;
                proxyOut["alter_id"] = d.AlterId;
                proxyOut["security"] = string.IsNullOrEmpty(d.Encryption) ? "auto" : d.Encryption;
            }
            else proxyOut["password"] = d.Id;
        }

        if ((d.Security == "tls" || d.Security == "reality" || d.Scheme == "hy2") && d.Scheme != "ss")
        {
            var tls = new JsonObject
            {
                ["enabled"] = true, ["server_name"] = d.Sni,
                ["utls"] = new JsonObject { ["enabled"] = true, ["fingerprint"] = d.Fp }
            };
            if (d.Security == "reality") tls["reality"] = new JsonObject { ["enabled"] = true, ["public_key"] = d.Pbk, ["short_id"] = d.Sid };
            else if (d.AllowInsecure || (d.Vcn.Length > 0 && !string.Equals(d.Vcn, d.Sni, StringComparison.OrdinalIgnoreCase))) tls["insecure"] = true;
            if (d.Alpn.Length > 0) tls["alpn"] = Arr(SplitCsv(d.Alpn));
            if (d.FragPackets != null) tls["fragment"] = true;
            proxyOut["tls"] = tls;
        }
        if (d.Network == "ws")
            proxyOut["transport"] = new JsonObject { ["type"] = "ws", ["path"] = d.Path, ["headers"] = new JsonObject { ["Host"] = d.Host } };
        else if (d.Network == "grpc")
            proxyOut["transport"] = new JsonObject { ["type"] = "grpc", ["service_name"] = d.ServiceName };

        var rules = new JsonArray
        {
            new JsonObject { ["action"] = "sniff" },
            new JsonObject { ["protocol"] = "dns", ["action"] = "hijack-dns" },
            new JsonObject { ["ip_is_private"] = true, ["outbound"] = "direct" }
        };
        if (IsIpv4OrCidr(d.Address)) rules.Add(new JsonObject { ["ip_cidr"] = Arr(d.Address + "/32"), ["outbound"] = "direct" });
        else rules.Add(new JsonObject { ["domain"] = Arr(d.Address), ["outbound"] = "direct" });

        var ruleSets = new JsonArray();
        JsonObject RemoteSet(string tag, string url) => new JsonObject
        {
            ["tag"] = tag, ["type"] = "remote", ["format"] = "binary", ["url"] = url, ["download_detour"] = "direct"
        };

        if (blockAds)
        {
            ruleSets.Add(RemoteSet("geosite-category-ads-all", "https://raw.githubusercontent.com/SagerNet/sing-geosite/rule-set/geosite-category-ads-all.srs"));
            rules.Add(new JsonObject { ["rule_set"] = "geosite-category-ads-all", ["action"] = "reject" });
        }

        if (directProcs.Count > 0) rules.Add(new JsonObject { ["process_name"] = Arr(directProcs), ["outbound"] = "direct" });
        if (proxyProcs.Count > 0) rules.Add(new JsonObject { ["process_name"] = Arr(proxyProcs), ["outbound"] = "proxy" });

        void AddCustom(List<string> items, string tag)
        {
            var doms = new List<string>(); var ips = new List<string>();
            foreach (var it in items)
            {
                if (IsIpv4OrCidr(it)) ips.Add(it.Contains('/') ? it : it + "/32");
                else doms.Add(it);
            }
            if (doms.Count > 0) rules.Add(new JsonObject { ["domain_suffix"] = Arr(doms), ["outbound"] = tag });
            if (ips.Count > 0) rules.Add(new JsonObject { ["ip_cidr"] = Arr(ips), ["outbound"] = tag });
        }
        AddCustom(customDirect, "direct");
        AddCustom(customProxy, "proxy");

        var srvDoms = services.Where(SINGBOX_DOMAINS.ContainsKey).SelectMany(s => SINGBOX_DOMAINS[s]).ToList();
        if (srvDoms.Count > 0) rules.Add(new JsonObject { ["domain_suffix"] = Arr(srvDoms), ["outbound"] = "proxy" });

        var dnsRules = new JsonArray();
        var customDirectDoms = customDirect.Where(x => !IsIpv4OrCidr(x)).ToList();
        var customProxyDoms = customProxy.Where(x => !IsIpv4OrCidr(x)).ToList();
        if (customDirectDoms.Count > 0)
            dnsRules.Add(new JsonObject { ["domain_suffix"] = Arr(customDirectDoms), ["server"] = "local-dns" });
        if (customProxyDoms.Count > 0)
            dnsRules.Add(new JsonObject { ["domain_suffix"] = Arr(customProxyDoms), ["server"] = "remote-dns" });
        if (srvDoms.Count > 0)
            dnsRules.Add(new JsonObject { ["domain_suffix"] = Arr(srvDoms), ["server"] = "remote-dns" });

        string finalOut = "proxy";
        string finalDns = "remote-dns";
        if (routeMode == "ru_bypass")
        {
            ruleSets.Add(RemoteSet("geosite-category-ru", "https://raw.githubusercontent.com/SagerNet/sing-geosite/rule-set/geosite-category-ru.srs"));
            ruleSets.Add(RemoteSet("geoip-ru", "https://raw.githubusercontent.com/SagerNet/sing-geoip/rule-set/geoip-ru.srs"));
            rules.Add(new JsonObject { ["domain_suffix"] = Arr(".ru", ".xn--p1ai"), ["outbound"] = "direct" });
            rules.Add(new JsonObject { ["rule_set"] = Arr("geosite-category-ru", "geoip-ru"), ["outbound"] = "direct" });
            dnsRules.Add(new JsonObject { ["domain_suffix"] = Arr(".ru", ".xn--p1ai"), ["server"] = "local-dns" });
            dnsRules.Add(new JsonObject { ["rule_set"] = Arr("geosite-category-ru"), ["server"] = "local-dns" });
        }
        else if (routeMode == "selective")
        {
            finalOut = "direct";
            finalDns = "local-dns";
        }

        var sbRoot = new JsonObject
        {
            ["log"] = new JsonObject { ["level"] = "info", ["timestamp"] = true },
            ["dns"] = new JsonObject
            {
                // Новый формат DNS (sing-box 1.12+)
                ["servers"] = new JsonArray(
                    new JsonObject { ["type"] = "https", ["tag"] = "remote-dns", ["server"] = "1.1.1.1", ["detour"] = "proxy" },
                    new JsonObject { ["type"] = "udp", ["tag"] = "local-dns", ["server"] = "77.88.8.8" }),
                ["rules"] = dnsRules,
                ["final"] = finalDns,
                ["strategy"] = "ipv4_only"
            },
            ["inbounds"] = new JsonArray(new JsonObject
            {
                ["type"] = "tun", ["tag"] = "tun-in", ["address"] = Arr("172.19.0.1/30"), ["mtu"] = 1400,
                ["auto_route"] = true, ["strict_route"] = true, ["stack"] = "mixed"
            }),
            ["outbounds"] = new JsonArray(proxyOut, new JsonObject { ["type"] = "direct", ["tag"] = "direct" }),
            ["route"] = new JsonObject
            {
                ["auto_detect_interface"] = true, ["default_domain_resolver"] = "local-dns", ["rule_set"] = ruleSets, ["rules"] = rules, ["final"] = finalOut
            }
        };
        if (clashPort > 0)
        {
            sbRoot["experimental"] = new JsonObject
            {
                ["clash_api"] = new JsonObject { ["external_controller"] = $"127.0.0.1:{clashPort}" }
            };
        }
        return sbRoot;
    }
}

public sealed class UpdateCheckResult
{
    public bool HasUpdate { get; init; }
    public string LatestVersion { get; init; } = "";
    public string ReleaseUrl { get; init; } = "";
    public string DownloadUrl { get; init; } = "";
    public string AssetName { get; init; } = "";
    public string Notes { get; init; } = "";
}

public static class GitHubUpdater
{
    public const string AppVersion = "2.0.0";
    public const string DefaultRepo = "Bandplapz/ShieldNet";

    private static readonly HttpClient Http = new(new HttpClientHandler { UseProxy = false })
    {
        Timeout = TimeSpan.FromSeconds(15)
    };

    static GitHubUpdater()
    {
        Http.DefaultRequestHeaders.UserAgent.ParseAdd($"ShieldNet/{AppVersion}");
        Http.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
    }

    public static async Task<UpdateCheckResult> CheckForUpdateAsync(string repo, CancellationToken ct = default)
    {
        string cleanRepo = (repo ?? "").Trim().Trim('/');
        if (string.IsNullOrEmpty(cleanRepo) || !cleanRepo.Contains('/'))
            throw new InvalidOperationException("Укажите репозиторий в формате owner/repo");

        string apiUrl = $"https://api.github.com/repos/{cleanRepo}/releases/latest";
        using var resp = await Http.GetAsync(apiUrl, ct);
        string body = await resp.Content.ReadAsStringAsync(ct);
        if (!resp.IsSuccessStatusCode)
        {
            if (resp.StatusCode == HttpStatusCode.NotFound)
                throw new InvalidOperationException("Релизы в репозитории не найдены (404)");
            throw new InvalidOperationException($"GitHub API: {(int)resp.StatusCode} {resp.ReasonPhrase}");
        }

        var root = JsonNode.Parse(body)?.AsObject()
                   ?? throw new InvalidOperationException("Некорректный ответ GitHub API");
        string tag = (root["tag_name"]?.GetValue<string>() ?? "").Trim();
        string verStr = tag.TrimStart('v', 'V');
        string releaseUrl = root["html_url"]?.GetValue<string>() ?? $"https://github.com/{cleanRepo}/releases";
        string notes = root["body"]?.GetValue<string>() ?? "";

        string dlUrl = "";
        string assetName = "";
        if (root["assets"] is JsonArray assets)
        {
            // Приоритет: установщик ShieldNetSetup*.exe, затем любой .exe
            foreach (var a in assets)
            {
                string name = a?["name"]?.GetValue<string>() ?? "";
                string url = a?["browser_download_url"]?.GetValue<string>() ?? "";
                if (name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                {
                    if (name.Contains("Setup", StringComparison.OrdinalIgnoreCase))
                    {
                        dlUrl = url;
                        assetName = name;
                        break;
                    }
                    if (string.IsNullOrEmpty(dlUrl))
                    {
                        dlUrl = url;
                        assetName = name;
                    }
                }
            }
        }

        bool hasUpdate = Version.TryParse(verStr, out var remoteVer)
                         && Version.TryParse(AppVersion, out var localVer)
                         && remoteVer > localVer;

        return new UpdateCheckResult
        {
            HasUpdate = hasUpdate,
            LatestVersion = string.IsNullOrEmpty(verStr) ? tag : verStr,
            ReleaseUrl = releaseUrl,
            DownloadUrl = dlUrl,
            AssetName = assetName,
            Notes = notes
        };
    }

    public static async Task<string> DownloadAssetAsync(string downloadUrl, string fileName, IProgress<int> progress = null, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(downloadUrl))
            throw new InvalidOperationException("В релизе нет .exe файла для загрузки");

        string safeName = string.IsNullOrWhiteSpace(fileName) ? "ShieldNetSetup.exe" : Path.GetFileName(fileName);
        string destPath = Path.Combine(Path.GetTempPath(), safeName);

        using var resp = await Http.GetAsync(downloadUrl, HttpCompletionOption.ResponseHeadersRead, ct);
        resp.EnsureSuccessStatusCode();
        long total = resp.Content.Headers.ContentLength ?? -1;

        await using var src = await resp.Content.ReadAsStreamAsync(ct);
        await using var dst = new FileStream(destPath, FileMode.Create, FileAccess.Write, FileShare.None, 81920, true);
        var buf = new byte[81920];
        long readTotal = 0;
        int lastPct = -1;
        while (true)
        {
            int n = await src.ReadAsync(buf, ct);
            if (n <= 0) break;
            await dst.WriteAsync(buf.AsMemory(0, n), ct);
            readTotal += n;
            if (total > 0)
            {
                int pct = (int)(readTotal * 100 / total);
                if (pct != lastPct)
                {
                    lastPct = pct;
                    progress?.Report(pct);
                }
            }
        }
        return destPath;
    }
}
