using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;

namespace Nigat.Services;

public sealed record ClipboardEntry(
    string Id,
    string Text,
    bool IsLink,
    bool IsPinned,
    DateTime CapturedAtUtc)
{
    public string Preview => Text.Replace("\r", " ").Replace("\n", " ").Trim();
    public string TimeAgoLabel
    {
        get
        {
            TimeSpan diff = DateTime.UtcNow - CapturedAtUtc;
            if (diff.TotalSeconds < 60) return "just now";
            if (diff.TotalMinutes < 60) return $"{(int)diff.TotalMinutes}m ago";
            return $"{(int)diff.TotalHours}h ago";
        }
    }
}

/// <summary>
/// Captures clipboard text & URLs in memory, supports pinning, search, and safe STA clipboard copy-back.
/// </summary>
public sealed class ClipboardService
{
    private const int MaxEntries = 40;
    private readonly List<ClipboardEntry> _entries = [];
    private string _lastCapturedText = string.Empty;

    public event Action? Changed;

    public IReadOnlyList<ClipboardEntry> GetEntries(string searchQuery = "", string filter = "all")
    {
        IEnumerable<ClipboardEntry> query = _entries;
        if (string.Equals(filter, "links", StringComparison.OrdinalIgnoreCase))
        {
            query = query.Where(e => e.IsLink);
        }
        else if (string.Equals(filter, "text", StringComparison.OrdinalIgnoreCase))
        {
            query = query.Where(e => !e.IsLink);
        }

        if (!string.IsNullOrWhiteSpace(searchQuery))
        {
            string s = searchQuery.Trim();
            query = query.Where(e => e.Text.Contains(s, StringComparison.OrdinalIgnoreCase));
        }

        return query
            .OrderByDescending(e => e.IsPinned)
            .ThenByDescending(e => e.CapturedAtUtc)
            .ToList();
    }

    public void PollClipboardSta()
    {
        try
        {
            if (!Clipboard.ContainsText())
            {
                return;
            }

            string text = Clipboard.GetText();
            if (string.IsNullOrWhiteSpace(text) || string.Equals(text, _lastCapturedText, StringComparison.Ordinal))
            {
                return;
            }

            _lastCapturedText = text;
            AddOrPromote(text);
        }
        catch
        {
            // Clipboard may be temporarily locked by another Windows process.
        }
    }

    public void CopyEntry(string text)
    {
        try
        {
            _lastCapturedText = text;
            Clipboard.SetText(text);
            AddOrPromote(text);
        }
        catch
        {
        }
    }

    public void TogglePin(string id)
    {
        int idx = _entries.FindIndex(e => e.Id == id);
        if (idx >= 0)
        {
            _entries[idx] = _entries[idx] with { IsPinned = !_entries[idx].IsPinned };
            Changed?.Invoke();
        }
    }

    public void ClearUnpinned()
    {
        _entries.RemoveAll(e => !e.IsPinned);
        Changed?.Invoke();
    }

    private void AddOrPromote(string text)
    {
        int existing = _entries.FindIndex(e => string.Equals(e.Text, text, StringComparison.Ordinal));
        bool isPinned = false;
        if (existing >= 0)
        {
            isPinned = _entries[existing].IsPinned;
            _entries.RemoveAt(existing);
        }

        bool isLink = text.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                      text.StartsWith("https://", StringComparison.OrdinalIgnoreCase);

        _entries.Insert(0, new ClipboardEntry(Guid.NewGuid().ToString("N"), text, isLink, isPinned, DateTime.UtcNow));

        while (_entries.Count > MaxEntries)
        {
            int removeIdx = _entries.FindLastIndex(e => !e.IsPinned);
            if (removeIdx < 0) break;
            _entries.RemoveAt(removeIdx);
        }

        Changed?.Invoke();
    }
}
