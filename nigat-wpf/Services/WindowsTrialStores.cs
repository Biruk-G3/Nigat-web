using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Win32;

namespace Nigat.Services;

/// <summary>
/// Redundant Windows trial stores:
/// 1) DPAPI-encrypted file in %APPDATA%\Nigat\trial.dat
/// 2) DPAPI-encrypted registry value in HKCU\Software\Nigat\TrialState
/// Deleting either store causes TrialService to heal it from the surviving copy.
/// </summary>
internal sealed class DpapiFileTrialStore : ITrialStore
{
    private static readonly byte[] Entropy = Encoding.UTF8.GetBytes("Nigat.Trial.File.v1");
    private readonly string _filePath;

    public DpapiFileTrialStore(string? filePath = null)
    {
        string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        _filePath = string.IsNullOrWhiteSpace(filePath)
            ? Path.Combine(appData, "Nigat", "trial.dat")
            : filePath;
    }

    public TrialRecord? Load()
    {
        try
        {
            if (!File.Exists(_filePath))
            {
                return null;
            }

            byte[] encrypted = File.ReadAllBytes(_filePath);
            byte[] plain = ProtectedData.Unprotect(encrypted, Entropy, DataProtectionScope.CurrentUser);
            return TrialRecordSerializer.Deserialize(plain);
        }
        catch
        {
            return null;
        }
    }

    public void Save(TrialRecord record)
    {
        try
        {
            string? dir = Path.GetDirectoryName(_filePath);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }

            byte[] plain = TrialRecordSerializer.Serialize(record);
            byte[] encrypted = ProtectedData.Protect(plain, Entropy, DataProtectionScope.CurrentUser);
            string temp = _filePath + ".tmp";
            File.WriteAllBytes(temp, encrypted);
            File.Move(temp, _filePath, overwrite: true);
        }
        catch
        {
        }
    }
}

internal sealed class RegistryTrialStore : ITrialStore
{
    private const string RegistryPath = @"Software\Nigat";
    private const string ValueName = "TrialState";
    private static readonly byte[] Entropy = Encoding.UTF8.GetBytes("Nigat.Trial.Registry.v1");

    public TrialRecord? Load()
    {
        try
        {
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(RegistryPath, writable: false);
            if (key?.GetValue(ValueName) is not string b64 || string.IsNullOrWhiteSpace(b64))
            {
                return null;
            }

            byte[] encrypted = Convert.FromBase64String(b64);
            byte[] plain = ProtectedData.Unprotect(encrypted, Entropy, DataProtectionScope.CurrentUser);
            return TrialRecordSerializer.Deserialize(plain);
        }
        catch
        {
            return null;
        }
    }

    public void Save(TrialRecord record)
    {
        try
        {
            using RegistryKey? key = Registry.CurrentUser.CreateSubKey(RegistryPath, writable: true);
            if (key is null)
            {
                return;
            }

            byte[] plain = TrialRecordSerializer.Serialize(record);
            byte[] encrypted = ProtectedData.Protect(plain, Entropy, DataProtectionScope.CurrentUser);
            key.SetValue(ValueName, Convert.ToBase64String(encrypted), RegistryValueKind.String);
        }
        catch
        {
        }
    }
}

internal static class TrialRecordSerializer
{
    private sealed class Dto
    {
        public long StartTicks { get; set; }
        public long LatestTicks { get; set; }
        public bool Tampered { get; set; }
    }

    public static byte[] Serialize(TrialRecord record)
    {
        var dto = new Dto
        {
            StartTicks = record.TrialStartUtc.Ticks,
            LatestTicks = record.LatestSeenUtc.Ticks,
            Tampered = record.ClockTampered
        };
        return JsonSerializer.SerializeToUtf8Bytes(dto);
    }

    public static TrialRecord? Deserialize(byte[] bytes)
    {
        var dto = JsonSerializer.Deserialize<Dto>(bytes);
        if (dto is null || dto.StartTicks <= 0 || dto.LatestTicks <= 0)
        {
            return null;
        }

        return new TrialRecord(
            new DateTime(dto.StartTicks, DateTimeKind.Utc),
            new DateTime(dto.LatestTicks, DateTimeKind.Utc),
            dto.Tampered);
    }
}
