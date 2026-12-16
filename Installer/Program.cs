using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.IO.Compression;
using System.Reflection;
using Microsoft.Win32;

namespace ShieldNetSetup;

internal static class Program
{
    public const string AppVersion = "2.0.0";

    [STAThread]
    private static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();

        bool silent = args.Any(a => a.Equals("/silent", StringComparison.OrdinalIgnoreCase)
                                 || a.Equals("-silent", StringComparison.OrdinalIgnoreCase));
        bool uninstall = args.Any(a => a.Equals("--uninstall", StringComparison.OrdinalIgnoreCase)
                                    || a.Equals("/uninstall", StringComparison.OrdinalIgnoreCase));

        string customDir = null;
        foreach (var a in args)
        {
            if (a.StartsWith("/dir=", StringComparison.OrdinalIgnoreCase))
                customDir = a[5..].Trim('"');
        }

        string defaultDir = !string.IsNullOrWhiteSpace(customDir)
            ? customDir
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "ShieldNet");

        if (uninstall)
        {
            RunUninstall(defaultDir);
            return;
        }

        if (silent)
        {
            try
            {
                InstallerCore.Install(defaultDir, createDesktop: false, createStartMenu: true, progress: null);
                string exe = Path.Combine(defaultDir, "ShieldNet.exe");
                if (File.Exists(exe))
                    Process.Start(new ProcessStartInfo(exe) { UseShellExecute = true, WorkingDirectory = defaultDir });
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка обновления ShieldNet:\n" + ex.Message, "ShieldNet Setup",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            return;
        }

        Application.Run(new SetupForm(defaultDir));
    }

    private static void RunUninstall(string guessDir)
    {
        string dir = guessDir;
        try
        {
            using var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\ShieldNet");
            var loc = k?.GetValue("InstallLocation") as string;
            if (!string.IsNullOrWhiteSpace(loc)) dir = loc;
        }
        catch { }

        if (MessageBox.Show($"Удалить ShieldNet из папки:\n{dir}?", "Удаление ShieldNet",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            return;

        InstallerCore.KillRunningShieldNet();
        try { Registry.CurrentUser.DeleteSubKeyTree(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\ShieldNet", false); } catch { }
        try
        {
            string desktopLnk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "ShieldNet.lnk");
            if (File.Exists(desktopLnk)) File.Delete(desktopLnk);
            string startLnk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "ShieldNet.lnk");
            if (File.Exists(startLnk)) File.Delete(startLnk);
        }
        catch { }

        // Отложенное удаление папки через cmd, чтобы удалить и сам Uninstall.exe
        if (Directory.Exists(dir))
        {
            Process.Start(new ProcessStartInfo("cmd.exe", $"/c timeout /t 2 /nobreak >nul & rmdir /s /q \"{dir}\"")
            {
                CreateNoWindow = true,
                UseShellExecute = false
            });
        }
        MessageBox.Show("ShieldNet удалён.", "Удаление ShieldNet", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }
}

internal static class InstallerCore
{
    public static void KillRunningShieldNet()
    {
        foreach (var name in new[] { "ShieldNet", "xray", "sing-box" })
        {
            foreach (var p in Process.GetProcessesByName(name))
            {
                try { p.Kill(true); p.WaitForExit(3000); } catch { }
            }
        }
        Thread.Sleep(250);
    }

    public static void Install(string targetDir, bool createDesktop, bool createStartMenu, IProgress<(int pct, string text)> progress)
    {
        progress?.Report((5, "Остановка запущенных процессов..."));
        KillRunningShieldNet();

        Directory.CreateDirectory(targetDir);

        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("ShieldNetSetup.payload.zip")
                           ?? throw new InvalidOperationException("Встроенный архив payload.zip не найден");
        using var zip = new ZipArchive(stream, ZipArchiveMode.Read);
        int total = Math.Max(1, zip.Entries.Count);
        int done = 0;

        foreach (var entry in zip.Entries)
        {
            if (string.IsNullOrEmpty(entry.Name)) continue;
            string dest = Path.Combine(targetDir, entry.FullName);
            Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
            entry.ExtractToFile(dest, overwrite: true);
            done++;
            int pct = 10 + (int)(done * 75.0 / total);
            progress?.Report((pct, $"Распаковка: {entry.Name}"));
        }

        progress?.Report((90, "Создание ярлыков и регистрация..."));
        string exePath = Path.Combine(targetDir, "ShieldNet.exe");
        string uninstPath = Path.Combine(targetDir, "Uninstall.exe");
        try
        {
            string self = Environment.ProcessPath;
            if (!string.IsNullOrEmpty(self) && File.Exists(self) &&
                !string.Equals(Path.GetFullPath(self), Path.GetFullPath(uninstPath), StringComparison.OrdinalIgnoreCase))
            {
                File.Copy(self, uninstPath, overwrite: true);
            }
        }
        catch { }

        if (createDesktop)
        {
            string lnk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "ShieldNet.lnk");
            CreateShortcut(lnk, exePath, targetDir, "ShieldNet VPN Client");
        }
        if (createStartMenu)
        {
            string lnk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "ShieldNet.lnk");
            CreateShortcut(lnk, exePath, targetDir, "ShieldNet VPN Client");
        }

        RegisterUninstall(targetDir, exePath, uninstPath);
        progress?.Report((100, "Установка завершена!"));
    }

    private static void RegisterUninstall(string dir, string exePath, string uninstPath)
    {
        try
        {
            using var key = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\ShieldNet");
            key?.SetValue("DisplayName", "ShieldNet");
            key?.SetValue("DisplayVersion", Program.AppVersion);
            key?.SetValue("Publisher", "ShieldNet");
            key?.SetValue("InstallLocation", dir);
            key?.SetValue("DisplayIcon", exePath);
            key?.SetValue("UninstallString", $"\"{uninstPath}\" --uninstall");
            key?.SetValue("NoModify", 1, RegistryValueKind.DWord);
            key?.SetValue("NoRepair", 1, RegistryValueKind.DWord);
        }
        catch { }
    }

    private static void CreateShortcut(string shortcutPath, string targetPath, string workDir, string description)
    {
        try
        {
            Type t = Type.GetTypeFromProgID("WScript.Shell");
            if (t == null) return;
            dynamic shell = Activator.CreateInstance(t);
            dynamic lnk = shell.CreateShortcut(shortcutPath);
            lnk.TargetPath = targetPath;
            lnk.WorkingDirectory = workDir;
            lnk.Description = description;
            lnk.IconLocation = targetPath + ",0";
            lnk.Save();
        }
        catch { }
    }
}

