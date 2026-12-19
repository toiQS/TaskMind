using System.Text.Json.Serialization;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Models.Organizations;

public sealed record StaffDepartmentRoleRequest(
    [property: JsonConverter(typeof(JsonStringEnumConverter))]
    StaffDepartmentRole DepartmentRole);
