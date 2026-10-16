namespace cdotweb.Components.Pages.admin;

using System.Threading.Tasks;

using Microsoft.AspNetCore.Components;

using Shared.Models;

public partial class Reports : ComponentBase
{
    [Inject]
    protected MediatR.ISender Mediator { get; set; } = null!;

    protected bool IsLoading { get; set; } = false;
    // protected List<ReportRowDto> ReportRows { get; set; } = new();

    // =========================================================================
    // 🛡️ THE MISSING HOOK: Ensure this exact method is present in your class
    // =========================================================================
    protected async Task LoadReportDataAsync(TransactionFilterDto activeFilter)
    {
        IsLoading = true;

        try
        {
            // MediatR data trip execution logic goes here...
            // ReportRows = await Mediator.Send(new GetSystemReportQuery(activeFilter));
        }
        finally
        {
            IsLoading = false;
        }
    }
}
