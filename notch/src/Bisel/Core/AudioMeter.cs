using System.Runtime.InteropServices;

namespace Bisel.Core;

/// <summary>How loud the default playback device is right now, 0 to 1. Windows measures it anyway; asking is one call and records nothing.</summary>
internal static class AudioMeter
{
    static IAudioMeterInformation? _meter;
    static long _retry;

    public static float Peak()
    {
        try
        {
            if (_meter is null)
            {
                var now = Environment.TickCount64;
                if (now < _retry) return 0;
                _retry = now + 3000;
                var devices = (IMMDeviceEnumerator)new MMDeviceEnumerator();
                if (devices.GetDefaultAudioEndpoint(0, 1, out var device) != 0) return 0;
                var iid = typeof(IAudioMeterInformation).GUID;
                if (device.Activate(ref iid, 23, 0, out var o) != 0) return 0;
                _meter = (IAudioMeterInformation)o;
            }
            if (_meter.GetPeakValue(out var peak) == 0) return peak;
        }
        catch (Exception ex) when (ex is COMException or InvalidCastException) { }
        _meter = null; // the device went away: another one in a moment
        return 0;
    }

    /// <summary>Another device may play now.</summary>
    public static void Forget() => _meter = null;

    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
    class MMDeviceEnumerator;

    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDeviceEnumerator
    {
        [PreserveSig] int EnumAudioEndpoints(int flow, int mask, out nint devices);
        [PreserveSig] int GetDefaultAudioEndpoint(int flow, int role, out IMMDevice device);
    }

    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDevice
    {
        [PreserveSig] int Activate(ref Guid iid, int clsCtx, nint activationParams, [MarshalAs(UnmanagedType.IUnknown)] out object iface);
    }

    [ComImport, Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioMeterInformation
    {
        [PreserveSig] int GetPeakValue(out float peak);
    }
}
