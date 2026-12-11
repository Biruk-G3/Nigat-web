using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Nigat.Services;

public sealed record DownloadFileItem(string Name, string FullPath, string Extension, string SizeLabel, DateTime ModifiedAt);

/// <summary>
/// Scans %USERPROFILE%\Downloads for recent files and launches or copies them on click.
/// </summary>
public static class DownloadsService
{
    public static List<DownloadFileItem> GetRecentDownloads(int maxCount = 24)
    {
        var items = new List<DownloadFileItem>();
        try
        {
            string downloadsDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                "Downloads");
            if (!Directory.Exists(downloadsDir))
            {
                return items;
            }

            foreach (FileInfo fi in new DirectoryInfo(downloadsDir)
                .EnumerateFiles("*", SearchOption.TopDirectoryOnly)
                .Where(f => (f.Attributes & FileAttributes.Hidden) == 0)
                .OrderByDescending(f => f.LastWriteTimeUtc)
                .Take(maxCount))
            {
                string ext = fi.Extension.TrimStart('.').ToUpperInvariant();
                if (string.IsNullOrEmpty(ext)) ext = "FILE";
                items.Add(new DownloadFileItem(fi.Name, fi.FullName, ext, FormatBytes(fi.Length), fi.LastWriteTime));
            }
        }
        catch
        {
        }
        return items;
    }

    public static void OpenFile(string fullPath)
    {
        try
        {
            Process.Start(new ProcessStartInfo(fullPath) { UseShellExecute = true });
        }
        catch
        {
        }
    }

    public static void OpenDownloadsFolder()
    {
        try
        {
            string downloadsDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                "Downloads");
            Process.Start(new ProcessStartInfo(downloadsDir) { UseShellExecute = true });
        }
        catch
        {
        }
    }

    private static string FormatBytes(long bytes)
    {
        if (bytes < 1024) return $"{bytes} B";
        if (bytes < 1024 * 1024) return $"{bytes / 1024.0:F0} KB";
        return $"{bytes / (1024.0 * 1024.0):F1} MB";
    }
}

public sealed record ShelfFileItem(string FileName, string FullPath, long SizeBytes)
{
    public string SizeLabel => SizeBytes < 1024 * 1024
        ? $"{Math.Max(1, SizeBytes / 1024)} KB"
        : $"{SizeBytes / (1024.0 * 1024.0):F1} MB";
}

/// <summary>
/// Stages temporary drag-and-drop files on the Nigat File Shelf.
/// </summary>
public sealed class ShelfService
{
    private readonly List<ShelfFileItem> _items = [];

    public IReadOnlyList<ShelfFileItem> Items => _items;
    public event Action? Changed;

