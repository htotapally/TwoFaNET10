using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CdotOrData.Entities
{
    [Table("Companies", Schema = "dbo")]
    public class Company
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        [Column("CompanyID")]
        public int CompanyId { get; set; }

        [Required]
        [StringLength(255)]
        public string CompanyName { get; set; } = string.Empty;

        public double Multiplier { get; set; }

        [StringLength(50)]
        public string? AgencyName { get; set; }

        [StringLength(50)]
        public string? AgencyStreet { get; set; }

        [StringLength(30)]
        public string? AgencyCity { get; set; }

        [StringLength(2)]
        public string? AgencyState { get; set; }

        [StringLength(5)]
        public string? AgencyZipCode { get; set; }

        [StringLength(15)]
        public string? AgencyPhone { get; set; }

        [StringLength(5)]
        public string? AgencyPhoneExtension { get; set; }

        [StringLength(15)]
        public string? AgencyFax { get; set; }
    }
}
