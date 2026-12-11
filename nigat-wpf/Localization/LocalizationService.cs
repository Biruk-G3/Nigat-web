using System;
using System.ComponentModel;
using System.Globalization;
using System.Resources;

namespace Nigat.Localization;

/// <summary>
/// Provides live runtime switching between English ("en") and Amharic ("am")
/// backed by compiled .resx satellite resources without restarting the app.
/// </summary>
public sealed class LocalizationService : INotifyPropertyChanged
{
    public static LocalizationService Instance { get; } = new();

    private readonly ResourceManager _resourceManager =
        new("Nigat.Localization.Strings", typeof(LocalizationService).Assembly);

    private CultureInfo _currentCulture = new("en");

    public event PropertyChangedEventHandler? PropertyChanged;

    private LocalizationService()
    {
    }

    public string CurrentLanguageCode => _currentCulture.TwoLetterISOLanguageName;

    public bool IsAmharic => string.Equals(CurrentLanguageCode, "am", StringComparison.OrdinalIgnoreCase);

    public string this[string key] => GetString(key);

    public string GetString(string key)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            return string.Empty;
        }

        return _resourceManager.GetString(key, _currentCulture) ?? key;
    }

    public string Format(string key, params object[] args)
    {
        string template = GetString(key);
        return string.Format(_currentCulture, template, args);
    }

    public void SetLanguage(string languageCode)
    {
        string normalized = string.Equals(languageCode, "am", StringComparison.OrdinalIgnoreCase) ? "am" : "en";
        if (string.Equals(CurrentLanguageCode, normalized, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        _currentCulture = new CultureInfo(normalized);
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Item[]"));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CurrentLanguageCode)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsAmharic)));
    }

    public void ToggleLanguage() => SetLanguage(IsAmharic ? "en" : "am");
}
