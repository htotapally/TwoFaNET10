using CdotOrData.Entities;

using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Data
{
    public class ImirsDbContext : DbContext
    {
        // Standard constructor fixes primary constructor framework initialization bugs
        public ImirsDbContext(DbContextOptions<ImirsDbContext> options) : base(options)
        {
        }

        // Using Set<T>() guarantees EF Core initializes these and they will never be null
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
