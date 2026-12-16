namespace MyLifeCamController.Core;

/// <summary>What happens when the user signs in to Windows.</summary>
public enum StartupMode
{
    /// <summary>Nothing.</summary>
    Off = 0,

    /// <summary>Apply the saved settings without a window, then exit (<c>--apply</c>).</summary>
    ApplySettings = 1,

    /// <summary>Open the app minimized; it applies the saved settings when it opens (<c>--minimized</c>).</summary>
    OpenMinimized = 2,
}

/// <summary>Builds and reads the command stored in the Windows "Run at sign-in" list.</summary>
public static class StartupCommand
{
    public const string ApplyArg = "--apply";
    public const string MinimizedArg = "--minimized";

    public static string Build(string exePath, StartupMode mode) => mode switch
    {
        StartupMode.ApplySettings => $"\"{exePath}\" {ApplyArg}",
        StartupMode.OpenMinimized => $"\"{exePath}\" {MinimizedArg}",
        _ => throw new ArgumentOutOfRangeException(nameof(mode), mode, "Off has no command."),
    };

    /// <summary>Reads a stored command. Anything else that is not empty counts as <see cref="StartupMode.ApplySettings"/> (the only mode of v1.1).</summary>
    public static StartupMode Parse(string? command)
    {
        if (string.IsNullOrWhiteSpace(command))
        {
            return StartupMode.Off;
        }

        return command.Contains(MinimizedArg, StringComparison.OrdinalIgnoreCase)
            ? StartupMode.OpenMinimized
            : StartupMode.ApplySettings;
    }

    public static bool HasArg(IEnumerable<string> args, string arg) =>
        args.Any(a => string.Equals(a, arg, StringComparison.OrdinalIgnoreCase));
}
