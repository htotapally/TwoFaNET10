namespace Shared.Models
{
    public class ProjectTimeRowViewModel
    {
        public int TimeEntryId { get; set; }

        public string ProjectNumber { get; set; }

        public string ProjectId { get; set; }

        public string ProjectName { get; set; }

        public string Section { get; set; }

        public string Task { get; set; }

        public string Subtask { get; set; }

        public string VehicleUse { get; set; }

        public List<DailyHoursViewModel> Days { get; set; } = new List<DailyHoursViewModel>();

        public string Comments { get; set; }

        public string Status { get; set; }

        public string AdminComments { get; set; }
    }
}
