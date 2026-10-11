namespace Shared.Models
{
    public class TimeEntryExportModel
    {
        public DateTime SelectedDate { get; set; }

        public List<DailyProjectRow> ProjectRows { get; set; } = new List<DailyProjectRow>();
    }
}
