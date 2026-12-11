using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace Nigat.Services;

public sealed record HourlyWeatherPoint(string HourLabel, int TempC, string ConditionIcon);
public sealed record DailyWeatherPoint(string DayLabel, int MinC, int MaxC, string ConditionIcon);

public sealed record WeatherSnapshot(
    string CityName,
    int CurrentTempC,
    int FeelsLikeC,
    int HumidityPercent,
    int WindKmh,
    string ConditionText,
    string ConditionIcon,
    int TodayLowC,
    int TodayHighC,
    List<HourlyWeatherPoint> Hourly,
    List<DailyWeatherPoint> Daily,
    bool IsOfflineFallback);

/// <summary>
/// Fetches live weather forecasts using the free Open-Meteo API (no API key required)
/// with local disk caching in %APPDATA%\Nigat\weather.json. Defaults to Addis Ababa.
/// </summary>
public sealed class WeatherService
{
    private static readonly HttpClient SharedHttp = new() { Timeout = TimeSpan.FromSeconds(8) };

    private sealed class CachedLocation
    {
        public string City { get; set; } = "Addis Ababa, Ethiopia";
        public double Latitude { get; set; } = 9.03;
        public double Longitude { get; set; } = 38.74;
    }

    private readonly string _cachePath;
    private CachedLocation _location = new();

    public WeatherSnapshot Current { get; private set; }

    public WeatherService(string? cachePath = null)
    {
        _cachePath = cachePath ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "Nigat",
            "weather.json");

