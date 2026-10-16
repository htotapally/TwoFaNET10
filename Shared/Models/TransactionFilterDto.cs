namespace Shared.Models;

using System;

public record TransactionFilterDto
{
    public DateTime? FromDate { get; set; } = DateTime.Today.AddDays(-30); // Default to last 30 days
    public DateTime? ToDate { get; set; } = DateTime.Today;
    public Guid? CompanyId { get; set; }
    public Guid? ProjectId { get; set; }
    public Guid? SectionId { get; set; }
    public Guid? TaskId { get; set; }

    public int? UserId { get; set; }
}
