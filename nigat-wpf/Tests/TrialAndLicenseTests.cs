using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Nigat.Services;
using Xunit;

namespace Nigat.Tests;

public sealed class TrialAndLicenseTests
{
    private sealed class InMemoryTrialStore : ITrialStore
    {
        public TrialRecord? Record { get; set; }
        public int SaveCount { get; private set; }

        public TrialRecord? Load() => Record;

        public void Save(TrialRecord record)
        {
            Record = record;
            SaveCount++;
        }
    }

    private sealed class InMemoryLicenseStore : ILicenseStore
    {
        public StoredLicenseRecord? License { get; set; }
        public StoredCloudEntitlement? CloudEntitlement { get; set; }
        public HashSet<string> Revoked { get; } = new(StringComparer.OrdinalIgnoreCase);

        public StoredLicenseRecord? LoadLicense() => License;

        public void SaveLicense(StoredLicenseRecord record) => License = record;

        public void ClearLicense() => License = null;

        public StoredCloudEntitlement? LoadCloudEntitlement() => CloudEntitlement;

        public void SaveCloudEntitlement(StoredCloudEntitlement entitlement) => CloudEntitlement = entitlement;

        public void ClearCloudEntitlement() => CloudEntitlement = null;

        public IReadOnlySet<string> LoadRevokedIds() => Revoked;

        public void SaveRevokedIds(IEnumerable<string> revokedIds)
        {
            Revoked.Clear();
            foreach (string id in revokedIds)
            {
                Revoked.Add(id);
            }
        }
    }

    [Fact]
    public void Trial_FirstRun_InitializesBothStoresWithSevenDaysRemaining()
    {
        var storeA = new InMemoryTrialStore();
        var storeB = new InMemoryTrialStore();
        var service = new TrialService(storeA, storeB);
        var start = new DateTime(2026, 5, 1, 8, 0, 0, DateTimeKind.Utc);

        TrialStatus status = service.Evaluate(start);

        Assert.False(status.IsExpired);
        Assert.False(status.IsClockTampered);
        Assert.Equal(0, status.DaysUsed);
        Assert.Equal(7, status.DaysRemaining);
        Assert.False(status.ShouldShowGentleReminder);
        Assert.NotNull(storeA.Record);
        Assert.NotNull(storeB.Record);
        Assert.Equal(start, storeA.Record!.TrialStartUtc);
        Assert.Equal(start, storeB.Record!.TrialStartUtc);
    }

    [Fact]
    public void Trial_LastTwoDays_FlagsGentleReminder_AndDaySevenExpires()
    {
        var storeA = new InMemoryTrialStore();
        var storeB = new InMemoryTrialStore();
        var service = new TrialService(storeA, storeB);
        var day0 = new DateTime(2026, 5, 1, 8, 0, 0, DateTimeKind.Utc);

        service.Evaluate(day0);

        TrialStatus day3 = service.Evaluate(day0.AddDays(3));
        Assert.False(day3.IsExpired);
        Assert.Equal(4, day3.DaysRemaining);
        Assert.False(day3.ShouldShowGentleReminder);

        TrialStatus day5 = service.Evaluate(day0.AddDays(5));
        Assert.False(day5.IsExpired);
        Assert.Equal(2, day5.DaysRemaining);
        Assert.True(day5.ShouldShowGentleReminder);

        TrialStatus day7 = service.Evaluate(day0.AddDays(7));
        Assert.True(day7.IsExpired);
        Assert.Equal(0, day7.DaysRemaining);
        Assert.False(day7.ShouldShowGentleReminder);
    }

    [Fact]
    public void Trial_ClockRollbackBeyondTolerance_ExpiresImmediately()
    {
        var storeA = new InMemoryTrialStore();
        var storeB = new InMemoryTrialStore();
        var service = new TrialService(storeA, storeB);
        var day0 = new DateTime(2026, 5, 10, 8, 0, 0, DateTimeKind.Utc);

        service.Evaluate(day0);
        service.Evaluate(day0.AddDays(4));

        // 12 hours back is within 1-day tolerance (e.g., NTP correction) and must not fail.
        TrialStatus minorSkew = service.Evaluate(day0.AddDays(3.5));
        Assert.False(minorSkew.IsClockTampered);
        Assert.False(minorSkew.IsExpired);

        // Rolling system clock back 3 days before LatestSeenUtc triggers tamper expiry.
        TrialStatus tampered = service.Evaluate(day0.AddDays(1));
        Assert.True(tampered.IsClockTampered);
        Assert.True(tampered.IsExpired);
        Assert.Equal(0, tampered.DaysRemaining);
    }

