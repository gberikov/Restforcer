using System.Runtime.InteropServices;

namespace Restforcer;

/// <summary>Finds which processes are recording audio, through Core Audio capture sessions.</summary>
public static class Microphone
{
    private const int Capture = 1, DeviceActive = 1, SessionActive = 1, ClsctxAll = 23;

    /// <summary>Process names, without .exe, that are recording right now.</summary>
    public static HashSet<string> Users()
    {
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            var pids = RecordingPids();
            if (pids.Count == 0) return names;
            var processes = Native.Processes();
            foreach (var pid in pids)
            {
                var id = pid;
                // WebView2 apps such as WhatsApp record from a shared-name helper; the app itself is its ancestor
                for (var depth = 0; depth < 8 && processes.TryGetValue(id, out var p); depth++, id = p.Parent)
                {
                    names.Add(p.Name);
                    if (!p.Name.Equals("msedgewebview2", StringComparison.OrdinalIgnoreCase)) break;
                }
            }
        }
        catch (COMException)
        {
            // An audio device was unplugged while being read; the next tick reads again
        }
        return names;
    }

    private static HashSet<uint> RecordingPids()
    {
        var pids = new HashSet<uint>();
        var enumerator = (IMMDeviceEnumerator)new MMDeviceEnumerator();
        enumerator.EnumAudioEndpoints(Capture, DeviceActive, out var devices);
        devices.GetCount(out var deviceCount);
        for (uint d = 0; d < deviceCount; d++)
        {
            devices.Item(d, out var device);
            var iid = typeof(IAudioSessionManager2).GUID;
            device.Activate(ref iid, ClsctxAll, 0, out var manager);
            ((IAudioSessionManager2)manager).GetSessionEnumerator(out var sessions);
            sessions.GetCount(out var sessionCount);
            for (var s = 0; s < sessionCount; s++)
            {
                sessions.GetSession(s, out var session);
                var control = (IAudioSessionControl2)session;
                control.GetState(out var state);
                if (state != SessionActive) continue;
                control.GetProcessId(out var pid);
                pids.Add(pid);
            }
        }
        return pids;
    }

    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
    private class MMDeviceEnumerator;

    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDeviceEnumerator
    {
        void EnumAudioEndpoints(int dataFlow, int stateMask, out IMMDeviceCollection devices);
    }

    [ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDeviceCollection
    {
        void GetCount(out uint count);
        void Item(uint index, out IMMDevice device);
    }

    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDevice
    {
        void Activate(ref Guid iid, int context, nint parameters, [MarshalAs(UnmanagedType.IUnknown)] out object instance);
    }

    [ComImport, Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioSessionManager2
    {
        void GetAudioSessionControl(nint sessionId, uint flags, out nint control);
        void GetSimpleAudioVolume(nint sessionId, uint flags, out nint volume);
        void GetSessionEnumerator(out IAudioSessionEnumerator sessions);
    }

    [ComImport, Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioSessionEnumerator
    {
        void GetCount(out int count);
        void GetSession(int index, [MarshalAs(UnmanagedType.IUnknown)] out object session);
    }

    // Only GetState and GetProcessId are called; the rest keep their places in the vtable
    [ComImport, Guid("BFB7FF88-7239-4FC9-8FA2-07C950BE9C6D"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioSessionControl2
    {
        void GetState(out int state);
        void GetDisplayName(out nint name);
        void SetDisplayName(nint name, nint context);
        void GetIconPath(out nint path);
        void SetIconPath(nint path, nint context);
        void GetGroupingParam(out Guid grouping);
        void SetGroupingParam(nint grouping, nint context);
        void RegisterAudioSessionNotification(nint events);
        void UnregisterAudioSessionNotification(nint events);
        void GetSessionIdentifier(out nint id);
        void GetSessionInstanceIdentifier(out nint id);
        void GetProcessId(out uint pid);
    }
}
