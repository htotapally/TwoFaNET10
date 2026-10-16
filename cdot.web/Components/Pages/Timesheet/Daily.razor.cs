using cdotapp.Features.Lookups;

using MediatR;

using Microsoft.AspNetCore.Components;

using Shared.Models;

namespace cdotweb.Pages.Timesheet
{
    public class DailyBase : ComponentBase
    {
        [Inject] protected ISender Mediator { get; set; } = default!;

        protected DateTime SelectedDate { get; set; } = DateTime.Today;
        protected List<DailyProjectRow>? DailyEntries { get; set; }

        protected FilterLookupContainerDto Lookups { get; set; } = new(
            Companies: new(),
            Projects: new(),
            Sections: new(),
            Tasks: new(),
            Users: new()
        );

        protected override async Task OnInitializedAsync()
        {
            Lookups = await Mediator.Send(new GetFilterLookupsQuery());
            DailyEntries = new List<DailyProjectRow>();
            AddNewRow();
        }

        protected void AddNewRow()
        {
            DailyEntries?.Add(new DailyProjectRow
            {
                EntryDate = SelectedDate,
                DateSubmitted = DateTime.Now,
                Status = "Draft",
                HoursWorked = 0,
                OtHoursWorked = 0,
                VehicleUse = "0"
            });
        }

        protected void RemoveRow(DailyProjectRow targetRow)
        {
            DailyEntries?.Remove(targetRow);
        }

        protected decimal CalculateGrandTotal()
        {
            return DailyEntries?.Sum(r => r.HoursWorked ?? 0) ?? 0;
        }

        protected async Task SaveDailyTimeAsync()
        {
            if (DailyEntries != null)
            {
                foreach (var entry in DailyEntries)
                {
                    entry.EntryDate = SelectedDate;
                }
            }
            await Task.CompletedTask;
        }
    }
}
