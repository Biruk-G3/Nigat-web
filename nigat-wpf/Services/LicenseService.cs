using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Nigat.Services;

public sealed record StoredLicenseRecord(
    string LicenseKey,
    string LicenseId,
    string Buyer,
    string IssueDate,
    string Edition,
    string MachineIdHash,
    DateTime ActivatedAtUtc,
    string? ExpiresDate = null);

public sealed record StoredCloudEntitlement(
    string DeviceId,
    string BuyerName,
    string PlanTier,
    string Status,
    DateTime? ExpiresAtUtc,
    DateTime LastSyncedUtc);

public interface ILicenseStore
{
    StoredLicenseRecord? LoadLicense();
    void SaveLicense(StoredLicenseRecord record);
    void ClearLicense();

    IReadOnlySet<string> LoadRevokedIds();
    void SaveRevokedIds(IEnumerable<string> revokedIds);

    StoredCloudEntitlement? LoadCloudEntitlement() => null;
    void SaveCloudEntitlement(StoredCloudEntitlement entitlement) { }
    void ClearCloudEntitlement() { }
}

public interface ILicenseService
{
    string DeviceId { get; }
    StoredLicenseRecord? CurrentLicense { get; }
    StoredCloudEntitlement? CurrentCloudEntitlement { get; }
    bool IsLicensed { get; }
    LicenseState EvaluateOverallState(ITrialService trialService, DateTime utcNow, out TrialStatus trialStatus);
    LicenseVerificationResult Activate(string rawKey);
    void Deactivate();
    void ApplyCloudEntitlement(StoredCloudEntitlement? entitlement);
    Task<bool> RefreshRevocationListAsync(string? url, CancellationToken cancellationToken = default);
}

/// <summary>
/// Manages offline ECDSA P-256 license verification (including expiring subscription keys),
/// DPAPI-cached cloud subscription entitlements, 72h offline grace, and Freemium panel gating.
/// </summary>
public sealed class LicenseService : ILicenseService
{
    public const string DefaultPublicKeySpkiBase64 =
        "MFkwEwYHKoZIzj0CAQYIKoZIzj0DAQcDQgAEslPxe5iBvO199Wyp9bofV9owHObcXxCPGZRzjPnHyBGspFx0mmYVsJI3v2+Uf3skIryWy3tEuGS0qrzIMP8hEA==";

    public const string SupportTelegramHandle = "@BirukGII";
    public const string LicensePriceEtb = "299 ETB/Mo";
    public static readonly TimeSpan OfflineGraceWindow = TimeSpan.FromHours(72);

    private static readonly HashSet<string> FreePanelIds = new(StringComparer.OrdinalIgnoreCase)
    {
        "home",
        "calendar",
        "license"
    };

    private readonly ILicenseStore _store;
    private readonly string _publicKeySpkiBase64;
    private readonly string _machineIdHash;
    private readonly string _deviceId;
    private readonly HashSet<string> _revokedIds;

    public string DeviceId => _deviceId;
    public StoredLicenseRecord? CurrentLicense { get; private set; }
    public StoredCloudEntitlement? CurrentCloudEntitlement { get; private set; }

    public bool IsLicensed =>
        IsStoredLicenseValidAt(CurrentLicense, DateTime.UtcNow) ||
        (CurrentCloudEntitlement is not null && IsCloudEntitlementProActive(CurrentCloudEntitlement, DateTime.UtcNow));

    public LicenseService(
        ILicenseStore store,
        string? publicKeySpkiBase64 = null,
        string? machineIdentifier = null)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _publicKeySpkiBase64 = string.IsNullOrWhiteSpace(publicKeySpkiBase64)
            ? DefaultPublicKeySpkiBase64
            : publicKeySpkiBase64;
        string rawMachine = string.IsNullOrWhiteSpace(machineIdentifier) ? Environment.MachineName : machineIdentifier;
        _machineIdHash = ComputeMachineIdHash(rawMachine);
        _deviceId = ComputeDeviceId(rawMachine);

