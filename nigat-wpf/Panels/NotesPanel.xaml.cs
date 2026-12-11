using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Nigat.Localization;
using Nigat.Services;

namespace Nigat.Panels;

public partial class NotesPanel : UserControl, IPanel
{
    private readonly NotesService _notesService;
    private readonly WorkspaceDataService _workspaceData;
    private readonly DispatcherTimer _saveDebounceTimer;

    private string? _selectedNoteId;
    private bool _isLoadingEditor;
    private bool _hasPendingSave;
    private bool _privacyShieldActive;

    public string Id => "notes";
    public string TitleKey => "NavNotes";
    public Geometry IconGeometry { get; } = Geometry.Parse("M4 4h11l5 5v11a1 1 0 0 1-1 1H4a1 1 0 0 1-1-1V5a1 1 0 0 1 1-1zm10 0v5h5M7 13h10M7 17h6");
    public double ExpandedWidth => 660.0;
    public double ExpandedHeight => 370.0;
    public UIElement View => this;

    public NotesPanel(NotesService notesService, WorkspaceDataService? workspaceData = null)
    {
        _notesService = notesService;
        _workspaceData = workspaceData ?? new WorkspaceDataService();
        InitializeComponent();

        _saveDebounceTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(350)
        };
        _saveDebounceTimer.Tick += OnSaveDebounceTick;

