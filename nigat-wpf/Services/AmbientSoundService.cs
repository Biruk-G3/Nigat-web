using System;
using System.IO;
using System.Runtime.InteropServices;

namespace Nigat.Services;

public enum AmbientSoundKind
{
    None,
    Rain,
    Forest,
    CoffeeShop,
    Office,
    LoFi,
    Fireworks,
    Whispers,
    Waves
}

/// <summary>
/// Generates 8 procedural looping ambient focus soundscapes with volume control and sleep fade-out timer
/// using native Win32 winmm PlaySoundW (zero external dependencies).
/// </summary>
public sealed class AmbientSoundService : IDisposable
{
    private const uint SndAsync = 0x0001;
    private const uint SndNoDefault = 0x0002;
    private const uint SndMemory = 0x0004;
    private const uint SndLoop = 0x0008;
    private const uint SndPurge = 0x0040;

    private AmbientSoundKind _activeSound = AmbientSoundKind.None;
    private int _volumePercent = 60;
    private int _fadeMinutes;
    private DateTime? _stopAtUtc;
    private byte[]? _currentWavBuffer;
    private GCHandle _pinnedWavHandle;

    public AmbientSoundKind ActiveSound => _activeSound;
    public int VolumePercent => _volumePercent;
    public int FadeTimerMinutes => _fadeMinutes;
    public bool IsPlaying => _activeSound != AmbientSoundKind.None;

    public event Action? StateChanged;

    public void SetSound(AmbientSoundKind kind)
    {
        if (_activeSound == kind)
        {
            return;
        }

        StopPlaybackOnly();
        _activeSound = kind;

        if (_activeSound != AmbientSoundKind.None)
        {
            if (_fadeMinutes > 0)
            {
                _stopAtUtc = DateTime.UtcNow.AddMinutes(_fadeMinutes);
            }
            StartPlayback(_activeSound, _volumePercent);
        }
        else
        {
            _stopAtUtc = null;
        }

        StateChanged?.Invoke();
    }

    public void SetVolume(int volume)
    {
        int clamped = Math.Clamp(volume, 0, 100);
        if (_volumePercent == clamped)
        {
            return;
        }

        _volumePercent = clamped;
        if (_activeSound != AmbientSoundKind.None)
        {
            StartPlayback(_activeSound, _volumePercent);
        }

        StateChanged?.Invoke();
    }

    public void SetFadeTimer(int minutes)
    {
        _fadeMinutes = Math.Max(0, minutes);
        _stopAtUtc = (_fadeMinutes > 0 && _activeSound != AmbientSoundKind.None)
            ? DateTime.UtcNow.AddMinutes(_fadeMinutes)
            : null;
        StateChanged?.Invoke();
    }

    public void Tick(DateTime utcNow)
    {
        if (_stopAtUtc.HasValue && utcNow >= _stopAtUtc.Value && _activeSound != AmbientSoundKind.None)
        {
            _stopAtUtc = null;
            _fadeMinutes = 0;
            Stop();
        }
    }

    public void Stop()
    {
        StopPlaybackOnly();
        _activeSound = AmbientSoundKind.None;
        _stopAtUtc = null;
        StateChanged?.Invoke();
    }

    private void StartPlayback(AmbientSoundKind kind, int volumePercent)
    {
        StopPlaybackOnly();
        if (volumePercent <= 0 || !OperatingSystem.IsWindows())
        {
            return;
        }

        try
        {
            byte[] wav = SynthesizeLoopingWav(kind, volumePercent / 100.0);
            _currentWavBuffer = wav;
            _pinnedWavHandle = GCHandle.Alloc(_currentWavBuffer, GCHandleType.Pinned);
            IntPtr ptr = _pinnedWavHandle.AddrOfPinnedObject();
            if (!PlaySound(ptr, IntPtr.Zero, SndMemory | SndAsync | SndLoop | SndNoDefault))
            {
                StopPlaybackOnly();
            }
        }
        catch
        {
            StopPlaybackOnly();
        }
    }

    private void StopPlaybackOnly()
    {
        try
        {
            if (OperatingSystem.IsWindows())
            {
                PlaySound(IntPtr.Zero, IntPtr.Zero, SndPurge);
            }
        }
        catch
        {
        }
        finally
        {
            if (_pinnedWavHandle.IsAllocated)
            {
                _pinnedWavHandle.Free();
            }
            _currentWavBuffer = null;
        }
    }