        _revokedIds = new HashSet<string>(_store.LoadRevokedIds(), StringComparer.OrdinalIgnoreCase);
        CurrentCloudEntitlement = _store.LoadCloudEntitlement();
        LoadAndVerifyStoredLicense();
    }

    public static bool IsFreePanel(string panelId) =>
        !string.IsNullOrWhiteSpace(panelId) && FreePanelIds.Contains(panelId.Trim());

    public static bool HasProAccess(LicenseState state) =>
        state is LicenseState.Trial or LicenseState.Licensed or LicenseState.Grace;

    public LicenseState EvaluateOverallState(ITrialService trialService, DateTime utcNow, out TrialStatus trialStatus)
    {
        ArgumentNullException.ThrowIfNull(trialService);
        DateTime now = utcNow.Kind == DateTimeKind.Utc ? utcNow : utcNow.ToUniversalTime();
        trialStatus = trialService.Evaluate(now);

        // 1. Valid non-expired offline P-256 key takes highest precedence unless explicitly revoked in cloud.
        if (CurrentCloudEntitlement is { Status: "revoked" })
        {
            return LicenseState.TrialExpired;
        }

        if (IsStoredLicenseValidAt(CurrentLicense, now))
        {
            return LicenseState.Licensed;
        }

        // 2. Cloud-managed Pro subscription + 72h offline grace window
        if (CurrentCloudEntitlement is not null)
        {
            if (CurrentCloudEntitlement.PlanTier.StartsWith("pro_", StringComparison.OrdinalIgnoreCase))
            {
                if (IsCloudEntitlementProActive(CurrentCloudEntitlement, now))
                {
                    return LicenseState.Licensed;
                }

                if (IsWithinOfflineGrace(CurrentCloudEntitlement, now))
                {
                    return LicenseState.Grace;
                }

                return LicenseState.TrialExpired;
            }

            if (string.Equals(CurrentCloudEntitlement.PlanTier, "free", StringComparison.OrdinalIgnoreCase))
            {
                return LicenseState.TrialExpired;
            }

            if (string.Equals(CurrentCloudEntitlement.PlanTier, "trial", StringComparison.OrdinalIgnoreCase) &&
                CurrentCloudEntitlement.ExpiresAtUtc is { } cloudTrialEnd)
            {
                if (now <= cloudTrialEnd && !trialStatus.IsClockTampered)
                {
                    int daysLeft = Math.Clamp((int)Math.Ceiling((cloudTrialEnd - now).TotalDays), 0, TrialService.TrialDurationDays);
                    trialStatus = trialStatus with
                    {
                        IsExpired = false,
                        DaysRemaining = daysLeft,
                        DaysUsed = Math.Max(0, TrialService.TrialDurationDays - daysLeft),
                        ShouldShowGentleReminder = daysLeft <= 2
                    };
                    return LicenseState.Trial;
                }
            }
        }

        return trialStatus.IsExpired ? LicenseState.TrialExpired : LicenseState.Trial;
    }

    public LicenseVerificationResult Activate(string rawKey)
    {
        LicenseVerificationResult result = LicenseTokenCodec.VerifyToken(
            rawKey,
            _publicKeySpkiBase64,
            _revokedIds,
            DateTime.UtcNow);

        if (result.Status != LicenseValidationStatus.Valid || result.Payload is null)
        {
            return result;
        }

        var stored = new StoredLicenseRecord(
            result.NormalizedKey,
            result.Payload.LicenseId,
            result.Payload.Buyer,
            result.Payload.IssueDate,
            result.Payload.Edition,
            _machineIdHash,
            DateTime.UtcNow,
            result.Payload.ExpiresDate);

        _store.SaveLicense(stored);
        CurrentLicense = stored;
        return result;
    }

    public void Deactivate()
    {
        CurrentLicense = null;
        _store.ClearLicense();
    }

    public void ApplyCloudEntitlement(StoredCloudEntitlement? entitlement)
    {
        CurrentCloudEntitlement = entitlement;
        if (entitlement is null)
        {
            _store.ClearCloudEntitlement();
        }
        else
        {
            _store.SaveCloudEntitlement(entitlement);
        }
    }

    public async Task<bool> RefreshRevocationListAsync(string? url, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(url) ||
            !Uri.TryCreate(url.Trim(), UriKind.Absolute, out Uri? uri) ||
            uri.Scheme != Uri.UriSchemeHttps)
        {
            return false;
        }

        try
        {
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            cts.CancelAfter(TimeSpan.FromSeconds(5));

            using var http = new HttpClient();
            http.DefaultRequestHeaders.UserAgent.ParseAdd("NigatDesktop/1.0");
            string json = await http.GetStringAsync(uri, cts.Token).ConfigureAwait(false);
            var parsed = JsonSerializer.Deserialize<List<string>>(json);
            if (parsed is null)
            {
                return false;
            }

            _revokedIds.Clear();
            foreach (string id in parsed)
            {
                if (!string.IsNullOrWhiteSpace(id))
                {
                    _revokedIds.Add(id.Trim());
                }
            }

            _store.SaveRevokedIds(_revokedIds);
            LoadAndVerifyStoredLicense();
            return true;
        }
        catch
        {
            return false;
        }
    }

    private void LoadAndVerifyStoredLicense()
    {
        StoredLicenseRecord? stored = _store.LoadLicense();
        if (stored is null)
        {
            CurrentLicense = null;
            return;
        }

        LicenseVerificationResult result = LicenseTokenCodec.VerifyToken(
            stored.LicenseKey,
            _publicKeySpkiBase64,
            _revokedIds,
            DateTime.UtcNow);

        if (result.Status != LicenseValidationStatus.Valid)
        {
            CurrentLicense = null;
            return;
        }

        CurrentLicense = stored;
    }

    private static bool IsStoredLicenseValidAt(StoredLicenseRecord? record, DateTime utcNow)
    {
        if (record is null)
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(record.ExpiresDate))
        {
            return true;
        }

        if (DateTime.TryParseExact(
            record.ExpiresDate.Trim(),
            "yyyy-MM-dd",
            CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
            out DateTime expUtc))
        {
            return utcNow.Date <= expUtc.Date;
        }

        return true;
    }

    private static bool IsCloudEntitlementProActive(StoredCloudEntitlement ent, DateTime utcNow)
    {
        if (!string.Equals(ent.Status, "active", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(ent.Status, "grace", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (!ent.PlanTier.StartsWith("pro_", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        return ent.ExpiresAtUtc is null || utcNow <= ent.ExpiresAtUtc.Value;
    }

    private static bool IsWithinOfflineGrace(StoredCloudEntitlement ent, DateTime utcNow)
    {
        if (string.Equals(ent.Status, "revoked", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(ent.Status, "expired", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (ent.ExpiresAtUtc is null)
        {
            return false;
        }

        // Allow up to 72h grace past expiration only if we haven't synced a hard expiry recently
        return utcNow <= ent.ExpiresAtUtc.Value + OfflineGraceWindow &&
               utcNow - ent.LastSyncedUtc <= OfflineGraceWindow;
    }

    public static string ComputeDeviceId(string? machineIdentifier)
    {
        string raw = string.IsNullOrWhiteSpace(machineIdentifier)
            ? Environment.MachineName
            : machineIdentifier.Trim();
        byte[] digest = SHA256.HashData(Encoding.UTF8.GetBytes($"nigat.device.v1|{raw}"));
        return $"nigat-{Convert.ToHexString(digest).ToLowerInvariant()[..16]}";
    }

    private static string ComputeMachineIdHash(string? machineIdentifier)
    {
        string raw = string.IsNullOrWhiteSpace(machineIdentifier)
            ? Environment.MachineName
            : machineIdentifier.Trim();
        byte[] digest = SHA256.HashData(Encoding.UTF8.GetBytes($"nigat.machine|{raw}"));
        return Convert.ToHexString(digest).ToLowerInvariant()[..16];
    }
}