    public void AddPaths(IEnumerable<string> paths)
    {
        bool added = false;
        foreach (string path in paths)
        {
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            {
                continue;
            }

            if (_items.Any(i => string.Equals(i.FullPath, path, StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            var fi = new FileInfo(path);
            _items.Add(new ShelfFileItem(fi.Name, fi.FullName, fi.Length));
            added = true;
        }

        if (added) Changed?.Invoke();
    }

    public void Remove(string fullPath)
    {
        if (_items.RemoveAll(i => string.Equals(i.FullPath, fullPath, StringComparison.OrdinalIgnoreCase)) > 0)
        {
            Changed?.Invoke();
        }
    }

    public void Clear()
    {
        if (_items.Count > 0)
        {
            _items.Clear();
            Changed?.Invoke();
        }
    }
}

/// <summary>
/// Converts and resizes local images using native WPF BitmapDecoder/BitmapEncoder codecs (PNG, JPEG, BMP, GIF).
/// </summary>
public static class ImageConverterService
{
    public static string ConvertImage(string sourcePath, string targetFormat, int qualityPercent, int maxWidthPx)
    {
        if (!File.Exists(sourcePath))
        {
            throw new FileNotFoundException("Source image not found.", sourcePath);
        }

        using FileStream input = File.OpenRead(sourcePath);
        BitmapDecoder decoder = BitmapDecoder.Create(input, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
        BitmapSource frame = decoder.Frames[0];

        if (maxWidthPx > 0 && frame.PixelWidth > maxWidthPx)
        {
            double scale = (double)maxWidthPx / frame.PixelWidth;
            frame = new TransformedBitmap(frame, new ScaleTransform(scale, scale));
        }

        string ext = targetFormat.ToUpperInvariant() switch
        {
            "JPEG" or "JPG" => ".jpg",
            "BMP" => ".bmp",
            "GIF" => ".gif",
            _ => ".png"
        };

        string dir = Path.GetDirectoryName(sourcePath) ?? Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
        string baseName = Path.GetFileNameWithoutExtension(sourcePath);
        string outputPath = Path.Combine(dir, $"{baseName}_converted{ext}");
        int counter = 1;
        while (File.Exists(outputPath))
        {
            outputPath = Path.Combine(dir, $"{baseName}_converted_{counter++}{ext}");
        }

        BitmapEncoder encoder = ext switch
        {
            ".jpg" => new JpegBitmapEncoder { QualityLevel = Math.Clamp(qualityPercent, 10, 100) },
            ".bmp" => new BmpBitmapEncoder(),
            ".gif" => new GifBitmapEncoder(),
            _ => new PngBitmapEncoder()
        };

        encoder.Frames.Add(BitmapFrame.Create(frame));
        using FileStream outStream = File.Create(outputPath);
        encoder.Save(outStream);
        return outputPath;
    }
}

public sealed record PickedColorInfo(byte R, byte G, byte B)
{
    public string Hex => $"#{R:X2}{G:X2}{B:X2}";
    public string Rgb => $"rgb({R}, {G}, {B})";
    public string Hsl
    {
        get
        {
            double r = R / 255.0, g = G / 255.0, b = B / 255.0;
            double max = Math.Max(r, Math.Max(g, b));
            double min = Math.Min(r, Math.Min(g, b));
            double l = (max + min) / 2.0;
            double h = 0.0, s = 0.0;
            if (Math.Abs(max - min) > 1e-6)
            {
                double d = max - min;
                s = l > 0.5 ? d / (2.0 - max - min) : d / (max + min);
                if (max == r) h = (g - b) / d + (g < b ? 6.0 : 0.0);
                else if (max == g) h = (b - r) / d + 2.0;
                else h = (r - g) / d + 4.0;
                h /= 6.0;
            }
            return $"hsl({(int)Math.Round(h * 360)}, {(int)Math.Round(s * 100)}%, {(int)Math.Round(l * 100)}%)";
        }
    }
}

/// <summary>
/// Samples the exact screen pixel color under the Windows cursor using GDI GetPixel.
/// </summary>
public static class ColorPickerService
{
    public static PickedColorInfo SampleUnderCursor()
    {
        if (!OperatingSystem.IsWindows())
        {
            return new PickedColorInfo(255, 176, 32);
        }

        if (!GetCursorPos(out POINT pt))
        {
            return new PickedColorInfo(255, 176, 32);
        }

        IntPtr hdc = GetDC(IntPtr.Zero);
        if (hdc == IntPtr.Zero)
        {
            return new PickedColorInfo(255, 176, 32);
        }

        try
        {
            uint pixel = GetPixel(hdc, pt.X, pt.Y);
            byte r = (byte)(pixel & 0xFF);
            byte g = (byte)((pixel >> 8) & 0xFF);
            byte b = (byte)((pixel >> 16) & 0xFF);
            return new PickedColorInfo(r, g, b);
        }
        finally
        {
            _ = ReleaseDC(IntPtr.Zero, hdc);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT
    {
        public int X;
        public int Y;
    }

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetCursorPos(out POINT lpPoint);

    [DllImport("user32.dll")]
    private static extern IntPtr GetDC(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

    [DllImport("gdi32.dll")]
    private static extern uint GetPixel(IntPtr hdc, int nXPos, int nYPos);
}