    [Fact]
    public void Trial_DisagreeingOrMissingStore_HealsUsingEarliestStart()
    {
        var realStart = new DateTime(2026, 5, 1, 8, 0, 0, DateTimeKind.Utc);
        var storeA = new InMemoryTrialStore
        {
            Record = new TrialRecord(realStart.AddDays(6), realStart.AddDays(6), false)
        };
        var storeB = new InMemoryTrialStore
        {
            Record = new TrialRecord(realStart, realStart.AddDays(6), false)
        };
        var service = new TrialService(storeA, storeB);

        TrialStatus status = service.Evaluate(realStart.AddDays(7));

        Assert.True(status.IsExpired);
        Assert.Equal(realStart, status.TrialStartUtc);
        Assert.Equal(realStart, storeA.Record!.TrialStartUtc);
    }

    [Fact]
    public void License_SignVerify_RejectsTyposAndForgeries_AndUnlocksExpiredTrial()
    {
        using ECDsa issuerKey = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        string pubSpkiBase64 = Convert.ToBase64String(issuerKey.ExportSubjectPublicKeyInfo());

        using ECDsa attackerKey = ECDsa.Create(ECCurve.NamedCurves.nistP256);

        var payload = new LicensePayload("NIGAT-0042", "Abebe Bikila", "2026-05-15", "Pro");
        string validKey = LicenseTokenCodec.SignToken(payload, issuerKey);
        string forgedKey = LicenseTokenCodec.SignToken(payload, attackerKey);

        // Single-character typo flips checksum.
        char[] chars = validKey.ToCharArray();
        chars[^1] = chars[^1] == 'A' ? 'B' : 'A';
        string typoKey = new string(chars);

        var store = new InMemoryLicenseStore();
        var licenseService = new LicenseService(store, pubSpkiBase64, "TEST-MACHINE-ID");

        Assert.Equal(LicenseValidationStatus.InvalidChecksum, licenseService.Activate(typoKey).Status);
        Assert.Equal(LicenseValidationStatus.InvalidSignature, licenseService.Activate(forgedKey).Status);
        Assert.False(licenseService.IsLicensed);

        // Simulate expired trial first.
        var trialStart = new DateTime(2026, 5, 1, 8, 0, 0, DateTimeKind.Utc);
        var trialService = new TrialService(
            new InMemoryTrialStore { Record = new TrialRecord(trialStart, trialStart.AddDays(7), false) },
            new InMemoryTrialStore { Record = new TrialRecord(trialStart, trialStart.AddDays(7), false) });

        Assert.Equal(
            LicenseState.TrialExpired,
            licenseService.EvaluateOverallState(trialService, trialStart.AddDays(8), out _));

        // Activate genuine signed key -> unlocks immediately and persists via ILicenseStore.
        LicenseVerificationResult activated = licenseService.Activate(validKey);
        Assert.Equal(LicenseValidationStatus.Valid, activated.Status);
        Assert.Equal("Abebe Bikila", activated.Payload!.Buyer);
        Assert.True(licenseService.IsLicensed);
        Assert.Equal(
            LicenseState.Licensed,
            licenseService.EvaluateOverallState(trialService, trialStart.AddDays(8), out _));

        // Reloading from store preserves licensed state, unless key is revoked.
        var reloaded = new LicenseService(store, pubSpkiBase64, "TEST-MACHINE-ID");
        Assert.True(reloaded.IsLicensed);

        store.Revoked.Add("NIGAT-0042");
        var revokedCheck = new LicenseService(store, pubSpkiBase64, "TEST-MACHINE-ID");
        Assert.False(revokedCheck.IsLicensed);
        Assert.Equal(
            LicenseValidationStatus.Revoked,
            LicenseTokenCodec.VerifyToken(validKey, pubSpkiBase64, store.Revoked).Status);
    }

