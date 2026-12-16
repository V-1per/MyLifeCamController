using MyLifeCamController.Core;

namespace MyLifeCamController.Tests;

public class StartupCommandTests
{
    private const string Exe = @"C:\Tools\My App\MyLifeCamController.exe";

    [Theory]
    [InlineData(StartupMode.ApplySettings)]
    [InlineData(StartupMode.OpenMinimized)]
    public void Build_then_parse_round_trips(StartupMode mode)
    {
        Assert.Equal(mode, StartupCommand.Parse(StartupCommand.Build(Exe, mode)));
    }

    [Fact]
    public void Build_quotes_the_path()
    {
        Assert.Equal("\"" + Exe + "\" --minimized", StartupCommand.Build(Exe, StartupMode.OpenMinimized));
    }

    [Fact]
    public void Off_has_no_command()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => StartupCommand.Build(Exe, StartupMode.Off));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Empty_command_means_off(string? command)
    {
        Assert.Equal(StartupMode.Off, StartupCommand.Parse(command));
    }

    [Fact]
    public void Command_from_version_1_1_means_apply_settings()
    {
        Assert.Equal(StartupMode.ApplySettings, StartupCommand.Parse("\"" + Exe + "\" --apply"));
    }

    [Fact]
    public void HasArg_ignores_case()
    {
        Assert.True(StartupCommand.HasArg(["--MINIMIZED"], StartupCommand.MinimizedArg));
        Assert.False(StartupCommand.HasArg(["--apply"], StartupCommand.MinimizedArg));
    }
}
