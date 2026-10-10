using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace Shared.Models
{
    public class TwoFactorRequest
    {
        [Required]
        public string TwoFactorCode { get; set; } = string.Empty;
    }
}