    [Fact]
    public void License_ExpiringKey_EnforcesExpiresDate()
    {
        using ECDsa issuerKey = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        string pubSpkiBase64 = Convert.ToBase64String(issuerKey.ExportSubjectPublicKeyInfo());

        var payload = new LicensePayload("NIGAT-EXP-1", "Miko", "2026-05-01", "Pro", "2026-05-31");
        string token = LicenseTokenCodec.SignToken(payload, issuerKey);

        LicenseVerificationResult beforeExpiry = LicenseTokenCodec.VerifyToken(
            token,
            pubSpkiBase64,
            utcNow: new DateTime(2026, 5, 31, 12, 0, 0, DateTimeKind.Utc));
        Assert.Equal(LicenseValidationStatus.Valid, beforeExpiry.Status);
        Assert.Equal("2026-05-31", beforeExpiry.Payload!.ExpiresDate);

        LicenseVerificationResult afterExpiry = LicenseTokenCodec.VerifyToken(
            token,
            pubSpkiBase64,
            utcNow: new DateTime(2026, 6, 1, 0, 0, 0, DateTimeKind.Utc));
        Assert.Equal(LicenseValidationStatus.Expired, afterExpiry.Status);
    }

    [Fact]
    public void CloudEntitlement_SupportsProActive_72hOfflineGrace_AndRevokeOverride()
    {
        var store = new InMemoryLicenseStore();
        var service = new LicenseService(store, machineIdentifier: "PC-TEST-99");
        var day0 = new DateTime(2026, 5, 1, 8, 0, 0, DateTimeKind.Utc);
        var expiredTrial = new TrialService(
            new InMemoryTrialStore { Record = new TrialRecord(day0, day0.AddDays(8), false) },
            new InMemoryTrialStore { Record = new TrialRecord(day0, day0.AddDays(8), false) });

        DateTime expires = day0.AddDays(30);
        service.ApplyCloudEntitlement(new StoredCloudEntitlement(
            service.DeviceId,
            "Dawit",
            "pro_monthly",
            "active",
            expires,
            expires.AddHours(-2)));

        Assert.Equal(LicenseState.Licensed, service.EvaluateOverallState(expiredTrial, expires.AddHours(-1), out _));
        Assert.Equal(LicenseState.Grace, service.EvaluateOverallState(expiredTrial, expires.AddHours(24), out _));
        Assert.Equal(LicenseState.TrialExpired, service.EvaluateOverallState(expiredTrial, expires.AddHours(80), out _));

        service.ApplyCloudEntitlement(new StoredCloudEntitlement(
            service.DeviceId,
            "Dawit",
            "free",
            "revoked",
            null,
            expires));
        Assert.Equal(LicenseState.TrialExpired, service.EvaluateOverallState(expiredTrial, day0.AddDays(1), out _));
    }

    [Fact]
    public void Freemium_OnlyClockCalendarAndLicenseRemainFree()
    {
        Assert.True(LicenseService.IsFreePanel("home"));
        Assert.True(LicenseService.IsFreePanel("calendar"));
        Assert.True(LicenseService.IsFreePanel("license"));
        Assert.False(LicenseService.IsFreePanel("remote"));
        Assert.False(LicenseService.IsFreePanel("ports"));
        Assert.False(LicenseService.IsFreePanel("devtools"));
        Assert.False(LicenseService.IsFreePanel("macros"));
        Assert.False(LicenseService.IsFreePanel("notes"));

        Assert.True(LicenseService.HasProAccess(LicenseState.Trial));
        Assert.True(LicenseService.HasProAccess(LicenseState.Licensed));
        Assert.True(LicenseService.HasProAccess(LicenseState.Grace));
        Assert.False(LicenseService.HasProAccess(LicenseState.TrialExpired));
    }

    [Fact]
    public async Task License_OfflineRevocationRefresh_IgnoresUnreachableOrNonHttpsUrlsCleanly()
    {
        using ECDsa issuerKey = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        string pubSpkiBase64 = Convert.ToBase64String(issuerKey.ExportSubjectPublicKeyInfo());
        var store = new InMemoryLicenseStore();
        var service = new LicenseService(store, pubSpkiBase64, "TEST-MACHINE");

        Assert.False(await service.RefreshRevocationListAsync("http://insecure.example/revoked.json"));
        Assert.False(await service.RefreshRevocationListAsync("https://127.0.0.1:1/revoked.json"));
    }

    [Fact]
    public async Task DataExport_WritesUtf8NotesDocumentCleanly()
    {
        string tempDir = Path.Combine(Path.GetTempPath(), $"nigat-export-test-{Guid.NewGuid():N}");
        try
        {
            string notesDir = Path.Combine(tempDir, "notes-store");
            string exportPath = Path.Combine(tempDir, "export.txt");

            var notesService = new NotesService(notesDir);
            await notesService.SaveAtomicAsync("ሰላም ንጋት — Sprint checklist");

            DataExportService.ExportToFile(notesService, exportPath);

            string exported = File.ReadAllText(exportPath);
            Assert.Contains("ሰላም ንጋት — Sprint checklist", exported);
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }
}