        _ = LoadInitialAsync();
    }

    public void OnActivated()
    {
        RebuildNoteList();
        RefreshLocalization();
    }

    public void OnDeactivated()
    {
        if (_hasPendingSave)
        {
            _saveDebounceTimer.Stop();
            _ = FlushSaveAsync();
        }
    }

    public void RefreshLocalization()
    {
        var loc = LocalizationService.Instance;
        SaveStatusText.Text = _hasPendingSave ? loc.GetString("SavingLabel") : loc.GetString("SavedLabel");
        UpdateMetadata();
    }

    public void SetPrivacyShield(bool active)
    {
        _privacyShieldActive = active;
        NotesEditor.Visibility = active ? Visibility.Hidden : Visibility.Visible;
        NotesPlaceholderText.Text = active
            ? "Privacy Shield active — toggle shield icon in header to view notes."
            : LocalizationService.Instance.GetString("NotesPlaceholder");
        NotesPlaceholderText.Visibility = active || string.IsNullOrEmpty(NotesEditor.Text)
            ? Visibility.Visible
            : Visibility.Collapsed;
        RebuildNoteList();
    }

    public async Task FlushSaveAsync()
    {
        _hasPendingSave = false;
        string title = NoteTitleBox.Text ?? string.Empty;
        string body = NotesEditor.Text ?? string.Empty;

        if (!string.IsNullOrEmpty(_selectedNoteId))
        {
            _workspaceData.UpdateNote(_selectedNoteId, title, body);
        }

        string combined = string.Join(
            "\n\n---\n\n",
            _workspaceData.Notes
                .Where(n => !string.IsNullOrWhiteSpace(n.Body) || !string.IsNullOrWhiteSpace(n.Title))
                .Select(n => $"# {n.Title}\n{n.Body}"));
        await _notesService.SaveAtomicAsync(combined);

        await Dispatcher.InvokeAsync(() =>
        {
            SaveStatusText.Text = LocalizationService.Instance.GetString("SavedLabel");
            RebuildNoteList();
        });
    }

    private async Task LoadInitialAsync()
    {
        NotesDocument legacy = await _notesService.LoadAsync();
        await Dispatcher.InvokeAsync(() =>
        {
            if (_workspaceData.Notes.Count == 1 &&
                !string.IsNullOrWhiteSpace(legacy.Content) &&
                _workspaceData.Notes[0].Title == "Welcome to Nigat Notes")
            {
                _workspaceData.UpdateNote(_workspaceData.Notes[0].Id, _workspaceData.Notes[0].Title, legacy.Content);
            }

            NoteDocumentItem? first = _workspaceData.Notes.FirstOrDefault();
            if (first is not null)
            {
                SelectNote(first);
            }
            RebuildNoteList();
            RefreshLocalization();
        });
    }

    private void SelectNote(NoteDocumentItem note)
    {
        _selectedNoteId = note.Id;
        _isLoadingEditor = true;
        NoteTitleBox.Text = note.Title;
        NotesEditor.Text = note.Body;
        _isLoadingEditor = false;
        _hasPendingSave = false;
        UpdateMetadata();
        RebuildNoteList();
    }

    private void RebuildNoteList()
    {
        if (NotesListHost is null)
        {
            return;
        }

        NotesListHost.Children.Clear();
        string query = SearchBox?.Text?.Trim() ?? string.Empty;
        SearchPlaceholder.Visibility = string.IsNullOrEmpty(query) ? Visibility.Visible : Visibility.Collapsed;

        Brush gold = (Brush)Application.Current.FindResource("NigatAccentGoldBrush");
        Brush primary = (Brush)Application.Current.FindResource("NigatTextPrimaryBrush");
        Brush muted = (Brush)Application.Current.FindResource("NigatTextMutedBrush");

        IEnumerable<NoteDocumentItem> notes = _workspaceData.Notes;
        if (!string.IsNullOrEmpty(query))
        {
            notes = notes.Where(n =>
                n.Title.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                n.Body.Contains(query, StringComparison.OrdinalIgnoreCase));
        }

        foreach (NoteDocumentItem note in notes)
        {
            bool active = string.Equals(note.Id, _selectedNoteId, StringComparison.Ordinal);
            var btn = new Button
            {
                Style = (Style)Application.Current.FindResource("NigatNotchButtonStyle"),
                HorizontalContentAlignment = HorizontalAlignment.Left,
                Padding = new Thickness(8, 6, 8, 6),
                Margin = new Thickness(0, 0, 0, 4),
                BorderBrush = active ? gold : Brushes.Transparent,
                Background = active ? new SolidColorBrush(Color.FromArgb(24, 255, 176, 32)) : Brushes.Transparent
            };

            var stack = new StackPanel();
            stack.Children.Add(new TextBlock
            {
                Text = _privacyShieldActive
                    ? "•••• (Shielded)"
                    : (string.IsNullOrWhiteSpace(note.Title) ? "Untitled note" : note.Title),
                FontSize = 11,
                FontWeight = active ? FontWeights.SemiBold : FontWeights.Normal,
                Foreground = active ? gold : primary,
                TextTrimming = TextTrimming.CharacterEllipsis
            });
            stack.Children.Add(new TextBlock
            {
                Text = note.UpdatedAtUtc.ToLocalTime().ToString("MMM d, HH:mm"),
                FontSize = 9.5,
                Foreground = muted
            });
            btn.Content = stack;
            btn.Click += (_, _) => SelectNote(note);
            NotesListHost.Children.Add(btn);
        }
    }

    private void OnSearchChanged(object sender, TextChangedEventArgs e) => RebuildNoteList();

    private void OnNewNoteClick(object sender, RoutedEventArgs e)
    {
        if (_hasPendingSave)
        {
            _saveDebounceTimer.Stop();
            _ = FlushSaveAsync();
        }

        int num = _workspaceData.Notes.Count + 1;
        NoteDocumentItem created = _workspaceData.CreateNote($"Note {num}", string.Empty);
        SelectNote(created);

        // Immediately focus and select the note name so user can type a custom name right away
        NoteTitleBox.Focus();
        NoteTitleBox.SelectAll();
    }

    private void OnDeleteNoteClick(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrEmpty(_selectedNoteId))
        {
            return;
        }

        _workspaceData.DeleteNote(_selectedNoteId);
        NoteDocumentItem? next = _workspaceData.Notes.FirstOrDefault();
        if (next is not null)
        {
            SelectNote(next);
        }
        RebuildNoteList();
    }

    private void OnNoteTitleChanged(object sender, TextChangedEventArgs e)
    {
        UpdateMetadata();
        if (_isLoadingEditor || string.IsNullOrEmpty(_selectedNoteId))
        {
            return;
        }

        QueueSave();
    }

    private void OnNoteTitleKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            e.Handled = true;
            NotesEditor.Focus();
        }
    }

    private void OnNotesTextChanged(object sender, TextChangedEventArgs e)
    {
        UpdateMetadata();
        if (_isLoadingEditor || string.IsNullOrEmpty(_selectedNoteId))
        {
            return;
        }

        QueueSave();
    }

    private void QueueSave()
    {
        _hasPendingSave = true;
        SaveStatusText.Text = LocalizationService.Instance.GetString("SavingLabel");
        _saveDebounceTimer.Stop();
        _saveDebounceTimer.Start();
    }

    private async void OnSaveDebounceTick(object? sender, EventArgs e)
    {
        _saveDebounceTimer.Stop();
        await FlushSaveAsync();
    }

    private void UpdateMetadata()
    {
        string title = NoteTitleBox?.Text ?? string.Empty;
        if (NoteTitlePlaceholder is not null)
        {
            NoteTitlePlaceholder.Visibility = string.IsNullOrEmpty(title) ? Visibility.Visible : Visibility.Collapsed;
        }

        string text = NotesEditor.Text ?? string.Empty;
        NotesPlaceholderText.Visibility = string.IsNullOrEmpty(text) ? Visibility.Visible : Visibility.Collapsed;
        int words = string.IsNullOrWhiteSpace(text)
            ? 0
            : text.Split([' ', '\r', '\n', '\t'], StringSplitOptions.RemoveEmptyEntries).Length;
        CharCountText.Text = $"{words} words · {text.Length} chars · {_workspaceData.Notes.Count} notes";
    }

    private async void OnExportClick(object sender, RoutedEventArgs e)
    {
        if (_hasPendingSave)
        {
            _saveDebounceTimer.Stop();
            await FlushSaveAsync();
        }

        var dialog = new Microsoft.Win32.SaveFileDialog
        {
            FileName = DataExportService.BuildDefaultExportFileName(),
            Filter = "Text files (*.txt)|*.txt|All files (*.*)|*.*",
            InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory)
        };

        if (dialog.ShowDialog() == true)
        {
            DataExportService.ExportToFile(_notesService, dialog.FileName);
            SaveStatusText.Text = LocalizationService.Instance.Format(
                "ExportSuccessLabel",
                System.IO.Path.GetFileName(dialog.FileName));
        }
    }

    private void OnCopyClick(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrEmpty(NotesEditor.Text))
        {
            Clipboard.SetText(NotesEditor.Text);
        }
    }
}
