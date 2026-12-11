using System;
using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Nigat.Services;

/// <summary>
/// Background Firestore REST sync client for zero-login trial registration and
/// Admin-governed Pro subscription updates. Fails silently offline so startup never blocks.
/// </summary>
public sealed class CloudSyncService
{
    public const string DefaultProjectId = "folkloric-principle-6v85f";
    public const string DefaultDatabaseId = "ai-studio-nigatwindowsnotc-795738bb-4c2d-46ac-9305-570a950a712c";
    public const string DefaultApiKey = "AIzaSyAZPjzLYuOGY1gzyWs1JZ651t2-ENrB-Ow";

    private static readonly HttpClient SharedHttp = new()
    {
        Timeout = TimeSpan.FromSeconds(8)
    };

    private readonly ILicenseService _licenseService;
    private readonly string _projectId;
    private readonly string _databaseId;
    private readonly string _apiKey;

    public string LastSyncMessage { get; private set; } = string.Empty;

    public CloudSyncService(
        ILicenseService licenseService,
        string? projectId = null,
        string? databaseId = null,
        string? apiKey = null)
    {
        _licenseService = licenseService ?? throw new ArgumentNullException(nameof(licenseService));
        _projectId = string.IsNullOrWhiteSpace(projectId) ? DefaultProjectId : projectId;
        _databaseId = string.IsNullOrWhiteSpace(databaseId) ? DefaultDatabaseId : databaseId;
        _apiKey = string.IsNullOrWhiteSpace(apiKey) ? DefaultApiKey : apiKey;
    }

    public async Task<bool> SyncAsync(TrialStatus trialStatus, CancellationToken cancellationToken = default)
    {
        string deviceId = _licenseService.DeviceId;
        if (string.IsNullOrWhiteSpace(deviceId))
        {
            return false;
        }

        try
        {
            await UpsertDeviceHeartbeatAsync(deviceId, trialStatus, cancellationToken).ConfigureAwait(false);
            StoredCloudEntitlement? entitlement = await FetchSubscriptionAsync(deviceId, cancellationToken).ConfigureAwait(false);
            _licenseService.ApplyCloudEntitlement(entitlement);
            LastSyncMessage = entitlement is not null
                ? $"Synced ({entitlement.PlanTier} · {entitlement.Status})"
                : "Synced (Trial active)";
            return true;
        }
        catch (Exception ex)
        {
            LastSyncMessage = $"Offline ({ex.Message})";
            return false;
        }
    }

    private string BaseDocRoot =>
        $"projects/{_projectId}/databases/{_databaseId}/documents";

    private string DocUrl(string path) =>
        $"https://firestore.googleapis.com/v1/{BaseDocRoot}/{path}?key={_apiKey}";

    private string CommitUrl =>
        $"https://firestore.googleapis.com/v1/projects/{_projectId}/databases/{_databaseId}/documents:commit?key={_apiKey}";

    private async Task UpsertDeviceHeartbeatAsync(
        string deviceId,
        TrialStatus trialStatus,
        CancellationToken ct)
    {
        using HttpResponseMessage checkResp = await SharedHttp.GetAsync(DocUrl($"devices/{deviceId}"), ct).ConfigureAwait(false);
        bool exists = checkResp.StatusCode == HttpStatusCode.OK;

        string appVersion = Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "0.2.0";
        string osVersion = Environment.OSVersion.VersionString;
        if (osVersion.Length > 64) osVersion = osVersion[..64];
        string machineHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Environment.MachineName))).ToLowerInvariant()[..16];

        object commitPayload;
        if (!exists)
        {
            commitPayload = new
            {
                writes = new object[]
                {
                    new
                    {
                        update = new
                        {
                            name = $"{BaseDocRoot}/devices/{deviceId}",
                            fields = new
                            {
                                deviceId = new { stringValue = deviceId },
                                machineHash = new { stringValue = machineHash },
                                appVersion = new { stringValue = appVersion },
                                osVersion = new { stringValue = osVersion },
                                clockTamperFlag = new { booleanValue = trialStatus.IsClockTampered },
                                label = new { stringValue = Environment.MachineName }
                            }
                        },
                        updateTransforms = new object[]
                        {
                            new { fieldPath = "trialStartedAt", setToServerValue = "REQUEST_TIME" },
                            new { fieldPath = "lastSeenAt", setToServerValue = "REQUEST_TIME" }
                        },
                        currentDocument = new { exists = false }
                    }
                }
            };
        }
        else
        {
            commitPayload = new
            {
                writes = new object[]
                {
                    new
                    {
                        update = new
                        {
                            name = $"{BaseDocRoot}/devices/{deviceId}",
                            fields = new
                            {
                                appVersion = new { stringValue = appVersion },
                                osVersion = new { stringValue = osVersion },
                                clockTamperFlag = new { booleanValue = trialStatus.IsClockTampered },
                                label = new { stringValue = Environment.MachineName }
                            }
                        },
                        updateMask = new
                        {
                            fieldPaths = new[] { "appVersion", "osVersion", "clockTamperFlag", "label" }
                        },
                        updateTransforms = new object[]
                        {
                            new { fieldPath = "lastSeenAt", setToServerValue = "REQUEST_TIME" }
                        },
                        currentDocument = new { exists = true }
                    }
                }
            };
        }

        using var content = new StringContent(JsonSerializer.Serialize(commitPayload), Encoding.UTF8, "application/json");
        using HttpResponseMessage commitResp = await SharedHttp.PostAsync(CommitUrl, content, ct).ConfigureAwait(false);
        commitResp.EnsureSuccessStatusCode();
    }

    private async Task<StoredCloudEntitlement?> FetchSubscriptionAsync(string deviceId, CancellationToken ct)
    {
        using HttpResponseMessage resp = await SharedHttp.GetAsync(DocUrl($"subscriptions/{deviceId}"), ct).ConfigureAwait(false);
        if (resp.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        resp.EnsureSuccessStatusCode();
        string json = await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
        using JsonDocument doc = JsonDocument.Parse(json);
        if (!doc.RootElement.TryGetProperty("fields", out JsonElement fields))
        {
            return null;
        }

        string buyer = ReadStringField(fields, "buyerName") ?? "Subscriber";
        string planTier = ReadStringField(fields, "planTier") ?? "free";
        string status = ReadStringField(fields, "status") ?? "active";
        DateTime? expiresAt = ReadTimestampField(fields, "expiresAt");

        return new StoredCloudEntitlement(
            deviceId,
            buyer,
            planTier,
            status,
            expiresAt,
            DateTime.UtcNow);
    }

    private static string? ReadStringField(JsonElement fields, string name)
    {
        if (fields.TryGetProperty(name, out JsonElement prop) &&
            prop.TryGetProperty("stringValue", out JsonElement val))
        {
            return val.GetString();
        }
        return null;
    }

    private static DateTime? ReadTimestampField(JsonElement fields, string name)
    {
        if (fields.TryGetProperty(name, out JsonElement prop) &&
            prop.TryGetProperty("timestampValue", out JsonElement val))
        {
            string? str = val.GetString();
            if (!string.IsNullOrWhiteSpace(str) &&
                DateTime.TryParse(str, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal, out DateTime parsed))
            {
                return parsed;
            }
        }
        return null;
    }
}
