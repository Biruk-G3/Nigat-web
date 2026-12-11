using System;
using System.Globalization;
using System.Text;
using System.Text.Json;
using Nigat.Core;

namespace Nigat.Services;

public sealed record JwtInspectResult(
    bool Success,
    string HeaderJson,
    string PayloadJson,
    string ExpiryStatus,
    string ErrorMessage);

/// <summary>
/// Pure .NET offline developer micro-tools: JWT inspector, JSON formatter/minifier,
/// Base64 codec, UUID v4 generator, and Unix/UTC/Ethiopian timestamp converter.
/// </summary>
public static class DevToolsService
{
    private static readonly JsonSerializerOptions IndentedJson = new() { WriteIndented = true };

    public static JwtInspectResult DecodeJwt(string? token)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return new JwtInspectResult(false, string.Empty, string.Empty, string.Empty, "Paste a JWT token to inspect.");
        }

        string[] parts = token.Trim().Split('.');
        if (parts.Length < 2)
        {
            return new JwtInspectResult(false, string.Empty, string.Empty, string.Empty, "Expected header.payload[.signature] format.");
        }

        try
        {
            string headerRaw = Encoding.UTF8.GetString(DecodeBase64UrlBytes(parts[0]));
            string payloadRaw = Encoding.UTF8.GetString(DecodeBase64UrlBytes(parts[1]));

            using JsonDocument hDoc = JsonDocument.Parse(headerRaw);
            using JsonDocument pDoc = JsonDocument.Parse(payloadRaw);

            string prettyHeader = JsonSerializer.Serialize(hDoc.RootElement, IndentedJson);
            string prettyPayload = JsonSerializer.Serialize(pDoc.RootElement, IndentedJson);

            string expiryStatus = "No exp claim";
            if (pDoc.RootElement.TryGetProperty("exp", out JsonElement expEl) && expEl.TryGetInt64(out long expSec))
            {
                DateTimeOffset expDto = DateTimeOffset.FromUnixTimeSeconds(expSec);
                TimeSpan diff = expDto - DateTimeOffset.UtcNow;
                expiryStatus = diff.TotalSeconds >= 0
                    ? $"Valid · expires in {Math.Floor(diff.TotalHours)}h {diff.Minutes}m ({expDto:yyyy-MM-dd HH:mm} UTC)"
                    : $"Expired {Math.Abs(Math.Floor(diff.TotalHours))}h ago ({expDto:yyyy-MM-dd HH:mm} UTC)";
            }

            return new JwtInspectResult(true, prettyHeader, prettyPayload, expiryStatus, string.Empty);
        }
        catch (Exception ex)
        {
            return new JwtInspectResult(false, string.Empty, string.Empty, string.Empty, $"JWT decode error: {ex.Message}");
        }
    }

    public static (bool Success, string Output, string Message) FormatJson(string? raw, bool minify = false)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return (false, string.Empty, "Paste JSON to format or validate.");
        }

        try
        {
            using JsonDocument doc = JsonDocument.Parse(raw);
            string output = JsonSerializer.Serialize(doc.RootElement, new JsonSerializerOptions { WriteIndented = !minify });
            return (true, output, minify ? "Minified valid JSON" : "Formatted valid JSON");
        }
        catch (JsonException jex)
        {
            return (false, raw, $"Invalid JSON (line {jex.LineNumber}, pos {jex.BytePositionInLine}): {jex.Message}");
        }
    }

    public static string EncodeBase64(string? text, bool urlSafe = false)
    {
        if (string.IsNullOrEmpty(text)) return string.Empty;
        string b64 = Convert.ToBase64String(Encoding.UTF8.GetBytes(text));
        return urlSafe ? b64.Replace('+', '-').Replace('/', '_').TrimEnd('=') : b64;
    }

    public static (bool Success, string Output, string Error) DecodeBase64(string? encoded)
    {
        if (string.IsNullOrWhiteSpace(encoded))
        {
            return (false, string.Empty, "Enter Base64 text to decode.");
        }

        try
        {
            byte[] bytes = DecodeBase64UrlBytes(encoded.Trim());
            return (true, Encoding.UTF8.GetString(bytes), string.Empty);
        }
        catch (Exception ex)
        {
            return (false, string.Empty, $"Invalid Base64: {ex.Message}");
        }
    }

    public static string GenerateUuids(int count = 5, bool uppercase = false)
    {
        int n = Math.Clamp(count, 1, 20);
        var sb = new StringBuilder();
        for (int i = 0; i < n; i++)
        {
            string id = Guid.NewGuid().ToString("D");
            if (uppercase) id = id.ToUpperInvariant();
            if (i > 0) sb.AppendLine();
            sb.Append(id);
        }
        return sb.ToString();
    }

    public static string ConvertTimestamp(string? input)
    {
        DateTimeOffset dto;
        string trimmed = (input ?? string.Empty).Trim();

        if (string.IsNullOrEmpty(trimmed) || string.Equals(trimmed, "now", StringComparison.OrdinalIgnoreCase))
        {
            dto = DateTimeOffset.UtcNow;
        }
        else if (long.TryParse(trimmed, NumberStyles.Integer, CultureInfo.InvariantCulture, out long numeric))
        {
            dto = Math.Abs(numeric) > 99_999_999_999L
                ? DateTimeOffset.FromUnixTimeMilliseconds(numeric)
                : DateTimeOffset.FromUnixTimeSeconds(numeric);
        }
        else if (DateTimeOffset.TryParse(trimmed, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out DateTimeOffset parsed))
        {
            dto = parsed.ToUniversalTime();
        }
        else
        {
            return "Unrecognized input. Enter Unix seconds, milliseconds, ISO-8601 date, or 'now'.";
        }

        DateTime local = dto.LocalDateTime;
        EthiopianDate eth = EthiopianCalendarService.ToEthiopian(local);
        string ethName = EthiopianCalendarService.GetMonthName(eth.Month, amharic: false);
        string ethTime = EthiopianCalendarService.FormatTime(local, EthiopianTimeMode.EthiopianTime, amharic: false);

        return
            $"Unix (s):   {dto.ToUnixTimeSeconds()}\n" +
            $"Unix (ms):  {dto.ToUnixTimeMilliseconds()}\n" +
            $"UTC ISO:    {dto.UtcDateTime:yyyy-MM-ddTHH:mm:ssZ}\n" +
            $"Local:      {local:yyyy-MM-dd HH:mm:ss}\n" +
            $"Ethiopian:  {ethName} {eth.Day}, {eth.Year} E.C. · {ethTime}";
    }

    private static byte[] DecodeBase64UrlBytes(string s)
    {
        string normalized = s.Replace('-', '+').Replace('_', '/');
        switch (normalized.Length % 4)
        {
            case 2: normalized += "=="; break;
            case 3: normalized += "="; break;
        }
        return Convert.FromBase64String(normalized);
    }
}
