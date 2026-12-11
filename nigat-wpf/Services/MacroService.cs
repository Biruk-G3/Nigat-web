using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.Json;

namespace Nigat.Services;

public sealed record DevMacroItem(
    string Id,
    string Label,
    string Category,
    string Command,
    string Arguments = "",
    string WorkingDirectory = "");

/// <summary>
/// Persists and runs one-click developer workspace & terminal macros locally,
/// and exposes macro metadata to PhoneRemoteServer without allowing arbitrary remote commands.
/// </summary>
public sealed class MacroService
{
    private readonly string _filePath;
    private readonly List<DevMacroItem> _macros = [];

    public IReadOnlyList<DevMacroItem> Macros => _macros;

    public event Action? Changed;

    public MacroService(string? filePath = null)
    {
        _filePath = string.IsNullOrWhiteSpace(filePath)
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Nigat", "macros.json")
            : filePath;
        Load();
    }

    public (bool Success, string Message) ExecuteById(string? id)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return (false, "Missing macro ID");
        }

        DevMacroItem? match = null;
        foreach (DevMacroItem item in _macros)
        {
            if (string.Equals(item.Id, id.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                match = item;
                break;
            }
        }

        if (match is null)
        {
            return (false, $"Macro '{id}' not found");
        }

        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = match.Command,
                Arguments = match.Arguments,
                UseShellExecute = true
            };
            if (!string.IsNullOrWhiteSpace(match.WorkingDirectory) && Directory.Exists(match.WorkingDirectory))
            {
                psi.WorkingDirectory = match.WorkingDirectory;
            }
            Process.Start(psi);
            return (true, $"Launched {match.Label}");
        }
        catch (Exception ex)
        {
            return (false, $"Failed {match.Label}: {ex.Message}");
        }
    }

    public DevMacroItem AddMacro(string label, string category, string command, string arguments = "", string workingDir = "")
    {
        var item = new DevMacroItem(
            $"mac-{Guid.NewGuid():N}"[..12],
            string.IsNullOrWhiteSpace(label) ? "Custom Macro" : label.Trim(),
            string.IsNullOrWhiteSpace(category) ? "Dev" : category.Trim(),
            command.Trim(),
            arguments.Trim(),
            workingDir.Trim());
        _macros.Add(item);
        Save();
        Changed?.Invoke();
        return item;
    }

    public bool RemoveMacro(string id)
    {
        int removed = _macros.RemoveAll(m => string.Equals(m.Id, id, StringComparison.OrdinalIgnoreCase));
        if (removed > 0)
        {
            Save();
            Changed?.Invoke();
            return true;
        }
        return false;
    }

    public IReadOnlyList<RemoteMacroInfo> ToRemoteInfos()
    {
        var list = new List<RemoteMacroInfo>(_macros.Count);
        foreach (DevMacroItem m in _macros)
        {
            list.Add(new RemoteMacroInfo(m.Id, m.Label, m.Category));
        }
        return list;
    }

    private void Load()
    {
        _macros.Clear();
        try
        {
            if (File.Exists(_filePath))
            {
                string json = File.ReadAllText(_filePath, Encoding.UTF8);
                List<DevMacroItem>? parsed = JsonSerializer.Deserialize<List<DevMacroItem>>(json);
                if (parsed is { Count: > 0 })
                {
                    _macros.AddRange(parsed);
                    return;
                }
            }
        }
        catch
        {
        }

        string userHome = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        _macros.AddRange([
            new DevMacroItem("mac-ps", "Open PowerShell", "Terminal", "powershell.exe", "-NoExit", userHome),
            new DevMacroItem("mac-code", "Launch VS Code", "IDE", "code", ".", userHome),
            new DevMacroItem("mac-3000", "Open :3000", "Browser", "http://localhost:3000", "", ""),
            new DevMacroItem("mac-5173", "Open :5173", "Browser", "http://localhost:5173", "", ""),
            new DevMacroItem("mac-dns", "Flush DNS Cache", "Network", "ipconfig.exe", "/flushdns", "")
        ]);
        Save();
    }

    private void Save()
    {
        try
        {
            string? dir = Path.GetDirectoryName(_filePath);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }
            string json = JsonSerializer.Serialize(_macros, new JsonSerializerOptions { WriteIndented = true });
            string tmp = _filePath + ".tmp";
            File.WriteAllText(tmp, json, new UTF8Encoding(false));
            File.Move(tmp, _filePath, overwrite: true);
        }
        catch
        {
        }
    }
}
