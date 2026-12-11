using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Win32;

namespace Nigat.Services;

/// <summary>
/// DPAPI-protected local store for verified license data (%APPDATA%\Nigat\license.dat)
/// and cached revoked IDs (%APPDATA%\Nigat\revoked.json).
/// </summary>
internal sealed class DpapiLicenseStore : ILicenseStore
{
    private static readonly byte[] Entropy = Encoding.UTF8.GetBytes("Nigat.License.Store.v1");
    private readonly string _licensePath;
    private readonly string _revokedPath;
    private readonly string _cloudPath;

    public DpapiLicenseStore(string? directoryPath = null)
    {
        string dir = string.IsNullOrWhiteSpace(directoryPath)
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Nigat")
            : directoryPath;

        _licensePath = Path.Combine(dir, "license.dat");
        _revokedPath = Path.Combine(dir, "revoked.json");
        _cloudPath = Path.Combine(dir, "entitlement.dat");
    }

    public StoredLicenseRecord? LoadLicense()
    {
        try
        {
            if (!File.Exists(_licensePath))
            {
                return null;
            }

            byte[] encrypted = File.ReadAllBytes(_licensePath);
            byte[] plain = ProtectedData.Unprotect(encrypted, Entropy, DataProtectionScope.CurrentUser);
            return JsonSerializer.Deserialize<StoredLicenseRecord>(plain);
        }
        catch
        {
            return null;
        }
    }

    public void SaveLicense(StoredLicenseRecord record)
    {
        string? dir = Path.GetDirectoryName(_licensePath);
        if (!string.IsNullOrEmpty(dir))
        {
            Directory.CreateDirectory(dir);
        }

        byte[] plain = JsonSerializer.SerializeToUtf8Bytes(record);
        byte[] encrypted = ProtectedData.Protect(plain, Entropy, DataProtectionScope.CurrentUser);
        string temp = _licensePath + ".tmp";
        File.WriteAllBytes(temp, encrypted);
        File.Move(temp, _licensePath, overwrite: true);
    }

    public void ClearLicense()
    {
        try
        {
            if (File.Exists(_licensePath))
            {
                File.Delete(_licensePath);
            }
        }
        catch
        {
        }
    }

    public StoredCloudEntitlement? LoadCloudEntitlement()
    {
        try
        {
            if (!File.Exists(_cloudPath))
            {
                return null;
            }

            byte[] encrypted = File.ReadAllBytes(_cloudPath);
            byte[] plain = ProtectedData.Unprotect(encrypted, Entropy, DataProtectionScope.CurrentUser);
            return JsonSerializer.Deserialize<StoredCloudEntitlement>(plain);
        }
        catch
        {
            return null;
        }
    }

    public void SaveCloudEntitlement(StoredCloudEntitlement entitlement)
    {
        try
        {
            string? dir = Path.GetDirectoryName(_cloudPath);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }

            byte[] plain = JsonSerializer.SerializeToUtf8Bytes(entitlement);
            byte[] encrypted = ProtectedData.Protect(plain, Entropy, DataProtectionScope.CurrentUser);
            string temp = _cloudPath + ".tmp";
            File.WriteAllBytes(temp, encrypted);
            File.Move(temp, _cloudPath, overwrite: true);
        }
        catch
        {
        }
    }

    public void ClearCloudEntitlement()
    {
        try
        {
            if (File.Exists(_cloudPath))
            {
                File.Delete(_cloudPath);
            }
        }
        catch
        {
        }
    }

    public IReadOnlySet<string> LoadRevokedIds()
    {
        try
        {
            if (!File.Exists(_revokedPath))
            {
                return new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            }

            string json = File.ReadAllText(_revokedPath, Encoding.UTF8);
            var list = JsonSerializer.Deserialize<List<string>>(json) ?? [];
            return new HashSet<string>(list, StringComparer.OrdinalIgnoreCase);
        }
        catch
        {
            return new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        }
    }

    public void SaveRevokedIds(IEnumerable<string> revokedIds)
    {
        try
        {
            string? dir = Path.GetDirectoryName(_revokedPath);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }

            string json = JsonSerializer.Serialize(new List<string>(revokedIds));
            string temp = _revokedPath + ".tmp";
            File.WriteAllText(temp, json, new UTF8Encoding(false));
            File.Move(temp, _revokedPath, overwrite: true);
        }
        catch
        {
        }
    }

    public static string ReadWindowsMachineIdentifier()
    {
        try
        {
            using RegistryKey? key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Cryptography", false);
            string? guid = key?.GetValue("MachineGuid") as string;
            if (!string.IsNullOrWhiteSpace(guid))
            {
                return $"{Environment.MachineName}|{guid}";
            }
        }
        catch
        {
        }

        return $"{Environment.MachineName}|{Environment.UserName}";
    }
}
