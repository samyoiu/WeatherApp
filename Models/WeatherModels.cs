using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace WeatherApp.Models;

public sealed class City
{
    public string Name { get; set; } = string.Empty;
    public string? Country { get; set; }
    public string? Admin1 { get; set; }
    public double Latitude { get; set; }
    public double Longitude { get; set; }

    public string DisplayName
    {
        get
        {
            var parts = new List<string> { Name };
            if (!string.IsNullOrWhiteSpace(Admin1))
                parts.Add(Admin1!);
            if (!string.IsNullOrWhiteSpace(Country))
                parts.Add(Country!);
            return string.Join(", ", parts.Distinct());
        }
    }

    public override string ToString() => DisplayName;
}

public sealed class CurrentWeather
{
    public double Temperature { get; set; }
    public int Humidity { get; set; }
    public double WindSpeed { get; set; }
    public double Pressure { get; set; }
    public int WeatherCode { get; set; }
    public bool IsDay { get; set; }
    public string Description { get; set; } = string.Empty;
    public string Icon { get; set; } = "❓";

    public string TemperatureText => $"{Math.Round(Temperature)}°";
    public string HumidityText => $"{Humidity}%";
    public string WindText => $"{WindSpeed:F1} м/с";
    public string PressureText => $"{Math.Round(Pressure)} гПа";
}

public sealed class ForecastDay
{
    public DateTime Date { get; set; }
    public double MinTemperature { get; set; }
    public double MaxTemperature { get; set; }
    public int WeatherCode { get; set; }
    public string Description { get; set; } = string.Empty;
    public string Icon { get; set; } = "❓";

    public string DayName => Date.ToString("dddd", new CultureInfo("ru-RU"));
    public string DateText => Date.ToString("dd MMM", new CultureInfo("ru-RU"));
    public string TemperatureRange => $"{Math.Round(MinTemperature)}° / {Math.Round(MaxTemperature)}°";
}

public sealed class HourlyPoint
{
    public DateTime Time { get; set; }
    public double Temperature { get; set; }
}
