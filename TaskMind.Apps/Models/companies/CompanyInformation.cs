namespace TaskMind.Apps.Models.Companies;

public sealed record CompanyInformation(
    Guid Id,
    string Name,
    string Field,
    string Email,
    string Phone,
    string Street,
    string City,
    string Country,
    string MembershipPackage);

