namespace Shared.Models
{
    public class DailyTimeEntryViewModel
    {
        // Tracks the single day selected by the date picker
        public DateTime SelectedDate { get; set; }

        // The list of time entry rows submitted by the user
        public List<DailyProjectRow> ProjectRows { get; set; } = new List<DailyProjectRow>();

        public bool IsLocked { get; set; }
    }
}
