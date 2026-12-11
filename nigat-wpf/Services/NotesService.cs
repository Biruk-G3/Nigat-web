using System;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Nigat.Services;

public sealed record NotesDocument(string Content, DateTime UpdatedAtUtc);

/// <summary>
/// Persists quick plain-text notes locally in %APPDATA%\Nigat\notes.json as UTF-8.
/// Uses atomic write-temp-then-replace so sudden power cuts never corrupt saved notes.
/// </summary>
public sealed class NotesService
{
    private readonly string _notesFilePath;
    private readonly SemaphoreSlim _ioGate = new(1, 1);

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    public NotesService()
        : this(GetDefaultStorageDirectory())
    {
    }

    public NotesService(string storageDirectory)
    {
        Directory.CreateDirectory(storageDirectory);
        _notesFilePath = Path.Combine(storageDirectory, "notes.json");
    }

    public string StoragePath => _notesFilePath;

    public static string GetDefaultStorageDirectory()
    {
        string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        return Path.Combine(appData, "Nigat");
    }

    public async Task<NotesDocument> LoadAsync(CancellationToken cancellationToken = default)
    {
        await _ioGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (!File.Exists(_notesFilePath))
            {
                return new NotesDocument(string.Empty, DateTime.UtcNow);
            }

            string json = await File.ReadAllTextAsync(_notesFilePath, Encoding.UTF8, cancellationToken).ConfigureAwait(false);
            NotesDocument? doc = JsonSerializer.Deserialize<NotesDocument>(json, JsonOptions);
            return doc ?? new NotesDocument(string.Empty, DateTime.UtcNow);
        }
        catch
        {
            return new NotesDocument(string.Empty, DateTime.UtcNow);
        }
        finally
        {
            _ioGate.Release();
        }
    }

    /// <summary>
    /// Writes to a temporary file, flushes buffers to disk, and atomically replaces notes.json.
    /// </summary>
    public async Task SaveAtomicAsync(string content, CancellationToken cancellationToken = default)
    {
        string normalized = content ?? string.Empty;
        var doc = new NotesDocument(normalized, DateTime.UtcNow);
        string json = JsonSerializer.Serialize(doc, JsonOptions);
        string tempPath = _notesFilePath + ".tmp";

        await _ioGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            string? directory = Path.GetDirectoryName(_notesFilePath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            byte[] utf8Bytes = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false).GetBytes(json);
            await using (var fs = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None, 4096, useAsync: true))
            {
                await fs.WriteAsync(utf8Bytes, cancellationToken).ConfigureAwait(false);
                await fs.FlushAsync(cancellationToken).ConfigureAwait(false);
                fs.Flush(flushToDisk: true);
            }

            File.Move(tempPath, _notesFilePath, overwrite: true);
        }
        finally
        {
            _ioGate.Release();
        }
    }
}
