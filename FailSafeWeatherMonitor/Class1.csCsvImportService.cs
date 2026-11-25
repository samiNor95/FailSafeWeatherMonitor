
using System.Globalization;
using FailSafeWeatherMonitor.Data;
using FailSafeWeatherMonitor.Models;
using Microsoft.EntityFrameworkCore;

namespace FailSafeWeatherMonitor.Services;

public class CsvImportService
{
    private readonly WeatherDbContext _db;

    public CsvImportService(WeatherDbContext db)
    {
        _db = db;
    }

    public async Task<(int Imported, int Rejected, int Duplicates)>
        ImportAsync(string filePath)
    {
        int imported = 0;
        int rejected = 0;
        int duplicates = 0;

        string logPath = Path.Combine(
            AppContext.BaseDirectory, "bad_data.log");

        // Skriv över loggen vid varje import
        await using var log = new StreamWriter(
            logPath, append: false);

        try
        {
            if (!File.Exists(filePath))
            {
                Console.WriteLine(
                    "CSV-filen kunde inte hittas.");
                return (0, 0, 0);
            }

            var existingKeys = await _db.WeatherDataPoints
                .AsNoTracking()
                .Select(x => new
                {
                    x.StationName,
                    x.Timestamp
                })
                .ToListAsync();

            var knownKeys = new HashSet<(string, DateTime)>(
                existingKeys.Select(x =>
                    (x.StationName, x.Timestamp)));

            var newPoints = new List<WeatherDataPoint>();
            bool firstLine = true;

            await foreach (string line in
                File.ReadLinesAsync(filePath))
            {
                if (firstLine)
                {
                    firstLine = false;
                    continue;
                }

                string[] fields = line.Split('\t');

                if (fields.Length != 4 ||
                    string.IsNullOrWhiteSpace(fields[0]) ||
                    !DateTime.TryParseExact(
                        fields[1].Trim(),
                        "yyyy-MM-dd HH:mm:ss",
                        CultureInfo.InvariantCulture,
                        DateTimeStyles.None,
                        out DateTime timestamp) ||
                    !TryParseNumber(
                        fields[2], out double temperature) ||
                    !TryParseNumber(
                        fields[3], out double humidity) ||
                    temperature < -80 ||
                    temperature > 60 ||
                    humidity < 0 ||
                    humidity > 100)
                {
                    rejected++;
                    await log.WriteLineAsync(line);
                    continue;
                }

                string station = fields[0].Trim();
                var key = (station, timestamp);

                if (!knownKeys.Add(key))
                {
                    duplicates++;
                    continue;
                }

                newPoints.Add(new WeatherDataPoint
                {
                    StationName = station,
                    Timestamp = timestamp,
                    Temperature = temperature,
                    Humidity = humidity,
                    DataSource = "CSV-File"
                });
            }

            if (newPoints.Count > 0)
            {
                await _db.WeatherDataPoints
                    .AddRangeAsync(newPoints);

                await _db.SaveChangesAsync();
                imported = newPoints.Count;
            }
        }
        catch (Exception ex) when (
            ex is IOException or
            UnauthorizedAccessException or
            DbUpdateException or
            Microsoft.Data.SqlClient.SqlException)
        {
            _db.ChangeTracker.Clear();
            Console.WriteLine(
                $"Fel vid import: {ex.Message}");
        }

        return (imported, rejected, duplicates);
    }

    private static bool TryParseNumber(
        string value, out double result)
    {
        string normalized = value.Trim()
            .Replace(',', '.');

        return double.TryParse(
            normalized,
            NumberStyles.Float,
            CultureInfo.InvariantCulture,
            out result)
            && double.IsFinite(result);
    }
}