        Current = CreatePlaceholder("Addis Ababa, Ethiopia", isOffline: true);
        TryLoadCache();
    }

    public async Task<WeatherSnapshot> RefreshAsync(string? cityQuery = null)
    {
        try
        {
            if (!string.IsNullOrWhiteSpace(cityQuery))
            {
                string encoded = Uri.EscapeDataString(cityQuery.Trim());
                string geoUrl = $"https://geocoding-api.open-meteo.com/v1/search?name={encoded}&count=1&language=en&format=json";
                string geoJson = await SharedHttp.GetStringAsync(geoUrl).ConfigureAwait(false);
                using var geoDoc = JsonDocument.Parse(geoJson);
                if (geoDoc.RootElement.TryGetProperty("results", out JsonElement results) &&
                    results.GetArrayLength() > 0)
                {
                    JsonElement first = results[0];
                    string name = first.GetProperty("name").GetString() ?? cityQuery.Trim();
                    string country = first.TryGetProperty("country", out JsonElement cEl) ? cEl.GetString() ?? string.Empty : string.Empty;
                    _location = new CachedLocation
                    {
                        City = string.IsNullOrWhiteSpace(country) ? name : $"{name}, {country}",
                        Latitude = first.GetProperty("latitude").GetDouble(),
                        Longitude = first.GetProperty("longitude").GetDouble()
                    };
                }
            }

            string url = string.Format(
                System.Globalization.CultureInfo.InvariantCulture,
                "https://api.open-meteo.com/v1/forecast?latitude={0:F4}&longitude={1:F4}&current=temperature_2m,relative_humidity_2m,apparent_temperature,weather_code,wind_speed_10m&hourly=temperature_2m,weather_code&daily=weather_code,temperature_2m_max,temperature_2m_min&timezone=auto&forecast_days=7",
                _location.Latitude,
                _location.Longitude);

            string json = await SharedHttp.GetStringAsync(url).ConfigureAwait(false);
            WeatherSnapshot parsed = ParseForecast(_location.City, json);
            Current = parsed;
            SaveCache();
            return parsed;
        }
        catch
        {
            return Current with { IsOfflineFallback = true };
        }
    }

    private static WeatherSnapshot ParseForecast(string city, string json)
    {
        using var doc = JsonDocument.Parse(json);
        JsonElement root = doc.RootElement;
        JsonElement cur = root.GetProperty("current");

        int temp = (int)Math.Round(cur.GetProperty("temperature_2m").GetDouble());
        int feels = (int)Math.Round(cur.GetProperty("apparent_temperature").GetDouble());
        int humidity = (int)Math.Round(cur.GetProperty("relative_humidity_2m").GetDouble());
        int wind = (int)Math.Round(cur.GetProperty("wind_speed_10m").GetDouble());
        int code = cur.GetProperty("weather_code").GetInt32();
        (string condText, string condIcon) = DescribeWmoCode(code);

        var hourlyList = new List<HourlyWeatherPoint>();
        if (root.TryGetProperty("hourly", out JsonElement hourlyEl))
        {
            JsonElement hTimes = hourlyEl.GetProperty("time");
            JsonElement hTemps = hourlyEl.GetProperty("temperature_2m");
            JsonElement hCodes = hourlyEl.GetProperty("weather_code");
            int currentHourIndex = Math.Min(DateTime.Now.Hour, Math.Max(0, hTimes.GetArrayLength() - 1));

            for (int i = currentHourIndex; i < Math.Min(hTimes.GetArrayLength(), currentHourIndex + 7); i++)
            {
                string rawIso = hTimes[i].GetString() ?? string.Empty;
                string label = i == currentHourIndex
                    ? "Now"
                    : (rawIso.Length >= 13 ? rawIso.Substring(11, 2) + ":00" : "--");
                int hTemp = (int)Math.Round(hTemps[i].GetDouble());
                (_, string icon) = DescribeWmoCode(hCodes[i].GetInt32());
                hourlyList.Add(new HourlyWeatherPoint(label, hTemp, icon));
            }
        }

        var dailyList = new List<DailyWeatherPoint>();
        int todayLow = temp - 4;
        int todayHigh = temp + 4;
        if (root.TryGetProperty("daily", out JsonElement dailyEl))
        {
            JsonElement dTimes = dailyEl.GetProperty("time");
            JsonElement dMin = dailyEl.GetProperty("temperature_2m_min");
            JsonElement dMax = dailyEl.GetProperty("temperature_2m_max");
            JsonElement dCodes = dailyEl.GetProperty("weather_code");

            for (int i = 0; i < Math.Min(5, dTimes.GetArrayLength()); i++)
            {
                int minC = (int)Math.Round(dMin[i].GetDouble());
                int maxC = (int)Math.Round(dMax[i].GetDouble());
                if (i == 0)
                {
                    todayLow = minC;
                    todayHigh = maxC;
                }

                string dateStr = dTimes[i].GetString() ?? string.Empty;
                string dayLabel = i == 0
                    ? "Today"
                    : DateTime.TryParse(dateStr, out DateTime dt) ? dt.ToString("ddd") : dateStr;
                (_, string icon) = DescribeWmoCode(dCodes[i].GetInt32());
                dailyList.Add(new DailyWeatherPoint(dayLabel, minC, maxC, icon));
            }
        }

        return new WeatherSnapshot(
            city, temp, feels, humidity, wind, condText, condIcon, todayLow, todayHigh,
            hourlyList, dailyList, IsOfflineFallback: false);
    }

    private static (string Text, string Icon) DescribeWmoCode(int code) => code switch
    {
        0 => ("Clear sky", "☀"),
        1 or 2 => ("Partly cloudy", "⛅"),
        3 => ("Overcast", "☁"),
        45 or 48 => ("Fog", "🌫"),
        51 or 53 or 55 or 61 or 63 or 65 => ("Rain", "🌧"),
        80 or 81 or 82 => ("Showers", "🌦"),
        95 or 96 or 99 => ("Thunderstorm", "⛈"),
        _ => ("Mild", "🌤")
    };

    private static WeatherSnapshot CreatePlaceholder(string city, bool isOffline) =>
        new(
            city, 19, 18, 54, 11, "Partly cloudy", "⛅", 12, 23,
            [
                new("Now", 19, "⛅"),
                new("+1h", 20, "☀"),
                new("+2h", 21, "☀"),
                new("+3h", 20, "⛅"),
                new("+4h", 18, "☁"),
            ],
            [
                new("Today", 12, 23, "⛅"),
                new("Tom", 11, 22, "☀"),
                new("Day+2", 13, 21, "🌦"),
                new("Day+3", 12, 22, "⛅"),
            ],
            isOffline);

    private void TryLoadCache()
    {
        try
        {
            if (File.Exists(_cachePath))
            {
                string json = File.ReadAllText(_cachePath, Encoding.UTF8);
                WeatherSnapshot? snap = JsonSerializer.Deserialize<WeatherSnapshot>(json);
                if (snap is not null)
                {
                    Current = snap with { IsOfflineFallback = true };
                }
            }
        }
        catch
        {
        }
    }

    private void SaveCache()
    {
        try
        {
            string? dir = Path.GetDirectoryName(_cachePath);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }
            string tmp = _cachePath + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(Current), new UTF8Encoding(false));
            File.Move(tmp, _cachePath, overwrite: true);
        }
        catch
        {
        }
    }
}
