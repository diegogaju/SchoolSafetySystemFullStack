using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SchoolSafetyManagementSystem.Models;

namespace SchoolSafetyManagementSystem.Data;

/// <summary>
/// EF Core database context for the School Safety Management System.
/// Extends IdentityDbContext to include ASP.NET Core Identity tables
/// alongside the application's own domain tables.
/// </summary>
public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Incident> Incidents => Set<Incident>();
    public DbSet<IncidentCategory> IncidentCategories => Set<IncidentCategory>();
    public DbSet<Location> Locations => Set<Location>();
    public DbSet<IncidentDetail> IncidentDetails => Set<IncidentDetail>();

    /// <summary>
    /// Configures entity relationships, column constraints, and seeds
    /// the default categories and locations on first migration.
    /// </summary>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<IncidentCategory>(entity =>
        {
            entity.HasKey(category => category.CategoryId);
            entity.HasIndex(category => category.Name).IsUnique();
            entity.Property(category => category.Name).HasMaxLength(80).IsRequired();
            entity.Property(category => category.Description).HasMaxLength(255);
        });

        modelBuilder.Entity<Location>(entity =>
        {
            entity.HasKey(location => location.LocationId);
            entity.HasIndex(location => location.Name).IsUnique();
            entity.Property(location => location.Name).HasMaxLength(100).IsRequired();
        });

        modelBuilder.Entity<Incident>(entity =>
        {
            entity.HasKey(incident => incident.IncidentId);
            entity.HasIndex(incident => incident.IncidentReference).IsUnique();
            entity.Property(incident => incident.IncidentReference).HasMaxLength(20).IsRequired();
            entity.Property(incident => incident.Title).HasMaxLength(150).IsRequired();
            entity.Property(incident => incident.Description).HasMaxLength(2000).IsRequired();
            entity.Property(incident => incident.Location).HasMaxLength(150).IsRequired();
            entity.Property(incident => incident.ReporterName).HasMaxLength(100).IsRequired();
            entity.Property(incident => incident.ReporterContact).HasMaxLength(150);
            entity.Property(incident => incident.ResolutionNotes).HasMaxLength(2000);
            entity.Property(incident => incident.Status).HasConversion<string>().HasMaxLength(30).IsRequired();
            entity.Property(incident => incident.Severity).HasConversion<string>().HasMaxLength(20).IsRequired();

            entity.HasOne(incident => incident.Category)
                .WithMany(category => category.Incidents)
                .HasForeignKey(incident => incident.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(incident => incident.LocationReference)
                .WithMany(location => location.Incidents)
                .HasForeignKey(incident => incident.LocationId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(incident => incident.ReportedByUser)
                .WithMany(user => user.ReportedIncidents)
                .HasForeignKey(incident => incident.ReportedByUserId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<IncidentDetail>(entity =>
        {
            entity.HasKey(detail => detail.IncidentDetailId);
            entity.HasIndex(detail => detail.IncidentId).IsUnique();
            entity.Property(detail => detail.Witnesses).HasMaxLength(2000);
            entity.Property(detail => detail.ActionsTaken).HasMaxLength(2000);
            entity.Property(detail => detail.Outcome).HasMaxLength(2000);

            entity.HasOne(detail => detail.Incident)
                .WithOne(incident => incident.Details)
                .HasForeignKey<IncidentDetail>(detail => detail.IncidentId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<IncidentCategory>().HasData(
            new IncidentCategory { CategoryId = 1, Name = "Accident or Injury", Description = "Incidents involving injury or accidents." },
            new IncidentCategory { CategoryId = 2, Name = "Bullying", Description = "Bullying, harassment or intimidation incidents." },
            new IncidentCategory { CategoryId = 3, Name = "Unsafe Facility", Description = "Hazards or unsafe school facilities." },
            new IncidentCategory { CategoryId = 4, Name = "Security Threat", Description = "Security, trespassing or threat incidents." },
            new IncidentCategory { CategoryId = 5, Name = "Other", Description = "Incidents that do not fit another category." });

        modelBuilder.Entity<Location>().HasData(
            new Location { LocationId = 1, Name = "Main Building" },
            new Location { LocationId = 2, Name = "Science Laboratory" },
            new Location { LocationId = 3, Name = "Sports Field" },
            new Location { LocationId = 4, Name = "Playground" },
            new Location { LocationId = 5, Name = "Other" });
    }
}
