using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CdotOrData.Entities
{
    [Table("CdotUsers", Schema = "dbo")]
    public class CdotUser
    {
        [Key]
        [StringLength(128)]
        public string Id { get; set; } = string.Empty;

        [Required]
        public string FirstName { get; set; } = string.Empty;

        [Required]
        public string LastName { get; set; } = string.Empty;

        [Required]
        public string CellPhone { get; set; } = string.Empty;

        [Required]
        public string AgencyName { get; set; } = string.Empty;

        [Required]
        public string AgencyStreet { get; set; } = string.Empty;

        [Required]
        public string AgencyCity { get; set; } = string.Empty;

        [Required]
        public string AgencyState { get; set; } = string.Empty;

        [Required]
        public string AgencyZipCode { get; set; } = string.Empty;

        public string? AgencyPhone { get; set; }

        public string? AgencyPhoneExtension { get; set; }

        public string? AgencyFax { get; set; }

        public DateTime? LastLogin { get; set; }

        public double? PayRate { get; set; }

        [Required]
        [Column("CompanyID")]
        public int CompanyId { get; set; }

        // Optional: Navigation property to join cleanly with the Companies table if needed
        // [ForeignKey("CompanyId")]
        // public virtual Company? Company { get; set; }
    }
}
