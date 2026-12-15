using System.Collections.ObjectModel;

namespace TaskMind.Apps.Models.Schools;

public sealed record SchoolInformation(
    Guid Id,
    string Name,
    string Field,
    string Email,
    string Phone,
    string Street,
    string City,
    string Country,
    string MembershipPackage);

