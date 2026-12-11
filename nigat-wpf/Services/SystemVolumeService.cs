using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using NAudio.CoreAudioApi;

namespace Nigat.Services;

public sealed record VolumeSnapshot(int VolumePercent, bool IsMuted, bool IsAvailable);

public sealed record AudioSessionItem(
    string SessionKey,
    string DisplayName,
    int VolumePercent,
    bool IsMuted);

/// <summary>
/// Controls Windows default audio render endpoint, capture microphone mute,
/// and per-application WASAPI AudioSessionManager volume/mute state via NAudio.CoreAudioApi.
/// </summary>
public sealed class SystemVolumeService
{
    private const int VolumeStepPercent = 5;

    public VolumeSnapshot Current { get; private set; } = new(50, false, true);

    public VolumeSnapshot Refresh()
    {
        try
        {
            using var enumerator = new MMDeviceEnumerator();
            using MMDevice device = GetDefaultPlaybackDevice(enumerator);
            AudioEndpointVolume endpoint = device.AudioEndpointVolume;

            int percent = Math.Clamp((int)Math.Round(endpoint.MasterVolumeLevelScalar * 100f), 0, 100);
            var snap = new VolumeSnapshot(percent, endpoint.Mute, true);
            Current = snap;
            return snap;
        }
        catch
        {
            return Current with { IsAvailable = true };
        }
    }

    public VolumeSnapshot SetMasterVolume(int percent)
    {
        int clamped = Math.Clamp(percent, 0, 100);
        try
        {
            using var enumerator = new MMDeviceEnumerator();
            using MMDevice device = GetDefaultPlaybackDevice(enumerator);
            AudioEndpointVolume endpoint = device.AudioEndpointVolume;
            endpoint.MasterVolumeLevelScalar = clamped / 100f;
            if (clamped > 0 && endpoint.Mute)
            {
                endpoint.Mute = false;
            }
            var snap = new VolumeSnapshot(clamped, endpoint.Mute, true);
            Current = snap;
            return snap;
        }
        catch
        {
            var snap = Current with { VolumePercent = clamped };
            Current = snap;
            return snap;
        }
    }

    public VolumeSnapshot StepVolume(int deltaPercent)
    {
        try
        {
            using var enumerator = new MMDeviceEnumerator();
            using MMDevice device = GetDefaultPlaybackDevice(enumerator);
            AudioEndpointVolume endpoint = device.AudioEndpointVolume;

            int current = Math.Clamp((int)Math.Round(endpoint.MasterVolumeLevelScalar * 100f), 0, 100);
            int next = Math.Clamp(current + deltaPercent, 0, 100);

            if (deltaPercent > 0 && endpoint.Mute)
            {
                endpoint.Mute = false;
            }

            endpoint.MasterVolumeLevelScalar = next / 100f;
            var snap = new VolumeSnapshot(next, endpoint.Mute, true);
            Current = snap;
            return snap;
        }
        catch
        {
            SendVirtualKey(deltaPercent >= 0 ? VK_VOLUME_UP : VK_VOLUME_DOWN);
            int next = Math.Clamp(Current.VolumePercent + (deltaPercent >= 0 ? 2 : -2), 0, 100);
            var snap = new VolumeSnapshot(next, deltaPercent > 0 ? false : Current.IsMuted, true);
            Current = snap;
            return snap;
        }
    }

    public VolumeSnapshot VolumeUp() => StepVolume(VolumeStepPercent);

    public VolumeSnapshot VolumeDown() => StepVolume(-VolumeStepPercent);

    public VolumeSnapshot ToggleMute()
    {
        try
        {
            using var enumerator = new MMDeviceEnumerator();
            using MMDevice device = GetDefaultPlaybackDevice(enumerator);
            AudioEndpointVolume endpoint = device.AudioEndpointVolume;

            bool nextMuted = !endpoint.Mute;
            endpoint.Mute = nextMuted;

            int percent = Math.Clamp((int)Math.Round(endpoint.MasterVolumeLevelScalar * 100f), 0, 100);
            var snap = new VolumeSnapshot(percent, nextMuted, true);
            Current = snap;
            return snap;
        }
        catch
        {
            SendVirtualKey(VK_VOLUME_MUTE);
            var snap = Current with { IsMuted = !Current.IsMuted, IsAvailable = true };
            Current = snap;
            return snap;
        }
    }

    public bool IsMicrophoneMuted()
    {
        try
        {
            using var enumerator = new MMDeviceEnumerator();
            using MMDevice mic = enumerator.GetDefaultAudioEndpoint(DataFlow.Capture, Role.Communications);
            return mic.AudioEndpointVolume.Mute;
        }
        catch
        {
            return false;
        }
    }

    public bool ToggleMicrophoneMute()
    {
        try
        {
            using var enumerator = new MMDeviceEnumerator();
            using MMDevice mic = enumerator.GetDefaultAudioEndpoint(DataFlow.Capture, Role.Communications);
            bool next = !mic.AudioEndpointVolume.Mute;
            mic.AudioEndpointVolume.Mute = next;
            return next;
        }
        catch
        {
            return false;
        }
    }

