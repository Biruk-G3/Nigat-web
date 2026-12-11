using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;

namespace Nigat.Services;

/// <summary>
/// Exports all locally saved Nigat notes (UTF-8) so users never lose access to their data,
/// even if their 7-day trial has expired.
/// </summary>
public static class DataExportService
{
    public static string BuildDefaultExportFileName() =>
        $"Nigat-Data-Export-{DateTime.Now:yyyyMMdd-HHmm}.txt";

    public static string BuildExportDocument(NotesService notesService)
    {
        ArgumentNullException.ThrowIfNull(notesService);
        string noteText = Task.Run(() => notesService.LoadAsync()).GetAwaiter().GetResult().Content;

        var sb = new StringBuilder();
        sb.AppendLine("Nigat (ንጋት) — Exported Local Notes");
        sb.AppendLine($"Exported: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        sb.AppendLine(new string('=', 48));
        sb.AppendLine();
        sb.AppendLine(string.IsNullOrEmpty(noteText) ? "(No saved notes)" : noteText);
        return sb.ToString();
    }

    public static void ExportToFile(NotesService notesService, string targetPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(targetPath);

        string? dir = Path.GetDirectoryName(targetPath);
        if (!string.IsNullOrEmpty(dir))
        {
            Directory.CreateDirectory(dir);
        }

        string document = BuildExportDocument(notesService);
        string tempPath = targetPath + ".tmp";
        File.WriteAllText(tempPath, document, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
        File.Move(tempPath, targetPath, overwrite: true);
    }
}
