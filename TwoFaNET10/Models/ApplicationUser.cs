using Microsoft.AspNetCore.Identity;

namespace TwoFaNET10.Models;
public class ApplicationUser : IdentityUser
{
    public string? FirstName { get; set; }
    public string? LastName { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public string FullName =>
        $"{FirstName} {LastName}".Trim();
}