    [DllImport("winmm.dll", SetLastError = false)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool PlaySound(IntPtr pszSound, IntPtr hmod, uint fdwSound);

    private static byte[] SynthesizeLoopingWav(AmbientSoundKind kind, double gain)
    {
        const int sampleRate = 22050;
        const int durationSeconds = 4;
        const int totalSamples = sampleRate * durationSeconds;
        const int dataSize = totalSamples * 2;

        var ms = new MemoryStream(44 + dataSize);
        using var bw = new BinaryWriter(ms);

        bw.Write("RIFF"u8);
        bw.Write(36 + dataSize);
        bw.Write("WAVE"u8);
        bw.Write("fmt "u8);
        bw.Write(16);
        bw.Write((short)1);
        bw.Write((short)1);
        bw.Write(sampleRate);
        bw.Write(sampleRate * 2);
        bw.Write((short)2);
        bw.Write((short)16);
        bw.Write("data"u8);
        bw.Write(dataSize);

        var rng = new Random(42 + (int)kind);
        double lp1 = 0.0;
        double lp2 = 0.0;
        double amplitude = Math.Clamp(gain, 0.0, 1.0) * 0.35;

        const int fadeSamples = sampleRate / 10;
        var raw = new double[totalSamples];

        for (int i = 0; i < totalSamples; i++)
        {
            double t = (double)i / sampleRate;
            double white = (rng.NextDouble() * 2.0) - 1.0;

            raw[i] = kind switch
            {
                AmbientSoundKind.Rain => SampleRain(white, t, ref lp1, ref lp2),
                AmbientSoundKind.Forest => SampleForest(white, t, ref lp1, ref lp2),
                AmbientSoundKind.CoffeeShop => SampleCoffeeShop(white, t, ref lp1, ref lp2),
                AmbientSoundKind.Office => SampleOffice(white, t, ref lp1, ref lp2),
                AmbientSoundKind.LoFi => SampleLoFi(white, t, ref lp1),
                AmbientSoundKind.Fireworks => SampleFireworks(white, t, ref lp1, ref lp2),
                AmbientSoundKind.Whispers => SampleWhispers(white, t, ref lp1, ref lp2),
                AmbientSoundKind.Waves => SampleWaves(white, t, ref lp1, ref lp2),
                _ => 0.0
            };
        }

        for (int i = 0; i < totalSamples; i++)
        {
            double val = raw[i];
            if (i < fadeSamples)
            {
                double mix = (double)i / fadeSamples;
                val = (val * mix) + (raw[totalSamples - fadeSamples + i] * (1.0 - mix));
            }

            short pcm = (short)Math.Clamp(val * amplitude * short.MaxValue, short.MinValue, short.MaxValue);
            bw.Write(pcm);
        }

        bw.Flush();
        return ms.ToArray();
    }

    private static double SampleRain(double white, double t, ref double lp1, ref double lp2)
    {
        lp1 = (lp1 * 0.86) + (white * 0.14);
        lp2 = (lp2 * 0.65) + (lp1 * 0.35);
        return lp2 * 1.8 * (0.78 + (0.22 * Math.Sin(2.0 * Math.PI * 0.25 * t)));
    }

    private static double SampleForest(double white, double t, ref double lp1, ref double lp2)
    {
        lp1 = (lp1 * 0.94) + (white * 0.06);
        lp2 = (lp2 * 0.90) + (lp1 * 0.10);
        double breeze = lp2 * (0.65 + (0.35 * Math.Sin(2.0 * Math.PI * 0.5 * t)));
        double chirpEnv = Math.Max(0.0, Math.Sin(2.0 * Math.PI * 0.25 * t) - 0.92) * 12.5;
        double chirp = chirpEnv * 0.08 * Math.Sin(2.0 * Math.PI * 1760.0 * t);
        return (breeze * 2.2) + chirp;
    }

    private static double SampleCoffeeShop(double white, double t, ref double lp1, ref double lp2)
    {
        lp1 = (lp1 * 0.92) + (white * 0.08);
        lp2 = (lp2 * 0.85) + (lp1 * 0.15);
        return (lp2 * 1.9) + (0.04 * Math.Sin(2.0 * Math.PI * 110.0 * t));
    }

    private static double SampleOffice(double white, double t, ref double lp1, ref double lp2)
    {
        lp1 = (lp1 * 0.95) + (white * 0.05);
        lp2 = (lp2 * 0.88) + (lp1 * 0.12);
        double acHum = 0.05 * Math.Sin(2.0 * Math.PI * 60.0 * t);
        return (lp2 * 1.5) + acHum;
    }

    private static double SampleLoFi(double white, double t, ref double lp1)
    {
        lp1 = (lp1 * 0.88) + (white * 0.12);
        double chord1 = Math.Sin(2.0 * Math.PI * 220.0 * t) + (0.6 * Math.Sin(2.0 * Math.PI * 261.63 * t)) + (0.5 * Math.Sin(2.0 * Math.PI * 329.63 * t));
        double chord2 = Math.Sin(2.0 * Math.PI * 196.0 * t) + (0.6 * Math.Sin(2.0 * Math.PI * 246.94 * t)) + (0.5 * Math.Sin(2.0 * Math.PI * 293.66 * t));
        double blend = 0.5 + (0.5 * Math.Sin(2.0 * Math.PI * 0.25 * t));
        return (((chord1 * blend) + (chord2 * (1.0 - blend))) * 0.14) + (lp1 * 0.18);
    }

    private static double SampleFireworks(double white, double t, ref double lp1, ref double lp2)
    {
        lp1 = (lp1 * 0.82) + (white * 0.18);
        lp2 = (lp2 * 0.72) + (lp1 * 0.28);
        double crackle = Math.Pow(Math.Max(0.0, Math.Sin(2.0 * Math.PI * 0.5 * t)), 8.0);
        return (lp2 * 0.8) + (white * crackle * 0.35);
    }

    private static double SampleWhispers(double white, double t, ref double lp1, ref double lp2)
    {
        // Soft warm pink/brown air noise
        lp1 = (lp1 * 0.96) + (white * 0.04);
        lp2 = (lp2 * 0.92) + (lp1 * 0.08);
        return lp2 * 2.4 * (0.85 + (0.15 * Math.Sin(2.0 * Math.PI * 0.25 * t)));
    }

    private static double SampleWaves(double white, double t, ref double lp1, ref double lp2)
    {
        lp1 = (lp1 * 0.91) + (white * 0.09);
        lp2 = (lp2 * 0.78) + (lp1 * 0.22);
        double tide = 0.35 + (0.65 * Math.Pow(0.5 + (0.5 * Math.Sin(2.0 * Math.PI * 0.25 * t)), 1.5));
        return lp2 * 2.2 * tide;
    }

    public void Dispose() => Stop();
}
