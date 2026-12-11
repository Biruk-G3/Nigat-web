using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Nigat.Services;

public sealed record LicensePayload(
    string LicenseId,
    string Buyer,
    string IssueDate,
    string Edition,
    string? ExpiresDate = null);

public enum LicenseValidationStatus
{
    Valid,
    Empty,
    InvalidFormat,
    InvalidChecksum,
    InvalidSignature,
    Expired,
    Revoked
}

public sealed record LicenseVerificationResult(
    LicenseValidationStatus Status,
    LicensePayload? Payload,
    string NormalizedKey);

/// <summary>
/// Compact offline-verifiable ECDSA P-256 license token codec.
/// Token binary layout: [1B version=0x01][2B LE payloadLen][UTF-8 JSON payload][64B IEEE-P1363 P-256 sig][2B LE CRC16-CCITT].
/// Encoded as grouped Base32: NIGAT-XXXX-XXXX-...
/// </summary>
public static class LicenseTokenCodec
{
    private const byte TokenVersion = 0x01;
    private const int SignatureBytes = 64; // P-256 IEEE P1363 (R || S)
    private const string Base32Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";

    private sealed class CompactPayloadDto
    {
        [JsonPropertyName("i")]
        public string Id { get; set; } = string.Empty;

        [JsonPropertyName("b")]
        public string Buyer { get; set; } = string.Empty;

        [JsonPropertyName("d")]
        public string Date { get; set; } = string.Empty;

        [JsonPropertyName("e")]
        public string Edition { get; set; } = "Pro";

        [JsonPropertyName("x")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? ExpiresDate { get; set; }
    }

    public static string SignToken(LicensePayload payload, ECDsa privateKey)
    {
        ArgumentNullException.ThrowIfNull(payload);
        ArgumentNullException.ThrowIfNull(privateKey);

        var dto = new CompactPayloadDto
        {
            Id = payload.LicenseId.Trim(),
            Buyer = payload.Buyer.Trim(),
            Date = payload.IssueDate.Trim(),
            Edition = string.IsNullOrWhiteSpace(payload.Edition) ? "Pro" : payload.Edition.Trim(),
            ExpiresDate = string.IsNullOrWhiteSpace(payload.ExpiresDate) ? null : payload.ExpiresDate.Trim()
        };

        byte[] payloadBytes = JsonSerializer.SerializeToUtf8Bytes(dto);
        if (payloadBytes.Length > ushort.MaxValue)
        {
            throw new ArgumentException("License payload exceeds maximum size.", nameof(payload));
        }

        byte[] signature = privateKey.SignData(
            payloadBytes,
            HashAlgorithmName.SHA256,
            DSASignatureFormat.IeeeP1363FixedFieldConcatenation);

        if (signature.Length != SignatureBytes)
        {
            throw new InvalidOperationException("Expected a 64-byte P-256 ECDSA signature.");
        }

        int bodyLength = 1 + 2 + payloadBytes.Length + SignatureBytes;
        byte[] full = new byte[bodyLength + 2];
        full[0] = TokenVersion;
        BinaryPrimitives.WriteUInt16LittleEndian(full.AsSpan(1, 2), (ushort)payloadBytes.Length);
        payloadBytes.CopyTo(full, 3);
        signature.CopyTo(full, 3 + payloadBytes.Length);

        ushort crc = ComputeCrc16(full.AsSpan(0, bodyLength));
        BinaryPrimitives.WriteUInt16LittleEndian(full.AsSpan(bodyLength, 2), crc);

        return FormatGroupedBase32(full);
    }

