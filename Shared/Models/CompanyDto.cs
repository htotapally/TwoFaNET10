// DTO used for bulk lists
public record CompanyDto(
    int CompanyId,
    string CompanyName,
    double Multiplier,
    string? AgencyName = null,
    string? AgencyStreet = null,
    string? AgencyCity = null,
    string? AgencyState = null,
    string? AgencyZipCode = null,
    string? AgencyPhone = null,
    string? AgencyPhoneExtension = null,
    string? AgencyFax = null
);

// DTO used to represent workers mapped to a corporate account
public record CompanyUserDto(
    string Id,
    string FirstName,
    string LastName,
    string? CellPhone,
    string? AgencyName,
    decimal PayRate
);
