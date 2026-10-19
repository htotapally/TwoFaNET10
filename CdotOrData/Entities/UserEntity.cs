namespace CdotOrData.Entities
{
    /// <summary>
    /// A pure, framework-free database Entity mapping directly to your [AspNetUsers] table schema.
    /// 🌟 CHATTERING THE LOOP: Zero dependencies on Microsoft.AspNetCore.Identity!
    /// </summary>
    public class UserEntity
    {
        public string Id { get; set; } = string.Empty;
        public string? FirstName { get; set; }
        public string? LastName { get; set; }
        public DateTime CreatedAt { get; set; }
        public string? UserName { get; set; }
        public string? Email { get; set; }
        public bool EmailConfirmed { get; set; }
        public string? PasswordHash { get; set; }
        public string? SecurityStamp { get; set; }
        public string? ConcurrencyStamp { get; set; }
        public string? PhoneNumber { get; set; }
        public bool PhoneNumberConfirmed { get; set; }
        public bool TwoFactorEnabled { get; set; }
        public DateTimeOffset? LockoutEnd { get; set; }
        public bool LockoutEnabled { get; set; }
        public int AccessFailedCount { get; set; }

        // Clean UI formatting helper properties can stay right here
        public string FullName => $"{FirstName} {LastName}".Trim();
    }
}
