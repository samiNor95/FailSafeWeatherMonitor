
using FailSafeWeatherMonitor.Data;
using FailSafeWeatherMonitor.Models;
using FailSafeWeatherMonitor.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Spectre.Console;
using System.Globalization;

// Läs inställningar från appsettings.json
var configuration = new ConfigurationBuilder()
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("appsettings.json", optional: false)
    .Build();

// Välj mellan lokal databas och Azure SQL
var databaseChoice = AnsiConsole.Prompt(
    new SelectionPrompt<string>()
        .Title("[yellow]Välj databas:[/]")
        .AddChoices(
            "LocalDB",
            "Azure SQL"
        ));

var connectionName = databaseChoice == "Azure SQL"
    ? "AzureConnection"
    : "DefaultConnection";

var connectionString =
    configuration.GetConnectionString(connectionName);

if (string.IsNullOrWhiteSpace(connectionString))
{
    AnsiConsole.MarkupLine(
        "[red]Databasanslutning saknas.[/]");
    return;
}

// Konfigurera EF Core
var options = new DbContextOptionsBuilder<WeatherDbContext>()
    .UseSqlServer(connectionString)
    .Options;

await using var db = new WeatherDbContext(options);
var weatherApi = new WeatherApiService();
var csvService = new CsvImportService(db);

bool running = true;

while (running)
{
    AnsiConsole.Clear();

    AnsiConsole.Write(
        new FigletText("FailSafe Weather")
            .Color(Color.Cyan1));

    AnsiConsole.MarkupLine(
        "[green]WeatherMonitor - DevSecOps[/]");

    AnsiConsole.MarkupLine(
        $"[grey]Databas: {databaseChoice}[/]");

    AnsiConsole.WriteLine();

    var choice = AnsiConsole.Prompt(
        new SelectionPrompt<string>()
            .Title("[yellow]Välj ett alternativ:[/]")
            .AddChoices(
                "Importera historisk data från CSV",
                "Hämta live-data från API",
                "Visa väderstatistik",
                "Avsluta"
            ));

    AnsiConsole.WriteLine();

    switch (choice)
    {
        case "Importera historisk data från CSV":
            await ImportCsvAsync();
            break;

        case "Hämta live-data från API":
            await FetchWeatherAsync();
            break;

        case "Visa väderstatistik":
            await ShowStatisticsAsync();
            break;

        case "Avsluta":
            running = false;
            break;
    }

    if (running)
    {
        AnsiConsole.WriteLine();
        AnsiConsole.MarkupLine(
            "[grey]Tryck på valfri tangent för att fortsätta...[/]");
        Console.ReadKey(true);
    }
}

AnsiConsole.MarkupLine(
    "[green]Programmet avslutades.[/]");

// ----------------------------------------
// IMPORTERA CSV
// ----------------------------------------
async Task ImportCsvAsync()
{
    string csvPath = Path.Combine(
        AppContext.BaseDirectory,
        "weather_data.csv");

    if (!File.Exists(csvPath))
    {
        AnsiConsole.MarkupLine(
            "[red]CSV-filen kunde inte hittas.[/]");
        return;
    }

    try
    {
        AnsiConsole.MarkupLine(
            "[yellow]Importerar historisk data...[/]");

        var result = await csvService.ImportAsync(csvPath);

        string logPath = Path.Combine(
            AppContext.BaseDirectory,
            "bad_data.log");

        int logCount = 0;

        if (File.Exists(logPath))
        {
            var lines = await File.ReadAllLinesAsync(logPath);
            logCount = lines.Length;
        }

        var table = new Table()
            .Border(TableBorder.Rounded)
            .AddColumn("Resultat")
            .AddColumn("Antal");

        table.AddRow(
            "Importerade", result.Imported.ToString());

        table.AddRow(
            "Förkastade", result.Rejected.ToString());

        table.AddRow(
            "Dubbletter", result.Duplicates.ToString());

        table.AddRow(
            "Rader i bad_data.log", logCount.ToString());

        AnsiConsole.Write(table);
    }
    catch (Exception ex)
    {
        AnsiConsole.MarkupLine(
            "[red]Fel vid CSV-import.[/]");
        AnsiConsole.WriteLine(ex.Message);
    }
}

