
using Microsoft.EntityFrameworkCore;
using FailSafeWeatherMonitor.Models;

namespace FailSafeWeatherMonitor.Data;

public class WeatherDbContext : DbContext
{
    public WeatherDbContext(
        DbContextOptions<WeatherDbContext> options)
        : base(options)
    {
    }

    public DbSet<WeatherDataPoint> WeatherDataPoints
    { get; set; }

    protected override void OnModelCreating(
        ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<WeatherDataPoint>()
            .HasIndex(w => new
            {
                w.StationName,
                w.Timestamp
            })
            .IsUnique();
    }
}
