using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CdotOrData.Entities
{
    [Table("Tasks", Schema = "dbo")]
    public class TaskItem
    {
        [Key]
        public int TaskId { get; set; }

        [Column("Task")]
        public string TaskName { get; set; } = string.Empty;

        public int? DeptId { get; set; }
    }
}
