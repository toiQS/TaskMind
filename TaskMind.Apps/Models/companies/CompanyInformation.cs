using System.Globalization;

namespace TaskMind.Apps.Models.Companies;

public sealed record CompanyInformation(
    Guid RequestedByUserId,
    string Name,
    string TaxCode,
    string Field,
    string Email,
    string Phone,
    string Street,
    string City,
    string Country,
    string MembershipPackage,
    string JoinDate,
    string VerificationStatus,
    string OperatingStatus);

