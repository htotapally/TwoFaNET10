using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CdotOrData.Entities
{
    [Table("TimeEntries", Schema = "dbo")]
    public class TimeEntry
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        [Column("TimeEntryId")]
        public int TimeEntryId { get; set; }

        [Required]
        [Column("EntryDate", TypeName = "Date")]
        public DateTime EntryDate { get; set; }

        [Required]
        [StringLength(450)]
        [Column("UserId")]
        public string UserId { get; set; } = string.Empty;

        [Required]
        [StringLength(150)]
        [Column("ProjectId")]
        public string ProjectId { get; set; } = string.Empty;

        // 👇 CHANGE TO NULLABLE: Just in case there is bad data in the DB
        [StringLength(150)]
        [Column("Section")]
        public string? Section { get; set; }

        // 👇 CHANGE TO NULLABLE: Just in case there is bad data in the DB
        [StringLength(150)]
        [Column("Task")]
        public string? Task { get; set; }

        [StringLength(50)]
        [Column("Subtask")]
        public string? Subtask { get; set; }

        [StringLength(100)]
        [Column("VehicleUse")]
        public string? VehicleUse { get; set; }

        [Required]
        [Range(0.00, 24.00, ErrorMessage = "Hours worked must be between 0 and 24.")]
        [Column("HoursWorked")]
        public decimal HoursWorked { get; set; }

        [Required]
        [Range(0.00, 24.00, ErrorMessage = "Overtime hours worked must be between 0 and 24.")]
        [Column("OtHoursWorked")]
        public decimal OtHoursWorked { get; set; } = 0.00m;

        [StringLength(100)]
        [Column("Comments")]
        public string? Comments { get; set; }

        [Required]
        [Column("DateTimeEntered")]
        public DateTime DateTimeEntered { get; set; } = DateTime.Now;

        [Column("DateSubmitted")]
        public DateTime? DateSubmitted { get; set; }

        [Column("DateApproved")]
        public DateTime? DateApproved { get; set; }

        [StringLength(20)]
        [Column("ApprovedBy")]
        public string? ApprovedBy { get; set; }

        [StringLength(100)]
        [Column("AdminComments")]
        public string? AdminComments { get; set; }

        [StringLength(10)]
        [Column("Status")]
        public string? Status { get; set; }
    }
}