    public List<AudioSessionItem> GetAudioSessions()
    {
        var list = new List<AudioSessionItem>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        try
        {
            using var enumerator = new MMDeviceEnumerator();
            using MMDevice device = GetDefaultPlaybackDevice(enumerator);
            SessionCollection sessions = device.AudioSessionManager.Sessions;

            for (int i = 0; i < sessions.Count; i++)
            {
                AudioSessionControl session = sessions[i];
                string id = session.GetSessionInstanceIdentifier ?? $"session-{i}";
                string name = ResolveSessionName(session, id);
                if (string.IsNullOrWhiteSpace(name) || !seen.Add(name))
                {
                    continue;
                }

                SimpleAudioVolume vol = session.SimpleAudioVolume;
                int pct = Math.Clamp((int)Math.Round(vol.Volume * 100f), 0, 100);
                list.Add(new AudioSessionItem(id, name, pct, vol.Mute));
            }
        }
        catch
        {
        }

        return list;
    }

    public void SetSessionVolume(string sessionKey, int volumePercent)
    {
        float scalar = Math.Clamp(volumePercent, 0, 100) / 100f;
        try
        {
            using var enumerator = new MMDeviceEnumerator();
            using MMDevice device = GetDefaultPlaybackDevice(enumerator);
            SessionCollection sessions = device.AudioSessionManager.Sessions;

            for (int i = 0; i < sessions.Count; i++)
            {
                AudioSessionControl session = sessions[i];
                string id = session.GetSessionInstanceIdentifier ?? $"session-{i}";
                if (string.Equals(id, sessionKey, StringComparison.OrdinalIgnoreCase))
                {
                    session.SimpleAudioVolume.Volume = scalar;
                    if (volumePercent > 0 && session.SimpleAudioVolume.Mute)
                    {
                        session.SimpleAudioVolume.Mute = false;
                    }
                    break;
                }
            }
        }
        catch
        {
        }
    }

    public void ToggleSessionMute(string sessionKey)
    {
        try
        {
            using var enumerator = new MMDeviceEnumerator();
            using MMDevice device = GetDefaultPlaybackDevice(enumerator);
            SessionCollection sessions = device.AudioSessionManager.Sessions;

            for (int i = 0; i < sessions.Count; i++)
            {
                AudioSessionControl session = sessions[i];
                string id = session.GetSessionInstanceIdentifier ?? $"session-{i}";
                if (string.Equals(id, sessionKey, StringComparison.OrdinalIgnoreCase))
                {
                    session.SimpleAudioVolume.Mute = !session.SimpleAudioVolume.Mute;
                    break;
                }
            }
        }
        catch
        {
        }
    }

    private static string ResolveSessionName(AudioSessionControl session, string sessionId)
    {
        if (session.IsSystemSoundsSession)
        {
            return "System sounds";
        }

        if (!string.IsNullOrWhiteSpace(session.DisplayName) && !session.DisplayName.StartsWith("@"))
        {
            return session.DisplayName;
        }

        try
        {
            uint pid = session.GetProcessID;
            if (pid > 0)
            {
                using var proc = Process.GetProcessById((int)pid);
                if (!string.IsNullOrWhiteSpace(proc.ProcessName))
                {
                    return char.ToUpperInvariant(proc.ProcessName[0]) + proc.ProcessName[1..];
                }
            }
        }
        catch
        {
        }

        int idx = sessionId.LastIndexOf('\\');
        if (idx >= 0 && idx + 1 < sessionId.Length)
        {
            string tail = sessionId[(idx + 1)..];
            int pipe = tail.IndexOf('|');
            if (pipe > 0) tail = tail[..pipe];
            return Path.GetFileNameWithoutExtension(tail);
        }

        return "App Audio";
    }

    private static MMDevice GetDefaultPlaybackDevice(MMDeviceEnumerator enumerator)
    {
        try
        {
            return enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
        }
        catch
        {
            return enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Console);
        }
    }

    private static void SendVirtualKey(ushort vk)
    {
        var inputs = new INPUT[]
        {
            new() { type = INPUT_KEYBOARD, U = new InputUnion { ki = new KEYBDINPUT { wVk = vk } } },
            new() { type = INPUT_KEYBOARD, U = new InputUnion { ki = new KEYBDINPUT { wVk = vk, dwFlags = KEYEVENTF_KEYUP } } }
        };
        _ = SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<INPUT>());
    }

    private const uint INPUT_KEYBOARD = 1;
    private const uint KEYEVENTF_KEYUP = 0x0002;
    private const ushort VK_VOLUME_MUTE = 0xAD;
    private const ushort VK_VOLUME_DOWN = 0xAE;
    private const ushort VK_VOLUME_UP = 0xAF;

    [StructLayout(LayoutKind.Sequential)]
    private struct INPUT
    {
        public uint type;
        public InputUnion U;
    }

    [StructLayout(LayoutKind.Explicit)]
    private struct InputUnion
    {
        [FieldOffset(0)]
        public KEYBDINPUT ki;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct KEYBDINPUT
    {
        public ushort wVk;
        public ushort wScan;
        public uint dwFlags;
        public uint time;
        public IntPtr dwExtraInfo;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint nInputs, [MarshalAs(UnmanagedType.LPArray), In] INPUT[] pInputs, int cbSize);
}
