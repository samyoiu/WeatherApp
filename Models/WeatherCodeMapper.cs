namespace WeatherApp.Models;

public static class WeatherCodeMapper
{
    public static (string Description, string IconDay, string IconNight) Map(int code) => code switch
    {
        0 => ("Ясно", "🌞", "🌜"),
        1 => ("Преимущественно ясно", "🌅", "🌛"),
        2 => ("Переменная облачность", "🌥️", "☁️"),
        3 => ("Пасмурно", "🌧️", "☁️"),
        45 or 48 => ("Туман", "🌁", "🌁"),
        51 or 53 or 55 => ("Морось", "💧", "💧"),
        56 or 57 => ("Ледяная морось", "🧊", "🧊"),
        61 => ("Небольшой дождь", "🌦", "🌦"),
        63 => ("Дождь", "☔", "☔"),
        65 => ("Сильный дождь", "🌧", "🌧"),
        66 or 67 => ("Ледяной дождь", "🧊", "🧊"),
        71 => ("Небольшой снег", "🌨", "🌨"),
        73 => ("Снег", "❄️", "❄️"),
        75 => ("Сильный снег", "☃️", "☃️"),
        77 => ("Снежные зёрна", "❄️", "❄️"),
        80 or 81 or 82 => ("Ливень", "🌊", "🌊"),
        85 or 86 => ("Снегопад", "☃️", "☃️"),
        95 => ("Гроза", "⚡", "⚡"),
        96 or 99 => ("Гроза с градом", "🌩️", "🌩️"),
        _ => ("Неизвестно", "❓", "❓")
    };

    public static string GetDescription(int code) => Map(code).Description;

    public static string GetIcon(int code, bool isDay)
    {
        var info = Map(code);
        return isDay ? info.IconDay : info.IconNight;
    }
}
