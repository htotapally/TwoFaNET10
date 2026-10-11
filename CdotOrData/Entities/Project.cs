using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CdotOrData.Entities
{
    [Table("Projects")]
    public class Project
    {
        [Key]
        [Required]
        [MaxLength(50)]
        public string ProjectId { get; set; }

        [Required]
        [MaxLength(255)]
        public string ProjectName { get; set; }
    }

}
