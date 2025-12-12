using System;
using System.IO;
using CheckClock.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CheckClock.Data
{
    public class CheckClockDbContext : DbContext
    {
        private readonly ILogger<CheckClockDbContext>? _logger;

        public CheckClockDbContext(DbContextOptions<CheckClockDbContext> options, ILogger<CheckClockDbContext>? logger = null)
            : base(options)
        {
            _logger = logger;
        }

        public DbSet<WorkEntry> WorkEntries { get; set; } = null!;
        public DbSet<ShiftTemplate> ShiftTemplates { get; set; } = null!;
        public DbSet<User> Users { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<WorkEntry>(entity =>
            {
                entity.HasKey(e => e.Id);

                entity.Property(e => e.Id)
                    .IsRequired()
                    .HasConversion(
                        v => v.ToString(),
                        v => Guid.Parse(v));

                entity.Property(e => e.Date)
                    .IsRequired()
                    .HasColumnType("TEXT")
                    .HasConversion(
                        v => v.ToString("yyyy-MM-dd"),
                        v => DateTime.ParseExact(v, "yyyy-MM-dd", null));

                entity.Property(e => e.Start)
                    .IsRequired()
                    .HasColumnType("TEXT")
                    .HasConversion(
                        v => v.ToString(@"hh\:mm\:ss"),
                        v => TimeSpan.ParseExact(v, @"hh\:mm\:ss", null));

                entity.Property(e => e.End)
                    .IsRequired()
                    .HasColumnType("TEXT")
                    .HasConversion(
                        v => v.ToString(@"hh\:mm\:ss"),
                        v => TimeSpan.ParseExact(v, @"hh\:mm\:ss", null));

                entity.Property(e => e.Note)
                    .IsRequired(false)
                    .HasColumnType("TEXT");

                entity.Property(e => e.Category)
                    .IsRequired()
                    .HasDefaultValue("Дежурство")
                    .HasColumnType("TEXT");

                entity.HasIndex(e => e.Date)
                    .HasDatabaseName("IX_WorkEntries_Date");

                entity.HasIndex(e => e.Start)
                    .HasDatabaseName("IX_WorkEntries_Start");

                entity.HasIndex(e => e.End)
                    .HasDatabaseName("IX_WorkEntries_End");

                entity.Property(e => e.UserId)
                    .IsRequired()
                    .HasConversion(
                        v => v.ToString(),
                        v => Guid.Parse(v));

                entity.HasIndex(e => e.UserId)
                    .HasDatabaseName("IX_WorkEntries_UserId");
            });

            modelBuilder.Entity<ShiftTemplate>(entity =>
            {
                entity.HasKey(e => e.Id);

                entity.Property(e => e.Id)
                    .IsRequired()
                    .HasConversion(
                        v => v.ToString(),
                        v => Guid.Parse(v));

                entity.Property(e => e.Name)
                    .IsRequired()
                    .HasColumnType("TEXT");

                entity.Property(e => e.Start)
                    .IsRequired()
                    .HasColumnType("TEXT")
                    .HasConversion(
                        v => v.ToString(@"hh\:mm\:ss"),
                        v => TimeSpan.ParseExact(v, @"hh\:mm\:ss", null));

                entity.Property(e => e.End)
                    .IsRequired()
                    .HasColumnType("TEXT")
                    .HasConversion(
                        v => v.ToString(@"hh\:mm\:ss"),
                        v => TimeSpan.ParseExact(v, @"hh\:mm\:ss", null));

                entity.Property(e => e.Category)
                    .IsRequired()
                    .HasDefaultValue("Дежурство")
                    .HasColumnType("TEXT");

                entity.Property(e => e.UserId)
                    .IsRequired()
                    .HasConversion(
                        v => v.ToString(),
                        v => Guid.Parse(v));

                entity.HasIndex(e => e.UserId)
                    .HasDatabaseName("IX_ShiftTemplates_UserId");
            });

            modelBuilder.Entity<User>(entity =>
            {
                entity.HasKey(e => e.Id);

                entity.Property(e => e.Id)
                    .IsRequired()
                    .HasConversion(
                        v => v.ToString(),
                        v => Guid.Parse(v));

                entity.Property(e => e.Username)
                    .IsRequired()
                    .HasColumnType("TEXT");

                entity.Property(e => e.PasswordHash)
                    .IsRequired()
                    .HasColumnType("TEXT");

                entity.Property(e => e.CreatedAt)
                    .IsRequired()
                    .HasColumnType("TEXT")
                    .HasConversion(
                        v => v.ToString("O"),
                        v => DateTime.Parse(v, null, System.Globalization.DateTimeStyles.RoundtripKind));

                entity.Property(e => e.LastLoginAt)
                    .IsRequired(false)
                    .HasColumnType("TEXT")
                    .HasConversion(
                        v => v.HasValue ? v.Value.ToString("O") : null,
                        v => string.IsNullOrEmpty(v) ? null : DateTime.Parse(v, null, System.Globalization.DateTimeStyles.RoundtripKind));

                entity.HasIndex(e => e.Username)
                    .IsUnique()
                    .HasDatabaseName("IX_Users_Username");
            });

            base.OnModelCreating(modelBuilder);
        }

        public static string GetDatabasePath()
        {
            var appFolder = AppContext.BaseDirectory;
            return Path.Combine(appFolder, "workentries.db");
        }
    }
}

