using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TwoFaNET10.Data;

public class ImirsDbContext(DbContextOptions<ImirsDbContext> options) : DbContext(options)
{
    public DbSet<TimeEntry> TimeEntries => Set<TimeEntry>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Enforce the correct table name schema
        modelBuilder.Entity<TimeEntry>().ToTable("TimeEntries");
    }
}


[Table("TimeEntries", Schema = "dbo")]
public class TimeEntry
{
    [Key]
    public int TimeEntryId { get; set; }

    public DateTime EntryDate { get; set; }

    public string UserId { get; set; } = string.Empty;

    public string ProjectId { get; set; } = string.Empty;

    public string? Section { get; set; }

    public string? Task { get; set; }

    public string? Subtask { get; set; }

    public string? VehicleUse { get; set; }

    [Column(TypeName = "decimal(18, 2)")]
    public decimal HoursWorked { get; set; }

    [Column(TypeName = "decimal(18, 2)")]
    public decimal OtHoursWorked { get; set; }

    public string? Comments { get; set; }

    public DateTime DateTimeEntered { get; set; }

    public DateTime? DateSubmitted { get; set; }

    public DateTime? DateApproved { get; set; }

    public string? ApprovedBy { get; set; }

    public string? AdminComments { get; set; }

    public string Status { get; set; } = string.Empty;
}
