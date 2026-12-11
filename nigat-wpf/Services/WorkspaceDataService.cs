using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;

namespace Nigat.Services;

public sealed record ReminderItem(string Id, string Title, DateTime DueAtUtc, bool IsCompleted);
public sealed record QuickLinkItem(string Id, string Title, string Url);
public sealed record TextSnippetItem(string Id, string Trigger, string Content);
public sealed record NoteDocumentItem(string Id, string Title, string Body, DateTime UpdatedAtUtc);

public sealed class NotchBannerMessage
{
    public string Text { get; set; } = "SHIP WITH PURPOSE";
    public string Style { get; set; } = "Scroll";
    public string AccentHex { get; set; } = "#FFB020";
    public string Speed { get; set; } = "Normal";
    public bool ShowOnNotch { get; set; }
}

/// <summary>
/// Stores local user workspace productivity data (Reminders, Quick Links, Snippets,
/// Scratchpad text, Multi-Note library, and Notch Marquee Message) atomically in %APPDATA%\Nigat\workspace.json.
/// </summary>
public sealed class WorkspaceDataService
{
    private sealed class WorkspaceState
    {
        public List<ReminderItem> Reminders { get; set; } = [];
        public List<QuickLinkItem> Links { get; set; } = [];
        public List<TextSnippetItem> Snippets { get; set; } = [];
        public List<NoteDocumentItem> Notes { get; set; } = [];
        public string ScratchpadText { get; set; } = string.Empty;
        public NotchBannerMessage Message { get; set; } = new();
    }

    private readonly string _filePath;
    private readonly JsonSerializerOptions _jsonOptions = new() { WriteIndented = true };
    private WorkspaceState _state = new();

    public event Action? Changed;

    public IReadOnlyList<ReminderItem> Reminders => _state.Reminders;
    public IReadOnlyList<QuickLinkItem> Links => _state.Links;
    public IReadOnlyList<TextSnippetItem> Snippets => _state.Snippets;
    public IReadOnlyList<NoteDocumentItem> Notes => _state.Notes;
    public string ScratchpadText => _state.ScratchpadText;
    public NotchBannerMessage Message => _state.Message;

