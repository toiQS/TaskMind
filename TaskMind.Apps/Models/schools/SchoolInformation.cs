using System.Collections.ObjectModel;

namespace TaskMind.Apps.Models.Schools;

public sealed record SchoolInformation(
    Guid RequestedByUserId,
    string Name,
    string SchoolCode,
    string EducationLevel,
    string Email,
    string Phone,
    string Street,
    string City,
    string Country,
    string MembershipPackage,
    string JoinDate,
    string VerificationStatus,
    string OperatingStatus);

