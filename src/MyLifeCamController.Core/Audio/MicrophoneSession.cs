using System.Runtime.InteropServices;
using MyLifeCamController.Core.DirectShow;
using MyLifeCamController.Core.Settings;

namespace MyLifeCamController.Core.Audio;

/// <summary>
/// An open microphone: reads and writes the Windows input volume and mute
/// (the same values as Settings &gt; Sound), and optionally measures the input level.
/// </summary>
public sealed class MicrophoneSession : IDisposable
{
    private IMMDevice? _device;
    private IAudioEndpointVolume? _volume;
    private IAudioMeterInformation? _meter;
    private IAudioClient? _client;
    private IAudioCaptureClient? _capture;

    public MicrophoneInfo Device { get; }

    public MicrophoneSession(MicrophoneInfo device)
    {
        Device = device;
        var enumerator = MicrophoneInfo.CreateEnumerator();
        try
        {
            Marshal.ThrowExceptionForHR(enumerator.GetDevice(device.Id, out var d));
            _device = d;
            _volume = (IAudioEndpointVolume)Activate(AudioGuids.IID_IAudioEndpointVolume);
            try
            {
                _meter = (IAudioMeterInformation)Activate(AudioGuids.IID_IAudioMeterInformation);
            }
            catch (COMException)
            {
                _meter = null; // no level meter on this device; volume and mute still work
            }
        }
        catch
        {
            Dispose();
            throw;
        }
        finally
        {
            ComHelper.Release(enumerator);
        }
    }

    /// <summary>Input volume, 0–100 %.</summary>
    public int VolumePercent
    {
        get
        {
            Marshal.ThrowExceptionForHR(Volume.GetMasterVolumeLevelScalar(out float level));
            return (int)Math.Round(level * 100f);
        }
        set
        {
            var context = Guid.Empty;
            Marshal.ThrowExceptionForHR(Volume.SetMasterVolumeLevelScalar(Math.Clamp(value, 0, 100) / 100f, ref context));
        }
    }

    public bool Muted
    {
        get
        {
            Marshal.ThrowExceptionForHR(Volume.GetMute(out bool muted));
            return muted;
        }
        set
        {
            var context = Guid.Empty;
            Marshal.ThrowExceptionForHR(Volume.SetMute(value, ref context));
        }
    }

    /// <summary>Writes the saved values (only the ones the user changed). Returns how many were applied.</summary>
    public int Apply(MicrophoneSetting saved)
    {
        int applied = 0;
        if (saved.Volume is int volume)
        {
            VolumePercent = volume;
            applied++;
        }

        if (saved.Muted is bool muted)
        {
            Muted = muted;
            applied++;
        }

        return applied;
    }

    public bool IsMetering => _client != null;

    /// <summary>
    /// Opens a capture stream: Windows only reports a microphone's level while something is recording from it.
    /// Throws <see cref="UnauthorizedAccessException"/> when microphone access is turned off in Windows privacy settings.
    /// </summary>
    public void StartMeter()
    {
        if (_client != null)
        {
            return;
        }

        var client = (IAudioClient)Activate(AudioGuids.IID_IAudioClient);
        object? capture = null;
        IntPtr format = IntPtr.Zero;
        try
        {
            Marshal.ThrowExceptionForHR(client.GetMixFormat(out format));
            Marshal.ThrowExceptionForHR(client.Initialize(AudioConst.ShareModeShared, 0, 2_000_000 /* 200 ms */, 0, format, IntPtr.Zero));
            var iid = AudioGuids.IID_IAudioCaptureClient;
            Marshal.ThrowExceptionForHR(client.GetService(ref iid, out capture));
            Marshal.ThrowExceptionForHR(client.Start());
            _capture = (IAudioCaptureClient)capture;
            _client = client;
        }
        catch
        {
            ComHelper.Release(capture);
            ComHelper.Release(client);
            throw;
        }
        finally
        {
            if (format != IntPtr.Zero)
            {
                Marshal.FreeCoTaskMem(format);
            }
        }
    }

    /// <summary>Discards the recorded audio (it is never stored) and returns the current peak, 0–1.</summary>
    public float ReadPeak()
    {
        if (_capture != null)
        {
            while (_capture.GetNextPacketSize(out int frames) == 0 && frames > 0)
            {
                if (_capture.GetBuffer(out _, out int got, out _, out _, out _) != 0)
                {
                    break;
                }

                _capture.ReleaseBuffer(got);
            }
        }

        return _meter != null && _meter.GetPeakValue(out float peak) == 0 ? peak : 0f;
    }

    public void StopMeter()
    {
        _client?.Stop();
        ComHelper.Release(_capture);
        _capture = null;
        ComHelper.Release(_client);
        _client = null;
    }

    public void Dispose()
    {
        StopMeter();
        ComHelper.Release(_meter);
        _meter = null;
        ComHelper.Release(_volume);
        _volume = null;
        ComHelper.Release(_device);
        _device = null;
    }

    private IAudioEndpointVolume Volume => _volume ?? throw new ObjectDisposedException(nameof(MicrophoneSession));

    private object Activate(Guid iid)
    {
        Marshal.ThrowExceptionForHR(_device!.Activate(ref iid, AudioConst.ClsctxAll, IntPtr.Zero, out object iface));
        return iface;
    }
}
