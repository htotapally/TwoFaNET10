using CdotOrData.Entities;

namespace Shared.Models;

public class TimeEntryCompositeDto
{
    // Tracked Entity References (Crucial for updating the tables later)
    public TimeEntry TimeEntryEntity { get; set; }
    public CdotUser UserEntity { get; set; }
    public Company CompanyEntity { get; set; }

    // Flattened Properties for easy UI binding / read-only access
    public int TimeEntryId => TimeEntryEntity.TimeEntryId;
    public DateTime EntryDate => TimeEntryEntity.EntryDate;
    public string UserId => TimeEntryEntity.UserId;
    public string ProjectId => TimeEntryEntity.ProjectId;
    public string Section => TimeEntryEntity.Section;
    public string Task => TimeEntryEntity.Task;
    public string Subtask => TimeEntryEntity.Subtask;
    public string VehicleUse => TimeEntryEntity.VehicleUse;
    public decimal HoursWorked => TimeEntryEntity.HoursWorked;
    public decimal OtHoursWorked => TimeEntryEntity.OtHoursWorked;
    public string Comments => TimeEntryEntity.Comments;
    public DateTime DateTimeEntered => TimeEntryEntity.DateTimeEntered;
    public DateTime? DateSubmitted => TimeEntryEntity.DateSubmitted;
    public DateTime? DateApproved => TimeEntryEntity.DateApproved;
    public string ApprovedBy => TimeEntryEntity.ApprovedBy;
    public string AdminComments => TimeEntryEntity.AdminComments;
    public string Status => TimeEntryEntity.Status;

    public string FirstName => UserEntity.FirstName;
    public string LastName => UserEntity.LastName;

    public int CompanyId => CompanyEntity.CompanyId;
    public string CompanyName => CompanyEntity.CompanyName;
    public string AgencyName => CompanyEntity.AgencyName;
    public string AgencyStreet => CompanyEntity.AgencyStreet;
    public string AgencyCity => CompanyEntity.AgencyCity;
    public string AgencyState => CompanyEntity.AgencyState;
    public string AgencyZipCode => CompanyEntity.AgencyZipCode;
    public string AgencyPhone => CompanyEntity.AgencyPhone;
    public string AgencyPhoneExtension => CompanyEntity.AgencyPhoneExtension;
    public string AgencyFax => CompanyEntity.AgencyFax;
}