// ----------------------------------------
// HÄMTA LIVE-DATA
// ----------------------------------------
async Task FetchWeatherAsync()
{
    AnsiConsole.MarkupLine(
        "[yellow]Hämtar väderdata från Open-Meteo...[/]");

    var weather = await weatherApi.GetCurrentWeatherAsync();

    if (!weather.HasValue)
    {
        AnsiConsole.MarkupLine(
            "[red]Kunde inte hämta väderdata.[/]");
        return;
    }

    var point = new WeatherDataPoint
    {
        StationName = "Goteborg",
        Timestamp = weather.Value.Time,
        Temperature = weather.Value.Temperature,
        Humidity = weather.Value.Humidity,
        DataSource = "API"
    };

    var table = new Table()
        .Border(TableBorder.Rounded)
        .AddColumn("Station")
        .AddColumn("Tid")
        .AddColumn("Temperatur")
        .AddColumn("Luftfuktighet");

    table.AddRow(
        point.StationName,
        point.Timestamp.ToString("yyyy-MM-dd HH:mm"),
        point.Temperature.ToString(
            "F1",
            CultureInfo.GetCultureInfo("sv-SE")) + " °C",
        point.Humidity.ToString(
            "F1",
            CultureInfo.GetCultureInfo("sv-SE")) + " %");

    AnsiConsole.Write(table);

    try
    {
        bool exists = await db.WeatherDataPoints.AnyAsync(x =>
            x.StationName == point.StationName &&
            x.Timestamp == point.Timestamp);

        if (exists)
        {
            AnsiConsole.MarkupLine(
                "[yellow]Mätningen finns redan i databasen.[/]");
            return;
        }

        await db.WeatherDataPoints.AddAsync(point);
        await db.SaveChangesAsync();

        AnsiConsole.MarkupLine(
            "[green]Väderdata sparades i databasen.[/]");
    }
    catch (DbUpdateException)
    {
        db.Entry(point).State = EntityState.Detached;

        AnsiConsole.MarkupLine(
            "[red]Kunde inte spara mätningen.[/]");
    }
    catch (Microsoft.Data.SqlClient.SqlException ex)
    {
        AnsiConsole.MarkupLine(
            "[red]Databasfel vid sparande.[/]");
        AnsiConsole.WriteLine(ex.Message);
    }
}

// ----------------------------------------
// VISA VÄDERSTATISTIK
// ----------------------------------------
async Task ShowStatisticsAsync()
{
    try
    {
        var stations = await db.WeatherDataPoints
            .AsNoTracking()
            .Select(x => x.StationName)
            .Distinct()
            .OrderBy(x => x)
            .ToListAsync();

        if (stations.Count == 0)
        {
            AnsiConsole.MarkupLine(
                "[yellow]Inga mätningar finns i databasen.[/]");
            return;
        }

        AnsiConsole.MarkupLine(
            "[cyan]Tillgängliga mätstationer:[/]");

        foreach (var station in stations)
        {
            AnsiConsole.WriteLine("- " + station);
        }

        AnsiConsole.WriteLine();

        var selectedStation = AnsiConsole.Prompt(
            new SelectionPrompt<string>()
                .Title("[yellow]Välj mätstation:[/]")
                .AddChoices(stations));

        var measurements = await db.WeatherDataPoints
            .AsNoTracking()
            .Where(x => x.StationName == selectedStation)
            .OrderBy(x => x.Timestamp)
            .ToListAsync();

        if (measurements.Count == 0)
        {
            AnsiConsole.MarkupLine(
                "[yellow]Inga mätningar hittades.[/]");
            return;
        }

        var table = new Table()
            .Border(TableBorder.Rounded)
            .AddColumn("Datum och tid")
            .AddColumn("Temperatur")
            .AddColumn("Luftfuktighet")
            .AddColumn("Datakälla");

        var culture = CultureInfo.GetCultureInfo("sv-SE");

        foreach (var item in measurements)
        {
            table.AddRow(
                item.Timestamp.ToString("yyyy-MM-dd HH:mm"),
                item.Temperature.ToString("F2", culture) + " °C",
                item.Humidity.ToString("F1", culture) + " %",
                item.DataSource);
        }

        AnsiConsole.Write(table);

        double max = measurements.Max(x => x.Temperature);
        double min = measurements.Min(x => x.Temperature);
        double average = measurements.Average(x => x.Temperature);

        var stats = new Table()
            .Border(TableBorder.Rounded)
            .AddColumn("Statistik")
            .AddColumn("Värde");

        stats.AddRow(
            "Högsta temperatur",
            max.ToString("F2", culture) + " °C");

        stats.AddRow(
            "Lägsta temperatur",
            min.ToString("F2", culture) + " °C");

        stats.AddRow(
            "Medeltemperatur",
            average.ToString("F2", culture) + " °C");

        stats.AddRow(
            "Antal mätningar",
            measurements.Count.ToString());

        AnsiConsole.WriteLine();
        AnsiConsole.Write(stats);
    }
    catch (Exception ex)
    {
        AnsiConsole.MarkupLine(
            "[red]Kunde inte visa väderstatistik.[/]");
        AnsiConsole.WriteLine(ex.Message);
    }
}
