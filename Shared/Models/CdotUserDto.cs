namespace Shared.Models
{
    public record CdotUserDto(
        string Id,
        string FirstName,
        string LastName,
        string FullName,
        string CellPhone,
        string AgencyName,
        string AgencyStreet,
        string AgencyCity,
        string AgencyState,
        string AgencyZipCode,
        string? AgencyPhone,
        string? AgencyPhoneExtension,
        string? AgencyFax,
        DateTime? LastLogin,
        double? PayRate,
        int CompanyId
    );
}
