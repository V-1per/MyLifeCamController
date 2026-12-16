using System.Text.RegularExpressions;

namespace MyLifeCamController.Core.Audio;

/// <summary>Finds the microphone built into a webcam by comparing names.</summary>
public static class MicrophoneMatcher
{
    // Words that appear in many device names and say nothing about which device it is.
    private static readonly HashSet<string> GenericWords = new(StringComparer.Ordinal)
    {
        "microsoft", "camera", "webcam", "web", "cam", "usb", "video", "audio", "device",
        "the", "tm", "hd", "microphone", "mic", "array", "input",
    };

    /// <summary>
    /// Returns the microphone whose name contains the camera's name (ignoring case, spaces and symbols such as ® or ™),
    /// otherwise the first one that contains every distinctive word of the camera's name, otherwise null.
    /// </summary>
    public static MicrophoneInfo? FindForCamera(IEnumerable<MicrophoneInfo> microphones, string? cameraName)
    {
        if (string.IsNullOrWhiteSpace(cameraName))
        {
            return null;
        }

        var list = microphones.ToList();
        string whole = Normalize(cameraName);
        if (whole.Length > 0)
        {
            var exact = list.FirstOrDefault(m => Normalize(m.Name).Contains(whole, StringComparison.Ordinal));
            if (exact != null)
            {
                return exact;
            }
        }

        var words = Words(cameraName).Where(w => w.Length >= 3 && !GenericWords.Contains(w)).ToList();
        if (words.Count == 0)
        {
            return null;
        }

        return list.FirstOrDefault(m =>
        {
            string name = Normalize(m.Name);
            return words.All(w => name.Contains(w, StringComparison.Ordinal));
        });
    }

    internal static string Normalize(string text) =>
        new(text.ToLowerInvariant().Where(char.IsLetterOrDigit).ToArray());

    private static IEnumerable<string> Words(string text) =>
        Regex.Split(text.ToLowerInvariant(), @"[^\p{L}\p{Nd}]+").Where(w => w.Length > 0);
}
