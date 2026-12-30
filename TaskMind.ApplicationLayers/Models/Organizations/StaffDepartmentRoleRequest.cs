using System.Text.Json.Serialization;

namespace TaskMind.ApplicationLayer.Models.Organizations;

public sealed record StaffDepartmentRoleRequest(
    [property: JsonConverter(typeof(JsonStringEnumConverter))]
    StaffDepartmentRole DepartmentRole);
