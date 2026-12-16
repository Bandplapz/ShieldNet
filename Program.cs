namespace ShieldNet;

internal static class Program
{
    private static Mutex appMutex;

    internal static void ReleaseSingleInstanceMutex()
    {
        if (appMutex != null)
        {
            try { appMutex.ReleaseMutex(); } catch { }
            appMutex.Dispose();
            appMutex = null;
        }
    }

    [STAThread]
    private static void Main(string[] args)
    {
        bool startMinimized = args.Any(a =>
            string.Equals(a, "--minimized", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(a, "-m", StringComparison.OrdinalIgnoreCase));

        // Только один экземпляр программы
        appMutex = new Mutex(true, "ShieldNet_SingleInstance", out bool isNew);
        if (!isNew)
        {
            appMutex.Dispose();
            appMutex = null;
            MessageBox.Show("ShieldNet уже запущен (смотрите иконку в трее).", "ShieldNet",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        try
        {
            Application.SetHighDpiMode(HighDpiMode.SystemAware);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm(startMinimized));
        }
        finally
        {
            // На всякий случай выключаем системный прокси при выходе
            Core.SetWindowsProxy(false);
            ReleaseSingleInstanceMutex();
        }
    }
}
