using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using WeatherApp.Models;

namespace WeatherApp.Services;

public sealed class WeatherSnapshot
{
    public CurrentWeather Current { get; set; } = new();
    public List<ForecastDay> Forecast { get; set; } = new();
    public List<HourlyPoint> Hourly { get; set; } = new();
}

public sealed class WeatherService
{
    private static readonly HttpClient Http = new();

    private const string GeocodingUrl = "https://geocoding-api.open-meteo.com/v1/search";
    private const string ForecastUrl = "https://api.open-meteo.com/v1/forecast";

    public async Task<City?> GeocodeAsync(string cityName)
    {
        if (string.IsNullOrWhiteSpace(cityName))
            return null;

        var url = $"{GeocodingUrl}?name={Uri.EscapeDataString(cityName.Trim())}&count=1&language=ru&format=json";

        var response = await Http.GetFromJsonAsync<GeocodingResponse>(url);
        var result = response?.Results?.FirstOrDefault();
        if (result is null)
            return null;

        return new City
        {
            Name = result.Name,
            Country = result.Country,
            Admin1 = result.Admin1,
            Latitude = result.Latitude,
            Longitude = result.Longitude
        };
    }

    public async Task<WeatherSnapshot> GetWeatherAsync(City city, int forecastDays = 5)
    {
        var lat = city.Latitude.ToString(CultureInfo.InvariantCulture);
        var lon = city.Longitude.ToString(CultureInfo.InvariantCulture);

        var url =
            $"{ForecastUrl}?latitude={lat}&longitude={lon}" +
            "&current=temperature_2m,relative_humidity_2m,wind_speed_10m,surface_pressure,weather_code,is_day" +
            "&daily=temperature_2m_max,temperature_2m_min,weather_code" +
            "&hourly=temperature_2m" +
            "&timezone=auto" +
            $"&forecast_days={forecastDays}" +
            "&wind_speed_unit=ms";

        try
        {
            var json = await Http.GetStringAsync(url);
            var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var dto = JsonSerializer.Deserialize<OpenMeteoResponse>(json, options)
                      ?? throw new InvalidOperationException("Пустой ответ от погодного сервера.");

            return MapSnapshot(dto);
        }
        catch (HttpRequestException ex)
        {
            throw new InvalidOperationException($"Ошибка сети: {ex.Message}", ex);
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException($"Не удалось прочитать JSON: {ex.Message}", ex);
        }
    }

    private static WeatherSnapshot MapSnapshot(OpenMeteoResponse dto)
    {
        var snapshot = new WeatherSnapshot();

        if (dto.Current is not null)
        {
            snapshot.Current = new CurrentWeather
            {
                Temperature = dto.Current.Temperature,
                Humidity = dto.Current.Humidity,
                WindSpeed = dto.Current.WindSpeed,
                Pressure = dto.Current.Pressure,
                WeatherCode = dto.Current.WeatherCode,
                IsDay = dto.Current.IsDay == 1,
                Description = WeatherCodeMapper.GetDescription(dto.Current.WeatherCode),
                Icon = WeatherCodeMapper.GetIcon(dto.Current.WeatherCode, dto.Current.IsDay == 1)
            };
        }

        if (dto.Daily is not null)
        {
            var count = new[]
            {
                dto.Daily.Time.Count,
                dto.Daily.TemperatureMin.Count,
                dto.Daily.TemperatureMax.Count,
                dto.Daily.WeatherCode.Count
            }.Min();

            for (var i = 0; i < count; i++)
            {
                if (!DateTime.TryParse(dto.Daily.Time[i], CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
                    continue;

                var code = dto.Daily.WeatherCode[i];
                snapshot.Forecast.Add(new ForecastDay
                {
                    Date = date,
                    MinTemperature = dto.Daily.TemperatureMin[i],
                    MaxTemperature = dto.Daily.TemperatureMax[i],
                    WeatherCode = code,
                    Description = WeatherCodeMapper.GetDescription(code),
                    Icon = WeatherCodeMapper.GetIcon(code, true)
                });
            }
        }

        if (dto.Hourly is not null)
        {
            var now = DateTime.Now;
            var upperBound = now.AddHours(24);

            var count = Math.Min(dto.Hourly.Time.Count, dto.Hourly.Temperature.Count);
            for (var i = 0; i < count; i++)
            {
                if (!DateTime.TryParse(dto.Hourly.Time[i], CultureInfo.InvariantCulture, DateTimeStyles.None, out var time))
                    continue;

                if (time < now.AddHours(-1))
                    continue;

                if (time > upperBound)
                    break;

                snapshot.Hourly.Add(new HourlyPoint
                {
                    Time = time,
                    Temperature = dto.Hourly.Temperature[i]
                });
            }
        }

        return snapshot;
    }
}
