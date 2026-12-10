using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using ProductivityKeeperWeb.Domain.Models;
using ProductivityKeeperWeb.Domain.Models.TaskRelated;
using System;
using System.IO;

namespace ProductivityKeeperWeb.Data
{
    public class ApplicationContext : DbContext
    {
        public DbSet<User> Users { get; set; }
        public DbSet<Unit> Units { get; set; }
        public DbSet<Category> Categories { get; set; }
        public DbSet<Subcategory> Subcategories { get; set; }
        public DbSet<TaskItem> Tasks { get; set; }
        public DbSet<SubcategoryTask> SubcategoriesTasks { get; set; }
        public DbSet<UserStatistic> Statistics { get; set; }
        public DbSet<Timer> Timers { get; set; }
        public DbSet<ArchivedTask> ArchivedTasks { get; set; }
        public DbSet<DonePerDay> DonePerDays { get; set; }
        public DbSet<DiaryItem> DiaryItems { get; set; }
        public DbSet<TrajectoryState> TrajectoryStates { get; set; }
        public DbSet<FocusRoutine> FocusRoutines { get; set; }
        public DbSet<FocusEvent> FocusEvents { get; set; }

        public ApplicationContext(DbContextOptions<ApplicationContext> options) : base(options)
        {
            Database.SetCommandTimeout((int)TimeSpan.FromSeconds(30).TotalSeconds);
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Ignore<Tag>();

            modelBuilder.Entity<Category>();

            modelBuilder.Entity<Subcategory>()
              .HasMany(s => s.Tasks)
              .WithMany(t => t.Subcategories)
              .UsingEntity<SubcategoryTask>(j => j.ToTable("SubcategoryTask"));

            modelBuilder.Entity<UserStatistic>()
                .HasOne(x => x.Unit)
                .WithOne(y => y.Statistic)
                .HasForeignKey<Unit>(u => u.StatisticId);

            modelBuilder.Entity<UserStatistic>()
               .HasMany(x => x.PerDayStatistic)
               .WithOne(y => y.Statistic);

            modelBuilder.Entity<DonePerDay>()
               .HasOne(x => x.Statistic)
               .WithMany(y => y.PerDayStatistic)
               .HasForeignKey(x => x.StatisticId);
            

            modelBuilder.Entity<Timer>()
               .HasOne(x => x.Unit)
               .WithOne(y => y.Timer)
               .HasForeignKey<Unit>(u => u.TimerId);

            modelBuilder.Entity<ArchivedTask>()
              .HasOne(x => x.Unit)
              .WithMany(y => y.TaskArchive);

            modelBuilder.Entity<Unit>()
                .HasOne(x => x.Statistic)
                .WithOne(y => y.Unit)
                .HasForeignKey<UserStatistic>(x => x.UnitId);

            modelBuilder.Entity<Unit>()
               .HasOne(x => x.Timer)
               .WithOne(y => y.Unit)
               .HasForeignKey<Timer>(x => x.UnitId);

            modelBuilder.Entity<Unit>()
               .HasMany(x => x.TaskArchive)
               .WithOne(y => y.Unit);

            modelBuilder.Entity<TrajectoryState>()
               .HasIndex(x => x.UnitId)
               .IsUnique();

            modelBuilder.Entity<FocusRoutine>()
               .HasIndex(x => x.UnitId)
               .IsUnique();

            modelBuilder.Entity<FocusEvent>(e =>
            {
                e.Property(x => x.Id).ValueGeneratedNever();
                e.Property(x => x.Type).HasMaxLength(16).IsRequired();
                e.Property(x => x.BlockId).HasMaxLength(64);
                e.Property(x => x.Label).HasMaxLength(200);
                e.Property(x => x.Reason).HasMaxLength(32);
                e.Property(x => x.Device).HasMaxLength(16);
                e.HasIndex(x => new { x.UnitId, x.At });
            });

            base.OnModelCreating(modelBuilder);
        }
    }
}
