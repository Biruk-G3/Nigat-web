using System;
using System.IO;
using System.Text;
using Nigat.Services;
using Xunit;

namespace Nigat.Tests;

public sealed class DevToolsAndRemoteTests
{
    [Fact]
    public void DevTools_DecodesValidJwtAndFlagsExpiredToken()
    {
        string header = DevToolsService.EncodeBase64("{\"alg\":\"HS256\",\"typ\":\"JWT\"}", urlSafe: true);
        long pastExp = DateTimeOffset.UtcNow.AddHours(-2).ToUnixTimeSeconds();
        string payload = DevToolsService.EncodeBase64($"{{\"sub\":\"user-1\",\"exp\":{pastExp}}}", urlSafe: true);
        string jwt = $"{header}.{payload}.sig";

        JwtInspectResult res = DevToolsService.DecodeJwt(jwt);

        Assert.True(res.Success);
        Assert.Contains("HS256", res.HeaderJson);
        Assert.Contains("user-1", res.PayloadJson);
        Assert.StartsWith("Expired", res.ExpiryStatus);
    }

    [Fact]
    public void DevTools_FormatsAndMinifiesJson_AndReportsErrors()
    {
        var pretty = DevToolsService.FormatJson("{\"a\":1,\"b\":[true]}", minify: false);
        Assert.True(pretty.Success);
        Assert.Contains("\n", pretty.Output);

        var mini = DevToolsService.FormatJson(pretty.Output, minify: true);
        Assert.True(mini.Success);
        Assert.Equal("{\"a\":1,\"b\":[true]}", mini.Output);

        var invalid = DevToolsService.FormatJson("{bad json");
        Assert.False(invalid.Success);
        Assert.Contains("Invalid JSON", invalid.Message);
    }

    [Fact]
    public void DevTools_Base64UuidAndTimestamp_WorkDeterministically()
    {
        string encoded = DevToolsService.EncodeBase64("Nigat ንጋት");
        var decoded = DevToolsService.DecodeBase64(encoded);
        Assert.True(decoded.Success);
        Assert.Equal("Nigat ንጋት", decoded.Output);

        string[] uuids = DevToolsService.GenerateUuids(3, uppercase: true).Split('\n', StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(3, uuids.Length);
        Assert.All(uuids, id => Assert.True(Guid.TryParse(id.Trim(), out _)));

        string ts = DevToolsService.ConvertTimestamp("1700000000");
        Assert.Contains("Unix (s):   1700000000", ts);
        Assert.Contains("Ethiopian:", ts);
    }

    [Fact]
    public void QrMatrixGenerator_EncodesValidMatrixWithFinders()
    {
        bool[,] matrix = QrMatrixGenerator.Encode("http://192.168.1.42:48290/?t=abcdef123456");
        int size = matrix.GetLength(0);

        Assert.Equal(matrix.GetLength(1), size);
        Assert.True(size >= 21);
        Assert.Equal(0, (size - 17) % 4);

        // Top-left 7x7 finder corners and center must be dark, separator must be light
        Assert.True(matrix[0, 0]);
        Assert.True(matrix[3, 3]);
        Assert.False(matrix[7, 7]);
        Assert.True(matrix[size - 1, 0]);
        Assert.True(matrix[0, size - 1]);
        // Mandatory dark module next to bottom-left finder
        Assert.True(matrix[size - 8, 8]);
    }

    [Fact]
    public void MacroService_PersistsAndFiltersSafeRemoteMetadata()
    {
        string tempDir = Path.Combine(Path.GetTempPath(), $"nigat-macros-{Guid.NewGuid():N}");
        try
        {
            string file = Path.Combine(tempDir, "macros.json");
            var svc = new MacroService(file);
            int initialCount = svc.Macros.Count;
            Assert.True(initialCount >= 4);

            DevMacroItem added = svc.AddMacro("Run Vitest", "Test", "npm", "run test");
            Assert.Equal(initialCount + 1, svc.Macros.Count);
            Assert.Contains(svc.ToRemoteInfos(), r => r.Id == added.Id && r.Label == "Run Vitest");

            var reloaded = new MacroService(file);
            Assert.Equal(initialCount + 1, reloaded.Macros.Count);
            Assert.True(reloaded.RemoveMacro(added.Id));
            Assert.Equal(initialCount, reloaded.Macros.Count);
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }

    [Fact]
    public void PhoneRemoteServer_RotatesSixDigitPinAndPairingUrl()
    {
        using var server = new PhoneRemoteServer(
            () => new RemoteStateSnapshot("Song", "Artist", true, 65, false, "24:10", true, false, "Pro", []),
            _ => new RemoteStateSnapshot("Song", "Artist", true, 65, false, "24:10", true, false, "Pro", []));

        string firstPin = server.PairingPin;
        string firstToken = server.PairingToken;

        Assert.Equal(6, firstPin.Length);
        Assert.Contains(firstToken, server.PairingUrl);

        server.RotateCredentials();
        Assert.NotEqual(firstToken, server.PairingToken);
        Assert.Equal(6, server.PairingPin.Length);
    }
}
