using System;
using System.Collections.Generic;
using System.Text;

namespace Nigat.Services;

/// <summary>
/// Pure .NET dependency-free QR Code generator (Byte mode, ECC Level M, Versions 1-6).
/// Produces a boolean module matrix (true = dark module) ready for crisp vector rendering.
/// </summary>
public static class QrMatrixGenerator
{
    private static readonly int[] ExpTable = new int[256];
    private static readonly int[] LogTable = new int[256];

    // Version 1..6 capacities at ECC Level M:
    // (Version, DataCodewords, EccCodewordsPerBlock) — all Versions 1..6 use 1 EC block for Level M except V4(2), V5(2), V6(4).
    private readonly record struct QrSpec(int Version, int DataCodewords, int EcCodewordsPerBlock, int NumBlocks, int[] AlignCenters);

    private static readonly QrSpec[] Specs =
    [
        new(1, 16, 10, 1, []),
        new(2, 28, 16, 1, [6, 18]),
        new(3, 44, 26, 1, [6, 22]),
        new(4, 64, 18, 2, [6, 26]),
        new(5, 86, 24, 2, [6, 30]),
        new(6, 108, 16, 4, [6, 34])
    ];

    static QrMatrixGenerator()
    {
        int x = 1;
        for (int i = 0; i < 255; i++)
        {
            ExpTable[i] = x;
            LogTable[x] = i;
            x <<= 1;
            if ((x & 0x100) != 0)
            {
                x ^= 0x11D;
            }
        }
        for (int i = 255; i < 256; i++)
        {
            ExpTable[i] = ExpTable[i - 255];
        }
    }

    public static bool[,] Encode(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        byte[] utf8 = Encoding.UTF8.GetBytes(text);

        QrSpec? chosen = null;
        foreach (QrSpec spec in Specs)
        {
            // 4-bit mode (0100) + 8-bit count + payload bits + 4-bit terminator <= DataCodewords * 8
            int requiredBits = 4 + 8 + utf8.Length * 8;
            if (requiredBits <= spec.DataCodewords * 8)
            {
                chosen = spec;
                break;
            }
        }

        if (chosen is null)
        {
            throw new ArgumentException("QR payload exceeds Version 6 Level M capacity.", nameof(text));
        }

        QrSpec qr = chosen.Value;
        byte[] dataCodewords = BuildDataCodewords(utf8, qr.DataCodewords);
        byte[] finalStream = BuildInterleavedStream(dataCodewords, qr.NumBlocks, qr.EcCodewordsPerBlock);

        int size = qr.Version * 4 + 17;
        bool[,] matrix = new bool[size, size];
        bool[,] isFunction = new bool[size, size];

        DrawFunctionPatterns(matrix, isFunction, qr, size);
        DrawCodewords(matrix, isFunction, finalStream, size);

        // Apply Mask 0 ((r + c) % 2 == 0) or choose best of masks 0..7
        int bestMask = 0;
        int bestPenalty = int.MaxValue;
        bool[,] bestMatrix = matrix;

        for (int mask = 0; mask < 8; mask++)
        {
            bool[,] candidate = (bool[,])matrix.Clone();
            ApplyMask(candidate, isFunction, mask, size);
            DrawFormatBits(candidate, isFunction, mask, size);
            int penalty = ComputePenalty(candidate, size);
            if (penalty < bestPenalty)
            {
                bestPenalty = penalty;
                bestMask = mask;
                bestMatrix = candidate;
            }
        }

        _ = bestMask;
        return bestMatrix;
    }

    private static byte[] BuildDataCodewords(byte[] payload, int capacity)
    {
        var bits = new List<int>(capacity * 8);
        AppendBits(bits, 0b0100, 4); // Byte mode
        AppendBits(bits, payload.Length, 8);
        foreach (byte b in payload)
        {
            AppendBits(bits, b, 8);
        }

        int totalBits = capacity * 8;
        int terminator = Math.Min(4, totalBits - bits.Count);
        AppendBits(bits, 0, terminator);
        while (bits.Count % 8 != 0)
        {
            bits.Add(0);
        }

        var result = new List<byte>(capacity);
        for (int i = 0; i < bits.Count; i += 8)
        {
            byte val = 0;
            for (int j = 0; j < 8; j++)
            {
                val = (byte)((val << 1) | bits[i + j]);
            }
            result.Add(val);
        }

        bool alt = true;
        while (result.Count < capacity)
        {
            result.Add(alt ? (byte)0xEC : (byte)0x11);
            alt = !alt;
        }

        return result.ToArray();
    }

