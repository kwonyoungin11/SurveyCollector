using System.IO;
using Microsoft.EntityFrameworkCore;
using SurveyCollector.Models;

namespace SurveyCollector.Data;

public class AppDbContext : DbContext
{
    public DbSet<SurveyProject> Projects { get; set; }
    public DbSet<CulturalHeritage> CulturalHeritages { get; set; }
    public DbSet<HistoricalEnvironment> HistoricalEnvironments { get; set; }
    public DbSet<GeographicEnvironment> GeographicEnvironments { get; set; }
    public DbSet<PlaceNameOrigin> PlaceNameOrigins { get; set; }
    public DbSet<PreviousSurvey> PreviousSurveys { get; set; }
    public DbSet<ManualInput> ManualInputs { get; set; }
    public DbSet<CrawlLog> CrawlLogs { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder options)
    {
        var dbPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "SurveyCollector",
            "survey.db");

        Directory.CreateDirectory(Path.GetDirectoryName(dbPath)!);
        options.UseSqlite($"Data Source={dbPath}");
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // SurveyProject
        modelBuilder.Entity<SurveyProject>(e =>
        {
            e.HasIndex(p => p.Address);
            e.HasIndex(p => p.CreatedAt);
        });

        // CulturalHeritage
        modelBuilder.Entity<CulturalHeritage>(e =>
        {
            e.HasOne(h => h.Project)
                .WithMany(p => p.CulturalHeritages)
                .HasForeignKey(h => h.ProjectId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(h => h.ProjectId);
        });

        // HistoricalEnvironment
        modelBuilder.Entity<HistoricalEnvironment>(e =>
        {
            e.HasOne(h => h.Project)
                .WithMany(p => p.HistoricalEnvironments)
                .HasForeignKey(h => h.ProjectId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // GeographicEnvironment
        modelBuilder.Entity<GeographicEnvironment>(e =>
        {
            e.HasOne(g => g.Project)
                .WithMany(p => p.GeographicEnvironments)
                .HasForeignKey(g => g.ProjectId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // PlaceNameOrigin
        modelBuilder.Entity<PlaceNameOrigin>(e =>
        {
            e.HasOne(n => n.Project)
                .WithMany(p => p.PlaceNameOrigins)
                .HasForeignKey(n => n.ProjectId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // PreviousSurvey
        modelBuilder.Entity<PreviousSurvey>(e =>
        {
            e.HasOne(s => s.Project)
                .WithMany(p => p.PreviousSurveys)
                .HasForeignKey(s => s.ProjectId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // ManualInput
        modelBuilder.Entity<ManualInput>(e =>
        {
            e.HasOne(m => m.Project)
                .WithMany(p => p.ManualInputs)
                .HasForeignKey(m => m.ProjectId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // CrawlLog
        modelBuilder.Entity<CrawlLog>(e =>
        {
            e.HasOne(l => l.Project)
                .WithMany(p => p.CrawlLogs)
                .HasForeignKey(l => l.ProjectId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(l => new { l.ProjectId, l.SiteName });
        });
    }
}
