using ClosedXML.Excel;

using Infrastructure.Data; // Replace with your actual DbContext namespace

using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

using Shared.Models;

namespace cdotweb.Endpoints;

// This can go inside your existing minimal API mapping class module
public static class ReportsApiExtensions
{
    public static void MapReportsExportRoute(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/admin/reports/export", async (
            [FromQuery] string? startDate,
            [FromQuery] string? endDate,
            [FromQuery] string? companyId,
            [FromQuery] string? projectId,
            [FromQuery] string? section,
            [FromQuery] string? task,
            [FromQuery] string? subtask,
            [FromQuery] string? userId,
            [FromServices] ImirsDbContext db) =>
        {
            IQueryable<TimeEntryCompositeDto> query = (
                from te in db.TimeEntries.AsNoTracking()
                join cu in db.CdotUsers.AsNoTracking() on te.UserId equals cu.Id
                join co in db.Companies.AsNoTracking() on cu.CompanyId equals co.CompanyId
                select new TimeEntryCompositeDto
                {
                    TimeEntryEntity = te,
                    UserEntity = cu,
                    CompanyEntity = co
                }
            ).AsQueryable();


            if (DateTime.TryParse(startDate, out var sDate))
                query = query.Where(q => q.TimeEntryEntity.EntryDate >= sDate);

            if (DateTime.TryParse(endDate, out var eDate))
                query = query.Where(q => q.TimeEntryEntity.EntryDate <= eDate);



            /*
            if (!string.IsNullOrEmpty(companyId) && companyId != "0")
                query = query.Where(e => e.User.CompanyId == companyId);
            */

            if (!string.IsNullOrEmpty(projectId))
                query = query.Where(e => e.ProjectId == projectId);

            if (!string.IsNullOrEmpty(section))
                query = query.Where(e => e.Section == section);

            if (!string.IsNullOrEmpty(task))
                query = query.Where(e => e.Task == task);

            if (!string.IsNullOrEmpty(subtask))
                query = query.Where(e => e.Subtask == subtask);

            if (!string.IsNullOrEmpty(userId))
                query = query.Where(e => e.UserId == userId);

            // 2. Fetch data list out of the database mapping layers
            var records = await query
                .OrderByDescending(e => e.TimeEntryEntity.EntryDate)
                .Select(e => new
                {
                    Date = e.TimeEntryEntity.EntryDate.ToString("yyyy-MM-dd"),
                    EmployeeName = e.TimeEntryEntity.FirstName + " " + e.TimeEntryEntity.LastName,
                    Project = e.TimeEntryEntity.ProjectId,
                    Section = e.TimeEntryEntity.Section ?? "—",
                    Task = e.TimeEntryEntity.Task ?? "—",
                    Subtask = e.TimeEntryEntity.Subtask ?? "—",
                    Hours = (double)e.TimeEntryEntity.HoursWorked,
                    Description = e.TimeEntryEntity.Comments ?? "—",
                    AdminComments = e.TimeEntryEntity.AdminComments ?? "—",
                    Status = e.TimeEntryEntity.Status ?? "Draft"
                })
                .ToListAsync();

            // 3. Build the Excel Workbook via ClosedXML memory footprints
            using var workbook = new XLWorkbook();
            var worksheet = workbook.Worksheets.Add("Time Entries Report");

            // Define Excel headers
            string[] headers = { "Date", "Employee", "Project ID", "Section", "Task", "Subtask", "Hours", "Description", "Admin Comments", "Status" };
            for (int i = 0; i < headers.Length; i++)
            {
                worksheet.Cell(1, i + 1).Value = headers[i];
            }

            // Style headers to look premium (Dark Slate theme)
            var headerRange = worksheet.Range(1, 1, 1, headers.Length);
            headerRange.Style.Font.Bold = true;
            headerRange.Style.Font.FontColor = XLColor.White;
            headerRange.Style.Fill.BackgroundColor = XLColor.FromHtml("#1e293b"); // Tailored corporate slate slate
            headerRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

            // Populate rows
            int rowTracker = 2;
            foreach (var r in records)
            {
                worksheet.Cell(rowTracker, 1).Value = r.Date;
                worksheet.Cell(rowTracker, 2).Value = r.EmployeeName;
                worksheet.Cell(rowTracker, 3).Value = r.Project;
                worksheet.Cell(rowTracker, 4).Value = r.Section;
                worksheet.Cell(rowTracker, 5).Value = r.Task;
                worksheet.Cell(rowTracker, 6).Value = r.Subtask;
                worksheet.Cell(rowTracker, 7).Value = r.Hours;
                worksheet.Cell(rowTracker, 8).Value = r.Description;
                worksheet.Cell(rowTracker, 9).Value = r.AdminComments;
                worksheet.Cell(rowTracker, 10).Value = r.Status;

                // Formatting column alignments
                worksheet.Cell(rowTracker, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                worksheet.Cell(rowTracker, 7).Style.NumberFormat.Format = "0.00"; // Enforce decimal limits
                worksheet.Cell(rowTracker, 10).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

                rowTracker++;
            }

            // 4. Clean up columns: Autofit row sizes instantly to avoid data truncations (### errors)
            worksheet.Columns().AdjustToContents();

            // 5. Stream the binary byte layout directly to the browser
            var memoryStream = new MemoryStream();
            workbook.SaveAs(memoryStream);
            memoryStream.Position = 0;

            string generatedFileName = $"CDOT_TimesheetReport_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";

            return Results.File(
                fileStream: memoryStream,
                contentType: "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                fileDownloadName: generatedFileName
            );
        })
        .WithName("ExportReportsToExcel")
        .WithOpenApi();
    }
}