    private static void AppendBits(List<int> list, int val, int len)
    {
        for (int i = len - 1; i >= 0; i--)
        {
            list.Add((val >> i) & 1);
        }
    }

    private static byte[] BuildInterleavedStream(byte[] data, int numBlocks, int ecLen)
    {
        int baseLen = data.Length / numBlocks;
        int extra = data.Length % numBlocks;
        var dataBlocks = new byte[numBlocks][];
        var eccBlocks = new byte[numBlocks][];
        byte[] gen = ComputeGeneratorPoly(ecLen);

        int offset = 0;
        for (int b = 0; b < numBlocks; b++)
        {
            int len = baseLen + (b >= numBlocks - extra ? 1 : 0);
            byte[] block = new byte[len];
            Array.Copy(data, offset, block, 0, len);
            offset += len;
            dataBlocks[b] = block;
            eccBlocks[b] = ComputeReedSolomon(block, gen, ecLen);
        }

        var stream = new List<byte>(data.Length + numBlocks * ecLen);
        int maxDataLen = baseLen + (extra > 0 ? 1 : 0);
        for (int i = 0; i < maxDataLen; i++)
        {
            for (int b = 0; b < numBlocks; b++)
            {
                if (i < dataBlocks[b].Length)
                {
                    stream.Add(dataBlocks[b][i]);
                }
            }
        }
        for (int i = 0; i < ecLen; i++)
        {
            for (int b = 0; b < numBlocks; b++)
            {
                stream.Add(eccBlocks[b][i]);
            }
        }

        return stream.ToArray();
    }

    private static byte[] ComputeGeneratorPoly(int degree)
    {
        byte[] result = new byte[degree];
        result[degree - 1] = 1;
        int root = 1;
        for (int i = 0; i < degree; i++)
        {
            for (int j = 0; j < degree; j++)
            {
                result[j] = GfMul(result[j], root);
                if (j + 1 < degree)
                {
                    result[j] ^= result[j + 1];
                }
            }
            root = GfMul(root, 0x02);
        }
        return result;
    }

    private static byte[] ComputeReedSolomon(byte[] data, byte[] gen, int ecLen)
    {
        byte[] rem = new byte[ecLen];
        foreach (byte b in data)
        {
            byte factor = (byte)(b ^ rem[0]);
            Array.Copy(rem, 1, rem, 0, ecLen - 1);
            rem[ecLen - 1] = 0;
            for (int j = 0; j < ecLen; j++)
            {
                rem[j] ^= GfMul(gen[j], factor);
            }
        }
        return rem;
    }

    private static byte GfMul(int a, int b)
    {
        if (a == 0 || b == 0) return 0;
        return (byte)ExpTable[(LogTable[a] + LogTable[b]) % 255];
    }

    private static void DrawFunctionPatterns(bool[,] m, bool[,] fn, QrSpec qr, int size)
    {
        for (int i = 0; i < size; i++)
        {
            SetFn(m, fn, 6, i, i % 2 == 0);
            SetFn(m, fn, i, 6, i % 2 == 0);
        }

        DrawFinder(m, fn, 3, 3, size);
        DrawFinder(m, fn, size - 4, 3, size);
        DrawFinder(m, fn, 3, size - 4, size);

        foreach (int r in qr.AlignCenters)
        {
            foreach (int c in qr.AlignCenters)
            {
                if (!fn[r, c])
                {
                    DrawAlignment(m, fn, r, c);
                }
            }
        }

        // Reserve format info cells
        for (int i = 0; i <= 8; i++)
        {
            if (i != 6)
            {
                fn[8, i] = true;
                fn[i, 8] = true;
            }
        }
        for (int i = size - 8; i < size; i++)
        {
            fn[8, i] = true;
            fn[i, 8] = true;
        }
        SetFn(m, fn, size - 8, 8, true); // Dark module
    }

    private static void DrawFinder(bool[,] m, bool[,] fn, int cr, int cc, int size)
    {
        for (int dr = -4; dr <= 4; dr++)
        {
            for (int dc = -4; dc <= 4; dc++)
            {
                int r = cr + dr;
                int c = cc + dc;
                if (r < 0 || r >= size || c < 0 || c >= size) continue;
                int dist = Math.Max(Math.Abs(dr), Math.Abs(dc));
                bool dark = dist != 2 && dist != 4;
                SetFn(m, fn, r, c, dark);
            }
        }
    }

