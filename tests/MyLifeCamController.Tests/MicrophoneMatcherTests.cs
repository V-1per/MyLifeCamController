using MyLifeCamController.Core.Audio;

namespace MyLifeCamController.Tests;

public class MicrophoneMatcherTests
{
    private static readonly MicrophoneInfo Realtek = new("{0.0.1.00000000}.{a}", "Microphone Array (Realtek(R) Audio)");
    private static readonly MicrophoneInfo LifeCam = new("{0.0.1.00000000}.{b}", "Desktop Microphone (Microsoft® LifeCam Studio(TM))");
    private static readonly MicrophoneInfo LifeCamShort = new("{0.0.1.00000000}.{c}", "Microphone (LifeCam Studio)");
    private static readonly MicrophoneInfo Logitech = new("{0.0.1.00000000}.{d}", "Microphone (HD Pro Webcam C920)");

    [Fact]
    public void Finds_microphone_whose_name_contains_the_camera_name()
    {
        var found = MicrophoneMatcher.FindForCamera([Realtek, LifeCam, Logitech], "Microsoft® LifeCam Studio(TM)");
        Assert.Equal(LifeCam, found);
    }

    [Fact]
    public void Ignores_symbols_and_case()
    {
        var found = MicrophoneMatcher.FindForCamera([Realtek, LifeCam], "microsoft lifecam studio");
        Assert.Equal(LifeCam, found);
    }

    [Fact]
    public void Falls_back_to_distinctive_words()
    {
        var found = MicrophoneMatcher.FindForCamera([Realtek, LifeCamShort], "Microsoft LifeCam Studio");
        Assert.Equal(LifeCamShort, found);
    }

    [Fact]
    public void Matches_other_brands()
    {
        var found = MicrophoneMatcher.FindForCamera([Realtek, Logitech], "HD Pro Webcam C920");
        Assert.Equal(Logitech, found);
    }

    [Theory]
    [InlineData("Integrated Webcam")]
    [InlineData("USB Camera")]
    [InlineData("")]
    [InlineData(null)]
    public void Returns_null_when_nothing_matches(string? cameraName)
    {
        Assert.Null(MicrophoneMatcher.FindForCamera([Realtek, LifeCam, Logitech], cameraName));
    }
}
