using System.Diagnostics;
using System.Runtime.InteropServices;
using MyLifeCamController.Core;
using MyLifeCamController.Core.Settings;

namespace MyLifeCamController;

internal static class Program
{
    private const string InstanceLockName = @"Local\MyLifeCamController.Window";
    private static Mutex? _instanceLock;

    [STAThread]
    private static int Main(string[] args)
    {
        ApplyLanguage(SettingsStore.Load(SettingsStore.DefaultPath).Language);

        if (StartupCommand.HasArg(args, StartupCommand.ApplyArg))
        {
            return ApplyMode.Run();
        }

        // One window at a time: two copies would fight over the camera.
        _instanceLock = new Mutex(initiallyOwned: true, InstanceLockName, out bool firstInstance);
        if (!firstInstance)
        {
            _instanceLock.Dispose();
            _instanceLock = null;
            ActivateExistingWindow();
            return 0;
        }

        try
        {
            ApplicationConfiguration.Initialize();
            Application.Run(new MainForm(startMinimized: StartupCommand.HasArg(args, StartupCommand.MinimizedArg)));
        }
        finally
        {
            ReleaseInstanceLock();
        }

        return 0;
    }

    internal static void ApplyLanguage(string? language)
    {
        if (language == "pt" || language == "en")
        {
            Lang.IsPortuguese = language == "pt";
        }
    }

    /// <summary>Lets a new copy start (used when the window restarts itself to change language).</summary>
    internal static void ReleaseInstanceLock()
    {
        if (_instanceLock == null)
        {
            return;
        }

        try
        {
            _instanceLock.ReleaseMutex();
        }
        catch (ApplicationException)
        {
            // Not owned by this thread: closing the handle below is enough.
        }

        _instanceLock.Dispose();
        _instanceLock = null;
    }

    private static void ActivateExistingWindow()
    {
        using var current = Process.GetCurrentProcess();
        foreach (var process in Process.GetProcessesByName(current.ProcessName))
        {
            using (process)
            {
                IntPtr window = process.Id == current.Id ? IntPtr.Zero : process.MainWindowHandle;
                if (window == IntPtr.Zero)
                {
                    continue;
                }

                ShowWindow(window, IsIconic(window) ? SwRestore : SwShow);
                SetForegroundWindow(window);
                return;
            }
        }
    }

    private const int SwShow = 5;
    private const int SwRestore = 9;

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr window, int command);

    [DllImport("user32.dll")]
    private static extern bool IsIconic(IntPtr window);

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr window);
}
