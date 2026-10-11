using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CdotOrData.Entities
{
    [Table("TimeEntryWeek")]
    public class TimeEntryWeek
    {
        [Key]
        public int TimeEntryWeekId { get; set; }

        [Required]
        public string UserId { get; set; }

        [Required]
        public DateTime WeekOfDate { get; set; }

        public string Attachment { get; set; } // Stores file relative path (e.g., "~/Timesheets/...")

        public DateTime CreatedDate { get; set; } = DateTime.Now;


    }
}
