using CdotOrData.Entities;

using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Data
{
    public class ImirsDbContext : DbContext
    {
        public ImirsDbContext(DbContextOptions<ImirsDbContext> options) : base(options)
        {
        }

        public DbSet<TimeEntry> TimeEntries => Set<TimeEntry>();

        public DbSet<Company> Companies => Set<Company>();

        public DbSet<Project> Projects { get; set; }

        public DbSet<Sections> Sections { get; set; }

        public DbSet<TaskItem> TaskItems { get; set; }

        public DbSet<ApplicationUser> ApplicationUsers => Set<ApplicationUser>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<TimeEntry>().ToTable("TimeEntries");
            modelBuilder.Entity<Company>().ToTable("Companies");
            modelBuilder.Entity<Project>().ToTable("Projects");
            modelBuilder.Entity<Sections>().ToTable("Sections");
            modelBuilder.Entity<TaskItem>().ToTable("Tasks");

            modelBuilder.Entity<ApplicationUser>().ToTable("ApplicationUsers");
        }
    }
}