    public WorkspaceDataService(string? filePath = null)
    {
        _filePath = filePath ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "Nigat",
            "workspace.json");
        Load();
    }

    public void AddReminder(string title, int minutesFromNow)
    {
        if (string.IsNullOrWhiteSpace(title)) return;
        _state.Reminders.Insert(0, new ReminderItem(
            Guid.NewGuid().ToString("N"),
            title.Trim(),
            DateTime.UtcNow.AddMinutes(Math.Max(1, minutesFromNow)),
            false));
        SaveAtomic();
        Changed?.Invoke();
    }

    public void ToggleReminderComplete(string id)
    {
        int idx = _state.Reminders.FindIndex(r => r.Id == id);
        if (idx >= 0)
        {
            _state.Reminders[idx] = _state.Reminders[idx] with { IsCompleted = !_state.Reminders[idx].IsCompleted };
            SaveAtomic();
            Changed?.Invoke();
        }
    }

    public void RemoveReminder(string id)
    {
        if (_state.Reminders.RemoveAll(r => r.Id == id) > 0)
        {
            SaveAtomic();
            Changed?.Invoke();
        }
    }

    public ReminderItem? PopDueReminder(DateTime utcNow)
    {
        int idx = _state.Reminders.FindIndex(r => !r.IsCompleted && r.DueAtUtc <= utcNow);
        if (idx < 0) return null;
        ReminderItem item = _state.Reminders[idx];
        _state.Reminders[idx] = item with { IsCompleted = true };
        SaveAtomic();
        Changed?.Invoke();
        return item;
    }

    public void AddQuickLink(string title, string url)
    {
        if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(url)) return;
        string normalized = url.Trim();
        if (!normalized.StartsWith("http://", StringComparison.OrdinalIgnoreCase) &&
            !normalized.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            normalized = "https://" + normalized;
        }
        _state.Links.Add(new QuickLinkItem(Guid.NewGuid().ToString("N"), title.Trim(), normalized));
        SaveAtomic();
        Changed?.Invoke();
    }

    public void RemoveQuickLink(string id)
    {
        if (_state.Links.RemoveAll(l => l.Id == id) > 0)
        {
            SaveAtomic();
            Changed?.Invoke();
        }
    }

    public void SaveSnippet(string trigger, string content)
    {
        if (string.IsNullOrWhiteSpace(trigger) || string.IsNullOrWhiteSpace(content)) return;
        string t = trigger.Trim();
        _state.Snippets.RemoveAll(s => string.Equals(s.Trigger, t, StringComparison.OrdinalIgnoreCase));
        _state.Snippets.Insert(0, new TextSnippetItem(Guid.NewGuid().ToString("N"), t, content));
        SaveAtomic();
        Changed?.Invoke();
    }

    public void RemoveSnippet(string id)
    {
        if (_state.Snippets.RemoveAll(s => s.Id == id) > 0)
        {
            SaveAtomic();
            Changed?.Invoke();
        }
    }

    public NoteDocumentItem CreateNote(string title = "New note", string body = "")
    {
        var item = new NoteDocumentItem(Guid.NewGuid().ToString("N"), title, body, DateTime.UtcNow);
        _state.Notes.Insert(0, item);
        SaveAtomic();
        Changed?.Invoke();
        return item;
    }

    public void UpdateNote(string id, string body)
    {
        int idx = _state.Notes.FindIndex(n => n.Id == id);
        if (idx < 0) return;

        UpdateNote(id, _state.Notes[idx].Title, body);
    }

    public void UpdateNote(string id, string title, string body)
    {
        int idx = _state.Notes.FindIndex(n => n.Id == id);
        if (idx < 0) return;

        string cleanTitle = title?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(cleanTitle))
        {
            cleanTitle = "Untitled note";
        }

        _state.Notes[idx] = _state.Notes[idx] with
        {
            Title = cleanTitle,
            Body = body ?? string.Empty,
            UpdatedAtUtc = DateTime.UtcNow
        };
        SaveAtomic();
    }

    public void DeleteNote(string id)
    {
        if (_state.Notes.RemoveAll(n => n.Id == id) > 0)
        {
            if (_state.Notes.Count == 0)
            {
                _state.Notes.Add(new NoteDocumentItem(Guid.NewGuid().ToString("N"), "Quick note", string.Empty, DateTime.UtcNow));
            }
            SaveAtomic();
            Changed?.Invoke();
        }
    }

    public void SetScratchpadText(string text)
    {
        _state.ScratchpadText = text ?? string.Empty;
        SaveAtomic();
    }

    public void UpdateMessage(string text, string style, string accentHex, string speed, bool showOnNotch)
    {
        _state.Message.Text = text ?? string.Empty;
        _state.Message.Style = style;
        _state.Message.AccentHex = accentHex;
        _state.Message.Speed = speed;
        _state.Message.ShowOnNotch = showOnNotch;
        SaveAtomic();
        Changed?.Invoke();
    }

    private void Load()
    {
        try
        {
            if (File.Exists(_filePath))
            {
                string json = File.ReadAllText(_filePath, Encoding.UTF8);
                WorkspaceState? loaded = JsonSerializer.Deserialize<WorkspaceState>(json, _jsonOptions);
                if (loaded is not null)
                {
                    _state = loaded;
                }
            }
        }
        catch
        {
        }

        if (_state.Links.Count == 0)
        {
            _state.Links.AddRange([
                new("git", "GitHub", "https://github.com"),
                new("gmail", "Gmail", "https://mail.google.com"),
                new("yt", "YouTube", "https://youtube.com"),
                new("x", "X", "https://x.com"),
                new("hn", "Hacker News", "https://news.ycombinator.com"),
            ]);
        }

        if (_state.Notes.Count == 0)
        {
            _state.Notes.Add(new NoteDocumentItem(
                Guid.NewGuid().ToString("N"),
                "Welcome to Nigat Notes",
                "Welcome to Nigat Notes\nType in English or አማርኛ — everything saves locally.",
                DateTime.UtcNow));
        }
    }

    private void SaveAtomic()
    {
        try
        {
            string? dir = Path.GetDirectoryName(_filePath);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }
            string tmp = _filePath + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(_state, _jsonOptions), new UTF8Encoding(false));
            File.Move(tmp, _filePath, overwrite: true);
        }
        catch
        {
        }
    }
}
