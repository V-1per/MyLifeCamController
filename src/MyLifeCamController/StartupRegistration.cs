using Microsoft.Win32;
using MyLifeCamController.Core;

namespace MyLifeCamController;

/// <summary>Adds/removes the app from the current user's "Run at sign-in" list (no admin needed).</summary>
internal static class StartupRegistration
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "MyLifeCamController";

    public static StartupMode GetMode()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKey);
        return StartupCommand.Parse(key?.GetValue(ValueName) as string);
    }

    public static void SetMode(StartupMode mode)
    {
        using var key = Registry.CurrentUser.CreateSubKey(RunKey);
        if (mode == StartupMode.Off)
        {
            key.DeleteValue(ValueName, throwOnMissingValue: false);
        }
        else
        {
            key.SetValue(ValueName, StartupCommand.Build(Environment.ProcessPath!, mode));
        }
    }
}
