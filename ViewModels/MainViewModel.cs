using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using System.Windows.Threading;
using LiveChartsCore;
using LiveChartsCore.Defaults;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using SkiaSharp;
using WeatherApp.Commands;
using WeatherApp.Models;
using WeatherApp.Services;

namespace WeatherApp.ViewModels;

public sealed class MainViewModel : ViewModelBase
{
    private readonly WeatherService _service = new();
    private readonly DispatcherTimer _timer;

    public ObservableCollection<City> Cities { get; } = new();
    public ObservableCollection<ForecastDay> ForecastDays { get; } = new();

    private string _cityInput = string.Empty;
    public string CityInput
    {
        get => _cityInput;
        set => SetField(ref _cityInput, value, () => AddCityCommand.RaiseCanExecuteChanged());
    }

    private City? _selectedCity;
    public City? SelectedCity
    {
        get => _selectedCity;
        set
        {
            if (!SetField(ref _selectedCity, value))
                return;

            RefreshCommand.RaiseCanExecuteChanged();
            if (value is not null)
            {
                _ = LoadWeatherAsync(value);
            }
        }
    }

    private CurrentWeather? _current;
    public CurrentWeather? Current
    {
        get => _current;
        set => SetField(ref _current, value);
    }

    private bool _isLoading;
    public bool IsLoading
    {
        get => _isLoading;
        set => SetField(ref _isLoading, value, () =>
        {
            AddCityCommand.RaiseCanExecuteChanged();
            RefreshCommand.RaiseCanExecuteChanged();
        });
    }

    private string? _errorMessage;
    public string? ErrorMessage
    {
        get => _errorMessage;
        set => SetField(ref _errorMessage, value, () => OnPropertyChanged(nameof(HasError)));
    }

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);

    private DateTime? _lastUpdated;
    public DateTime? LastUpdated
    {
        get => _lastUpdated;
        set => SetField(ref _lastUpdated, value, () => OnPropertyChanged(nameof(LastUpdatedText)));
    }

    public string LastUpdatedText =>
        LastUpdated is null ? "Данные ещё не обновлялись" : $"Обновлено: {LastUpdated:dd.MM.yyyy HH:mm:ss}";

    private ISeries[] _series = Array.Empty<ISeries>();
    public ISeries[] TemperatureSeries
    {
        get => _series;
        set => SetField(ref _series, value);
    }

    public Axis[] XAxes { get; }
    public Axis[] YAxes { get; }

    public AsyncRelayCommand AddCityCommand { get; }
    public AsyncRelayCommand RefreshCommand { get; }
    public RelayCommand<City> SelectCityCommand { get; }
    public RelayCommand<City> RemoveCityCommand { get; }

    public MainViewModel()
    {
        XAxes =
        [
            new Axis
            {
                Labeler = value =>
                {
                    try
                    {
                        return DateTime.FromOADate(value).ToString("HH:mm");
                    }
                    catch
                    {
                        return string.Empty;
                    }
                },
                LabelsPaint = new SolidColorPaint(SKColors.LightGray),
                SeparatorsPaint = new SolidColorPaint(SKColor.Parse("#364055")) { StrokeThickness = 1 },
                UnitWidth = 1.0 / 24.0,
                MinStep = 2.0 / 24.0
            }
        ];

        YAxes =
        [
            new Axis
            {
                Labeler = value => $"{value:F0}°",
                LabelsPaint = new SolidColorPaint(SKColors.LightGray),
                SeparatorsPaint = new SolidColorPaint(SKColor.Parse("#364055")) { StrokeThickness = 1 }
            }
        ];

        AddCityCommand = new AsyncRelayCommand(AddCityAsync, () => !string.IsNullOrWhiteSpace(CityInput) && !IsLoading);
        RefreshCommand = new AsyncRelayCommand(RefreshAsync, () => SelectedCity is not null && !IsLoading);

        SelectCityCommand = new RelayCommand<City>(city =>
        {
            if (city is not null)
                SelectedCity = city;
        });

        RemoveCityCommand = new RelayCommand<City>(city =>
        {
            if (city is null)
                return;

            var wasSelected = ReferenceEquals(city, SelectedCity);
            Cities.Remove(city);

            if (wasSelected)
                SelectedCity = Cities.FirstOrDefault();
        });

        Cities.Add(new City { Name = "Москва", Country = "Россия", Latitude = 55.7558, Longitude = 37.6173 });
        Cities.Add(new City { Name = "Лондон", Country = "Великобритания", Latitude = 51.5072, Longitude = -0.1276 });
        Cities.Add(new City { Name = "Токио", Country = "Япония", Latitude = 35.6762, Longitude = 139.6503 });

        _timer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMinutes(10)
        };
        _timer.Tick += async (_, _) => await RefreshAsync();
        _timer.Start();

        SelectedCity = Cities.FirstOrDefault();
    }

    private async Task AddCityAsync()
    {
        var text = CityInput.Trim();
        if (string.IsNullOrWhiteSpace(text))
            return;

        var existing = Cities.FirstOrDefault(c =>
            string.Equals(c.Name, text, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(c.DisplayName, text, StringComparison.OrdinalIgnoreCase));

        if (existing is not null)
        {
            SelectedCity = existing;
            CityInput = string.Empty;
            return;
        }

        IsLoading = true;
        ErrorMessage = null;

        try
        {
            var city = await _service.GeocodeAsync(text);
            if (city is null)
            {
                ErrorMessage = $"Город «{text}» не найден.";
                return;
            }

            Cities.Add(city);
            CityInput = string.Empty;
            SelectedCity = city;
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
        finally
        {
            IsLoading = false;
        }
    }

    private async Task RefreshAsync()
    {
        if (SelectedCity is not null)
            await LoadWeatherAsync(SelectedCity);
    }

    private async Task LoadWeatherAsync(City city)
    {
        IsLoading = true;
        ErrorMessage = null;

        try
        {
            var snapshot = await _service.GetWeatherAsync(city, forecastDays: 5);

            Current = snapshot.Current;

            ForecastDays.Clear();
            foreach (var day in snapshot.Forecast)
                ForecastDays.Add(day);

            UpdateChart(snapshot.Hourly);
            LastUpdated = DateTime.Now;
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
        finally
        {
            IsLoading = false;
        }
    }

    private void UpdateChart(System.Collections.Generic.IReadOnlyList<HourlyPoint> points)
    {
        if (points.Count == 0)
        {
            TemperatureSeries = Array.Empty<ISeries>();
            return;
        }

        TemperatureSeries =
        [
            new LineSeries<DateTimePoint>
            {
                Name = "Температура",
                Values = points.Select(p => new DateTimePoint(p.Time, p.Temperature)).ToArray(),
                GeometrySize = 6,
                GeometryFill = new SolidColorPaint(SKColors.White),
                GeometryStroke = new SolidColorPaint(SKColor.Parse("#8B9DFF")) { StrokeThickness = 2 },
                Stroke = new SolidColorPaint(SKColor.Parse("#6EE7D8")) { StrokeThickness = 3 },
                Fill = new SolidColorPaint(SKColor.Parse("#6EE7D8").WithAlpha(45)),
                LineSmoothness = 0.35
            }
        ];
    }
}
