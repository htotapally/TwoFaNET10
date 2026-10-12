using CdotOrData.Entities;

using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Data
{
    public class ImirsDbContext(DbContextOptions<ImirsDbContext> options) : DbContext(options)
    {
        public DbSet<TimeEntry> TimeEntries => Set<TimeEntry>();

        public DbSet<Company> Companies => Set<Company>();

        public DbSet<ApplicationUser> ApplicationUsers => Set<ApplicationUser>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<TimeEntry>().ToTable("TimeEntries");
            modelBuilder.Entity<Company>().ToTable("Company");
            modelBuilder.Entity<ApplicationUser>().ToTable("ApplicationUsers");
        }
    }
}