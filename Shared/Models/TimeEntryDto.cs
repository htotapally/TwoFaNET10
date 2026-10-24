namespace Shared.Models
{
    public record TimeEntryDto
    {
        // Identification Keys
        public int TimeEntryId { get; init; }
        public string UserId { get; init; } = string.Empty;

        // Core Date & Project Context
        public DateTime EntryDate { get; init; }
        public string ProjectId { get; init; } = string.Empty;
        public string? Section { get; init; }
        public string? Task { get; init; }
        public string? Subtask { get; init; }

        // Hours & Logging Metrics
        public decimal HoursWorked { get; init; }
        public decimal OtHoursWorked { get; init; } = 0.00m;
        public string? VehicleUse { get; init; }
        public string? Comments { get; init; }

        // System Tracking & Audit Logs
        public DateTime DateTimeEntered { get; init; } = DateTime.Now;
        public DateTime? DateSubmitted { get; init; }

        // Administrative Approval Fields
        public string? Status { get; init; }
        public DateTime? DateApproved { get; init; }
        public string? ApprovedBy { get; init; }
        public string? AdminComments { get; init; }

        public string? FirstName { get; init; }
        public string? LastName { get; init; }

        public string? CompanyName { get; init; }

    }
}
