using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

using Microsoft.AspNetCore.Identity;

namespace CdotOrData.Entities
{
    [Table("ApplicationUsers")]
    public class ApplicationUser : IdentityUser<string>
    {
        // To answer the old TODO comment: Yes, [Required] attributes will map to 
        // Blazor EditForm validators if you pass this entity directly to the view. 
        // However, using a separate User Register/Edit DTO/ViewModel is highly recommended instead.

        #region user info
        [Required]
        [MinLength(1)]
        public string FirstName { get; set; } = "N/A (default value)"; // Replaced old DefaultValue attribute

        [Required]
        [MinLength(1)]
        public string LastName { get; set; } = "N/A (default value)";

        [Required]
        [MinLength(1)]
        public string CellPhone { get; set; } = "N/A (default value)";

        #endregion

        public DateTime? LastLogin { get; set; }

        #region agency info
        [Required]
        [MinLength(1)]
        public string AgencyName { get; set; } = "N/A (default value)";

        [Required]
        [MinLength(1)]
        public string AgencyStreet { get; set; } = "N/A (default value)";

        [Required]
        [MinLength(1)]
        public string AgencyCity { get; set; } = "N/A (default value)";

        [Required]
        [MinLength(1)]
        public string AgencyState { get; set; } = "N/A (default value)";

        [Required]
        [MinLength(1)]
        public string AgencyZipCode { get; set; } = "N/A (default value)";

        public string? AgencyPhone { get; set; }

        public string? AgencyPhoneExtension { get; set; }

        public string? AgencyFax { get; set; }
        #endregion

        public double PayRate { get; set; }
    }
}
