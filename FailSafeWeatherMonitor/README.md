# FailSafe WeatherMonitor

## Projektbeskrivning

FailSafe WeatherMonitor är en konsolapplikation utvecklad i C# och .NET 10. Projektet demonstrerar hur väderdata kan hämtas från ett externt API, importeras från CSV-filer, valideras, lagras och analyseras i en relationsdatabas.

Applikationen har stöd för både en lokal SQL Server-databas (LocalDB) och en molnbaserad Azure SQL Database.

## Tekniker och verktyg

- C# och .NET 10
- Microsoft Visual Studio 2026
- SQL Server och Azure SQL Database
- Entity Framework Core (Code First)
- EF Core Migrations
- LINQ
- Open-Meteo API
- Spectre.Console
- Microsoft Entra-autentisering
- Git och GitHub

## Funktionalitet

### 1. Import av historiska väderdata

Programmet importerar vädermätningar från `weather_data.csv`.

Vid import kontrolleras datakvaliteten. Ogiltiga rader avvisas och dokumenteras i `bad_data.log`.

Programmet kontrollerar även befintliga mätningar för att förhindra dubbletter.

### 2. Hämtning av aktuella väderdata

Applikationen hämtar temperatur, luftfuktighet och tidpunkt från Open-Meteo API.

Data visas i konsolen och kan sparas i den valda databasen.

### 3. Databashantering

Entity Framework Core används för att hantera databasmodellen.

Tabellen `WeatherDataPoints` innehåller:

| Kolumn | Beskrivning |
|---|---|
| Id | Primärnyckel |
| StationName | Mätstation |
| Timestamp | Tidpunkt för mätningen |
| Temperature | Temperatur |
| Humidity | Luftfuktighet |
| DataSource | Datakälla |

Ett unikt index på `StationName` och `Timestamp` förhindrar dubbletter.

Databasens struktur skapas och versionshanteras med EF Core Migrations.

### 4. Lokal databas och Azure SQL

Vid programstart kan användaren välja mellan:

- **LocalDB** – lokal SQL Server-databas.
- **Azure SQL** – molnbaserad SQL-databas.

Azure-anslutningen använder Microsoft Entra-autentisering utan att lagra ett SQL-lösenord i källkoden.

### 5. Statistik med LINQ

Programmet visar vädermätningar för en vald station och beräknar:

- Högsta temperatur – `Max()`
- Lägsta temperatur – `Min()`
- Medeltemperatur – `Average()`
- Antal mätningar – `Count`

Resultaten presenteras i tabeller med Spectre.Console.

## Installation och körning

1. Klona projektet från GitHub.
2. Öppna projektet i Visual Studio med .NET 10 SDK installerat.
3. Återskapa projektets NuGet-paket.
4. Skapa en lokal `appsettings.json` med hjälp av `appsettings.example.json`.
5. Konfigurera en tillgänglig SQL Server-databas eller Azure SQL Database.
6. Applicera EF Core Migrations på den valda databasen.
7. Starta programmet och välj databas.

Databasanslutningar behöver anpassas efter användarens miljö. Azure kräver även rätt behörigheter och nätverksåtkomst.

## Tester och resultat

Följande funktioner har testats:

| Test | Resultat |
|---|---|
| Databasmigrering i LocalDB | Godkänt |
| CSV-import, 191 giltiga mätningar | Godkänt |
| Validering, 9 felaktiga rader | Godkänt |
| Loggning i bad_data.log | Godkänt |
| Förhindrande av dubbletter | Godkänt |
| Hämtning från Open-Meteo API | Godkänt |
| Statistik med LINQ | Godkänt |
| Anslutning till Azure SQL | Godkänt |
| EF Core Migrations i Azure | Godkänt |
| Läsning av väderdata från Azure | Godkänt |
| Sparande av API-data i Azure | Godkänt |

## DevSecOps och säkerhet

Projektet tillämpar flera grundläggande säkerhetsprinciper:

- Entity Framework Core används för databashantering och LINQ-frågor.
- Databasanslutningar konfigureras separat från applikationens källkod.
- Microsoft Entra används för autentisering mot Azure SQL.
- Krypterade anslutningar används för Azure SQL.
- Azure SQL skyddas med brandväggsregler.
- Inmatade CSV-data valideras före lagring.
- Ett unikt databasindex skyddar dataintegriteten.
- NuGet-paket har kontrollerats avseende kända sårbarheter.
- `.gitignore` används för att undvika att lokala konfigurationsfiler, loggar och byggfiler publiceras.

## Sammanfattning

Projektet visar en fungerande lösning för insamling, validering, lagring och analys av väderdata med C#, Entity Framework Core och SQL Server.

Genom integrationen med Azure SQL Database demonstreras även molnbaserad datalagring och autentisering med Microsoft Entra.