internal sealed class SetupForm : Form
{
    private readonly TextBox txtDir;
    private readonly CheckBox chkDesktop, chkStart, chkLaunch;
    private readonly ProgressBar bar;
    private readonly Label lblStatus;
    private readonly Button btnInstall, btnBrowse;

    public SetupForm(string defaultDir)
    {
        Text = $"Установка ShieldNet v{Program.AppVersion}";
        ClientSize = new Size(520, 340);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(14, 17, 24);
        ForeColor = Color.FromArgb(240, 244, 255);
        Font = new Font("Segoe UI", 9.5F);

        var lblTitle = new Label
        {
            Text = $"ShieldNet v{Program.AppVersion}",
            Font = new Font("Segoe UI", 16F, FontStyle.Bold),
            ForeColor = Color.White,
            Location = new Point(24, 20),
            AutoSize = true
        };
        var lblSub = new Label
        {
            Text = "Быстрый VPN-клиент (Xray / sing-box) с автообновлением через GitHub",
            ForeColor = Color.FromArgb(155, 165, 185),
            Location = new Point(26, 54),
            AutoSize = true
        };

        var lblPath = new Label
        {
            Text = "Папка установки:",
            ForeColor = Color.FromArgb(185, 195, 215),
            Location = new Point(24, 96),
            AutoSize = true
        };

        txtDir = new TextBox
        {
            Text = defaultDir,
            Location = new Point(24, 120),
            Size = new Size(374, 28),
            BackColor = Color.FromArgb(22, 26, 38),
            ForeColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle
        };

        btnBrowse = new Button
        {
            Text = "Обзор...",
            Location = new Point(406, 119),
            Size = new Size(90, 28),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(30, 35, 50),
            ForeColor = Color.White
        };
        btnBrowse.FlatAppearance.BorderColor = Color.FromArgb(55, 65, 90);
        btnBrowse.Click += (_, _) =>
        {
            using var dlg = new FolderBrowserDialog { SelectedPath = txtDir.Text };
            if (dlg.ShowDialog(this) == DialogResult.OK)
                txtDir.Text = Path.Combine(dlg.SelectedPath, "ShieldNet");
        };

        chkDesktop = new CheckBox { Text = "Создать ярлык на Рабочем столе", Checked = true, Location = new Point(24, 164), AutoSize = true };
        chkStart = new CheckBox { Text = "Создать ярлык в меню Пуск", Checked = true, Location = new Point(24, 190), AutoSize = true };
        chkLaunch = new CheckBox { Text = "Запустить ShieldNet после установки", Checked = true, Location = new Point(24, 216), AutoSize = true };

        bar = new ProgressBar { Location = new Point(24, 252), Size = new Size(472, 14), Minimum = 0, Maximum = 100 };
        lblStatus = new Label
        {
            Text = "Готово к установке",
            ForeColor = Color.FromArgb(155, 165, 185),
            Location = new Point(24, 272),
            Size = new Size(320, 20)
        };

        btnInstall = new Button
        {
            Text = "Установить",
            Location = new Point(356, 282),
            Size = new Size(140, 36),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(99, 102, 241),
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        btnInstall.FlatAppearance.BorderSize = 0;
        btnInstall.Click += async (_, _) => await StartInstallAsync();

        Controls.AddRange(new Control[] { lblTitle, lblSub, lblPath, txtDir, btnBrowse, chkDesktop, chkStart, chkLaunch, bar, lblStatus, btnInstall });
    }

    private async Task StartInstallAsync()
    {
        string dir = txtDir.Text.Trim();
        if (string.IsNullOrEmpty(dir)) return;

        btnInstall.Enabled = false;
        btnBrowse.Enabled = false;
        txtDir.Enabled = false;

        var prog = new Progress<(int pct, string text)>(v =>
        {
            bar.Value = Math.Clamp(v.pct, 0, 100);
            lblStatus.Text = v.text;
        });

        try
        {
            bool desk = chkDesktop.Checked;
            bool start = chkStart.Checked;
            await Task.Run(() => InstallerCore.Install(dir, desk, start, prog));

            if (chkLaunch.Checked)
            {
                string exe = Path.Combine(dir, "ShieldNet.exe");
                if (File.Exists(exe))
                    Process.Start(new ProcessStartInfo(exe) { UseShellExecute = true, WorkingDirectory = dir });
            }
            Close();
        }
        catch (Exception ex)
        {
            lblStatus.Text = "Ошибка установки";
            MessageBox.Show(this, ex.Message, "Ошибка установки", MessageBoxButtons.OK, MessageBoxIcon.Error);
            btnInstall.Enabled = true;
            btnBrowse.Enabled = true;
            txtDir.Enabled = true;
        }
    }
}