    public static LicenseVerificationResult VerifyToken(
        string? rawKey,
        string publicKeySpkiBase64,
        IReadOnlySet<string>? revokedIds = null,
        DateTime? utcNow = null)
    {
        if (string.IsNullOrWhiteSpace(rawKey))
        {
            return new LicenseVerificationResult(LicenseValidationStatus.Empty, null, string.Empty);
        }

        if (!TryNormalizeAndDecodeBase32(rawKey, out byte[] rawBytes, out string normalizedKey))
        {
            return new LicenseVerificationResult(LicenseValidationStatus.InvalidFormat, null, string.Empty);
        }

        // Minimum: 1B version + 2B len + 2B minimal JSON + 64B sig + 2B CRC16 = 71 bytes.
        if (rawBytes.Length < 1 + 2 + 2 + SignatureBytes + 2 || rawBytes[0] != TokenVersion)
        {
            return new LicenseVerificationResult(LicenseValidationStatus.InvalidFormat, null, normalizedKey);
        }

        int payloadLen = BinaryPrimitives.ReadUInt16LittleEndian(rawBytes.AsSpan(1, 2));
        int expectedLength = 1 + 2 + payloadLen + SignatureBytes + 2;
        if (payloadLen < 2 || rawBytes.Length != expectedLength)
        {
            return new LicenseVerificationResult(LicenseValidationStatus.InvalidFormat, null, normalizedKey);
        }

        int bodyLength = expectedLength - 2;
        ushort expectedCrc = BinaryPrimitives.ReadUInt16LittleEndian(rawBytes.AsSpan(bodyLength, 2));
        ushort actualCrc = ComputeCrc16(rawBytes.AsSpan(0, bodyLength));
        if (expectedCrc != actualCrc)
        {
            return new LicenseVerificationResult(LicenseValidationStatus.InvalidChecksum, null, normalizedKey);
        }

        ReadOnlySpan<byte> payloadSpan = rawBytes.AsSpan(3, payloadLen);
        ReadOnlySpan<byte> signatureSpan = rawBytes.AsSpan(3 + payloadLen, SignatureBytes);

        try
        {
            using var ecdsa = ECDsa.Create();
            ecdsa.ImportSubjectPublicKeyInfo(Convert.FromBase64String(publicKeySpkiBase64), out _);

            bool validSig = ecdsa.VerifyData(
                payloadSpan,
                signatureSpan,
                HashAlgorithmName.SHA256,
                DSASignatureFormat.IeeeP1363FixedFieldConcatenation);

            if (!validSig)
            {
                return new LicenseVerificationResult(LicenseValidationStatus.InvalidSignature, null, normalizedKey);
            }
        }
        catch
        {
            return new LicenseVerificationResult(LicenseValidationStatus.InvalidSignature, null, normalizedKey);
        }

        CompactPayloadDto? dto;
        try
        {
            dto = JsonSerializer.Deserialize<CompactPayloadDto>(payloadSpan);
        }
        catch
        {
            return new LicenseVerificationResult(LicenseValidationStatus.InvalidFormat, null, normalizedKey);
        }

        if (dto is null || string.IsNullOrWhiteSpace(dto.Id) || string.IsNullOrWhiteSpace(dto.Buyer))
        {
            return new LicenseVerificationResult(LicenseValidationStatus.InvalidFormat, null, normalizedKey);
        }

        var payload = new LicensePayload(dto.Id, dto.Buyer, dto.Date, dto.Edition, dto.ExpiresDate);
        if (revokedIds is not null && revokedIds.Contains(payload.LicenseId))
        {
            return new LicenseVerificationResult(LicenseValidationStatus.Revoked, payload, normalizedKey);
        }

        if (!string.IsNullOrWhiteSpace(payload.ExpiresDate) &&
            DateTime.TryParseExact(
                payload.ExpiresDate.Trim(),
                "yyyy-MM-dd",
                System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.AssumeUniversal | System.Globalization.DateTimeStyles.AdjustToUniversal,
                out DateTime expUtc))
        {
            DateTime checkDate = (utcNow ?? DateTime.UtcNow).ToUniversalTime().Date;
            if (checkDate > expUtc.Date)
            {
                return new LicenseVerificationResult(LicenseValidationStatus.Expired, payload, normalizedKey);
            }
        }

        return new LicenseVerificationResult(LicenseValidationStatus.Valid, payload, normalizedKey);
    }

    private static string FormatGroupedBase32(ReadOnlySpan<byte> data)
    {
        var sb = new StringBuilder((data.Length * 8 + 4) / 5);
        int buffer = 0;
        int bitsLeft = 0;

        foreach (byte b in data)
        {
            buffer = (buffer << 8) | b;
            bitsLeft += 8;
            while (bitsLeft >= 5)
            {
                bitsLeft -= 5;
                int index = (buffer >> bitsLeft) & 0x1F;
                sb.Append(Base32Alphabet[index]);
            }
        }

        if (bitsLeft > 0)
        {
            int index = (buffer << (5 - bitsLeft)) & 0x1F;
            sb.Append(Base32Alphabet[index]);
        }

        var grouped = new StringBuilder("NIGAT");
        for (int i = 0; i < sb.Length; i++)
        {
            if (i % 4 == 0)
            {
                grouped.Append('-');
            }
            grouped.Append(sb[i]);
        }

        return grouped.ToString();
    }

    private static bool TryNormalizeAndDecodeBase32(string raw, out byte[] bytes, out string normalizedKey)
    {
        bytes = [];
        normalizedKey = string.Empty;

        string cleaned = raw.Trim().ToUpperInvariant();
        if (cleaned.StartsWith("NIGAT-", StringComparison.Ordinal))
        {
            cleaned = cleaned[6..];
        }

        var chars = new StringBuilder(cleaned.Length);
        foreach (char c in cleaned)
        {
            if (c is '-' or ' ' or '\t' or '\r' or '\n')
            {
                continue;
            }
            if (Base32Alphabet.IndexOf(c) < 0)
            {
                return false;
            }
            chars.Append(c);
        }

        if (chars.Length == 0)
        {
            return false;
        }

        var grouped = new StringBuilder("NIGAT");
        for (int i = 0; i < chars.Length; i++)
        {
            if (i % 4 == 0) grouped.Append('-');
            grouped.Append(chars[i]);
        }
        normalizedKey = grouped.ToString();

        var output = new List<byte>((chars.Length * 5) / 8);
        int buffer = 0;
        int bitsLeft = 0;

        for (int i = 0; i < chars.Length; i++)
        {
            int val = Base32Alphabet.IndexOf(chars[i]);
            buffer = (buffer << 5) | val;
            bitsLeft += 5;
            if (bitsLeft >= 8)
            {
                bitsLeft -= 8;
                output.Add((byte)((buffer >> bitsLeft) & 0xFF));
            }
        }

        bytes = output.ToArray();
        return true;
    }

    private static ushort ComputeCrc16(ReadOnlySpan<byte> data)
    {
        ushort crc = 0xFFFF;
        foreach (byte b in data)
        {
            crc ^= (ushort)(b << 8);
            for (int i = 0; i < 8; i++)
            {
                crc = (crc & 0x8000) != 0
                    ? (ushort)((crc << 1) ^ 0x1021)
                    : (ushort)(crc << 1);
            }
        }
        return crc;
    }
}
