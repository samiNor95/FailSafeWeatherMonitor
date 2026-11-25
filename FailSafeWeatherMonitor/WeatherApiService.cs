
using System.Net.Http.Json;
using System.Text.Json;

namespace FailSafeWeatherMonitor.Services;

public class WeatherApiService
{
    private static readonly HttpClient Client = new()
    {
        Timeout = TimeSpan.FromSeconds(15)
    };

    private const string ApiUrl =
        "https://api.open-meteo.com/v1/forecast" +
        "?latitude=57.6832&longitude=11.9511" +
        "&current=temperature_2m,relative_humidity_2m";

    public async Task<(DateTime Time, double Temperature, double Humidity)?>
        GetCurrentWeatherAsync()
    {
        try
        {
            using var response = await Client.GetAsync(ApiUrl);
            response.EnsureSuccessStatusCode();

            using var json = await response.Content
                .ReadFromJsonAsync<JsonDocument>();

            if (json is null)
                return null;

            var current = json.RootElement.GetProperty("current");

            var time = DateTime.Parse(
                current.GetProperty("time").GetString()!);

            var temperature = current
                .GetProperty("temperature_2m").GetDouble();

            var humidity = current
                .GetProperty("relative_humidity_2m").GetDouble();

            return (time, temperature, humidity);
        }
        catch (Exception ex) when (
            ex is HttpRequestException or
            TaskCanceledException or
            JsonException or
            FormatException or
            KeyNotFoundException or
            InvalidOperationException)
        {
            Console.WriteLine(
                $"Fel vid API-anrop: {ex.Message}");

            return null;
        }
    }
}
