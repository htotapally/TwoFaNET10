namespace Shared.Models
{
    public class DailyProjectRow
    {
        public string ProjectId { get; set; }

        public string ProjectNumber { get; set; }

        public string ProjectName { get; set; }

        public string Section { get; set; }

        public string Task { get; set; }

        public string Subtask { get; set; }


        public string VehicleUse { get; set; }

        public string Comments { get; set; }

        public DateTime EntryDate { get; set; }

        public decimal? HoursWorked { get; set; }

        public decimal? OtHoursWorked { get; set; }

        public DateTime DateSubmitted { get; set; }

        public DateTime DateApproved { get; set; }

        public DateTime ApprovedBy { get; set; }

        public string UserId { get; set; }

        public string Status { get; set; }

        public string AdminComments { get; set; }
    }
}
