using System.Runtime.InteropServices;
using MyLifeCamController.Core.DirectShow;

namespace MyLifeCamController.Core.Audio;

/// <summary>A recording device (audio capture endpoint) as seen by Windows.</summary>
/// <param name="Id">Endpoint id; stable for the same device, used to store settings.</param>
/// <param name="Name">Friendly name, e.g. "Microphone (LifeCam Studio)".</param>
public sealed record MicrophoneInfo(string Id, string Name)
{
    public override string ToString() => Name;

    /// <summary>Lists the microphones that are currently connected and enabled.</summary>
    public static IReadOnlyList<MicrophoneInfo> ListActive()
    {
        var result = new List<MicrophoneInfo>();
        var enumerator = CreateEnumerator();
        IMMDeviceCollection? collection = null;
        try
        {
            Marshal.ThrowExceptionForHR(enumerator.EnumAudioEndpoints(AudioConst.DataFlowCapture, AudioConst.DeviceStateActive, out collection));
            Marshal.ThrowExceptionForHR(collection.GetCount(out int count));
            for (int i = 0; i < count; i++)
            {
                if (collection.Item(i, out var device) != 0)
                {
                    continue;
                }

                try
                {
                    result.Add(Describe(device));
                }
                finally
                {
                    ComHelper.Release(device);
                }
            }
        }
        finally
        {
            ComHelper.Release(collection);
            ComHelper.Release(enumerator);
        }

        return result;
    }

    /// <summary>Id of the Windows default microphone, or null if there is none.</summary>
    public static string? DefaultId()
    {
        var enumerator = CreateEnumerator();
        try
        {
            if (enumerator.GetDefaultAudioEndpoint(AudioConst.DataFlowCapture, AudioConst.RoleConsole, out var device) != 0 || device == null)
            {
                return null;
            }

            try
            {
                return device.GetId(out string id) == 0 ? id : null;
            }
            finally
            {
                ComHelper.Release(device);
            }
        }
        finally
        {
            ComHelper.Release(enumerator);
        }
    }

    internal static IMMDeviceEnumerator CreateEnumerator()
    {
        var type = Type.GetTypeFromCLSID(AudioGuids.CLSID_MMDeviceEnumerator, throwOnError: true)!;
        return (IMMDeviceEnumerator)Activator.CreateInstance(type)!;
    }

    private static MicrophoneInfo Describe(IMMDevice device)
    {
        Marshal.ThrowExceptionForHR(device.GetId(out string id));
        string name = ReadFriendlyName(device) ?? Lang.T("Microfone desconhecido", "Unknown microphone");
        return new MicrophoneInfo(id, name);
    }

    private static string? ReadFriendlyName(IMMDevice device)
    {
        if (device.OpenPropertyStore(AudioConst.StgmRead, out var store) != 0 || store == null)
        {
            return null;
        }

        try
        {
            var key = AudioKeys.DeviceFriendlyName;
            if (store.GetValue(ref key, out var value) != 0)
            {
                return null;
            }

            try
            {
                return value.VarType == AudioConst.VtLpwstr ? Marshal.PtrToStringUni(value.Value) : null;
            }
            finally
            {
                AudioNative.PropVariantClear(ref value);
            }
        }
        finally
        {
            ComHelper.Release(store);
        }
    }
}
