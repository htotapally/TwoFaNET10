namespace Shared.Models
{
    public class WeeklyTimeEntryViewModel
    {
        public DateTime SelectedWeekStart { get; set; }

        public List<DateTime> WeekDays { get; set; } = new List<DateTime>();

        public List<ProjectTimeRowViewModel> ProjectRows { get; set; } = new List<ProjectTimeRowViewModel>();

        public string SelectedUserName { get; set; }

        public string SelectedUserId { get; set; }

        // public HttpPostedFileBase TimesheetAttachment { get; set; }

        public string ExistingAttachmentPath { get; set; }

    }
}