    private static void DrawAlignment(bool[,] m, bool[,] fn, int cr, int cc)
    {
        for (int dr = -2; dr <= 2; dr++)
        {
            for (int dc = -2; dc <= 2; dc++)
            {
                int dist = Math.Max(Math.Abs(dr), Math.Abs(dc));
                SetFn(m, fn, cr + dr, cc + dc, dist != 1);
            }
        }
    }

    private static void SetFn(bool[,] m, bool[,] fn, int r, int c, bool val)
    {
        m[r, c] = val;
        fn[r, c] = true;
    }

    private static void DrawCodewords(bool[,] m, bool[,] fn, byte[] data, int size)
    {
        int i = 0;
        int totalBits = data.Length * 8;
        for (int right = size - 1; right >= 1; right -= 2)
        {
            if (right == 6) right = 5;
            for (int vert = 0; vert < size; vert++)
            {
                for (int j = 0; j < 2; j++)
                {
                    int c = right - j;
                    bool upward = ((right + 1) & 2) == 0;
                    int r = upward ? size - 1 - vert : vert;
                    if (!fn[r, c] && i < totalBits)
                    {
                        bool bit = ((data[i >> 3] >> (7 - (i & 7))) & 1) != 0;
                        m[r, c] = bit;
                        i++;
                    }
                }
            }
        }
    }

    private static void ApplyMask(bool[,] m, bool[,] fn, int mask, int size)
    {
        for (int r = 0; r < size; r++)
        {
            for (int c = 0; c < size; c++)
            {
                if (fn[r, c]) continue;
                bool invert = mask switch
                {
                    0 => (r + c) % 2 == 0,
                    1 => r % 2 == 0,
                    2 => c % 3 == 0,
                    3 => (r + c) % 3 == 0,
                    4 => (r / 2 + c / 3) % 2 == 0,
                    5 => (r * c) % 2 + (r * c) % 3 == 0,
                    6 => ((r * c) % 2 + (r * c) % 3) % 2 == 0,
                    7 => ((r + c) % 2 + (r * c) % 3) % 2 == 0,
                    _ => false
                };
                if (invert) m[r, c] = !m[r, c];
            }
        }
    }

    private static void DrawFormatBits(bool[,] m, bool[,] fn, int mask, int size)
    {
        // ECC Level M indicator = 00
        int data = (0b00 << 3) | mask;
        int rem = data;
        for (int i = 0; i < 10; i++)
        {
            rem = (rem << 1) ^ (((rem >> 9) & 1) * 0x537);
        }
        int bits = ((data << 10) | rem) ^ 0x5412;

        for (int i = 0; i <= 5; i++) m[8, i] = ((bits >> i) & 1) != 0;
        m[8, 7] = ((bits >> 6) & 1) != 0;
        m[8, 8] = ((bits >> 7) & 1) != 0;
        m[7, 8] = ((bits >> 8) & 1) != 0;
        for (int i = 9; i < 15; i++) m[14 - i, 8] = ((bits >> i) & 1) != 0;

        for (int i = 0; i < 7; i++) m[size - 1 - i, 8] = ((bits >> i) & 1) != 0;
        for (int i = 7; i < 15; i++) m[8, size - 15 + i] = ((bits >> i) & 1) != 0;
        m[size - 8, 8] = true;
    }

    private static int ComputePenalty(bool[,] m, int size)
    {
        int result = 0;
        for (int r = 0; r < size; r++)
        {
            int run = 0;
            bool color = false;
            for (int c = 0; c < size; c++)
            {
                if (c == 0 || m[r, c] != color)
                {
                    if (run >= 5) result += run - 2;
                    color = m[r, c];
                    run = 1;
                }
                else run++;
            }
            if (run >= 5) result += run - 2;
        }
        for (int c = 0; c < size; c++)
        {
            int run = 0;
            bool color = false;
            for (int r = 0; r < size; r++)
            {
                if (r == 0 || m[r, c] != color)
                {
                    if (run >= 5) result += run - 2;
                    color = m[r, c];
                    run = 1;
                }
                else run++;
            }
            if (run >= 5) result += run - 2;
        }
        return result;
    }
}
