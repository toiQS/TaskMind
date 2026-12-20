using System.Text.Json.Serialization;
using TaskMind.Apps.Services;

namespace TaskMind.Apps.ViewModels.Admins;

internal static class AdminApiSupport
{
    public static async Task<T> GetDataAsync<T>(string route)
    {
        var response = await ApiServices.Shared.GetAsync<T>(route);
        if (!response.Succeeded || response.Data is null)
            throw new ApiServices.ApiException(response.Message);
        return response.Data;
    }

    public static async Task<T> PostDataAsync<T>(string route, object? body = null)
    {
        var response = await ApiServices.Shared.PostAsync<T>(route, body);
        if (!response.Succeeded || response.Data is null)
            throw new ApiServices.ApiException(response.Message);
        return response.Data;
    }

    public static async Task<T> PatchDataAsync<T>(string route, object body)
    {
        var response = await ApiServices.Shared.PatchAsync<T>(route, body);
        if (!response.Succeeded || response.Data is null)
            throw new ApiServices.ApiException(response.Message);
        return response.Data;
    }

    public static async Task DeleteAsync<T>(string route)
    {
        var response = await ApiServices.Shared.DeleteAsync<T>(route);
        if (!response.Succeeded)
            throw new ApiServices.ApiException(response.Message);
    }

    public sealed record Page<T>(
        IReadOnlyList<T> Items,
        [property: JsonPropertyName("page")] int PageNumber,
        int PageSize,
        int TotalCount);
    public sealed record OperationResult(Guid? Id, string Status, string Message);
    public sealed record AdminAccountDto(Guid Id, string Email, string DisplayName, string Role, string Status);
    public sealed record AccountAppealDto(
        Guid Id, Guid RequesterAccountId, string RequesterDisplayName, string RequesterEmail,
        Guid SubjectAccountId, string SubjectAccountName, string SubjectAccountEmail,
        string SubjectAccountRole, string AccountStatusAtSubmission, string Reason,
        string Status, DateTimeOffset SubmittedAtUtc, string? DecisionReason,
        DateTimeOffset? DecidedAtUtc, Guid? DecidedByAdminId);
    public sealed record OrganizationDto(
        Guid Id, string Name, string OrganizationType, string Email, string Phone, string Status);
    public sealed record OrganizationManagementDto(
        Guid Id, string Name, string OrganizationType, string Status, DateTimeOffset UpdatedAt);
    public sealed record DashboardDto(
        string Role, IReadOnlyList<DashboardMetricDto> Metrics,
        IReadOnlyList<DashboardActivityDto> Activities, IReadOnlyList<DashboardShortcutDto> Shortcuts);
    public sealed record DashboardMetricDto(string Label, string Value, string Trend);
    public sealed record DashboardActivityDto(string Title, string Description, DateTimeOffset OccurredAt);
    public sealed record DashboardShortcutDto(string Label, string Route);
    public sealed record ReportDto(string Title, DateOnly From, DateOnly To, decimal? Total, IReadOnlyList<ReportRowDto> Rows);
    public sealed record ReportRowDto(string Label, string Category, decimal Amount, DateOnly Date);
    public sealed record InvoiceDto(
        Guid Id, string Number, string CustomerName, decimal Amount, string Status, DateOnly DueDate);
    public sealed record InvoiceStatusDto(Guid Id, string Status);
    public sealed record ServicePackageDto(
        Guid Id, string Name, decimal Price, string BillingPeriod, bool IsActive);
    public sealed record PackageAssignmentDto(
        Guid OrganizationId, string OrganizationName, string OrganizationType,
        string MembershipPackage, string? PackageCode, string Status);
    public sealed record SkillProposalDto(Guid Id, string Name, string Level, string Category);
    public sealed record SkillDto(Guid Id, string Name, string Level, string Category);
    public sealed record AssessmentDto(
        Guid Id, string Title, string Category, int QuestionCount, DateTimeOffset? DueAt,
        string Status, string Description);
    public sealed record AssessmentSubmissionDto(
        Guid Id, Guid AssessmentId, string Status, decimal? Score, DateTimeOffset? SubmittedAt);
    public sealed record AssessmentQuestionDto(Guid Id, string Prompt, IReadOnlyList<string> Options, int Order);
    public sealed record AdminChatParticipantDto(Guid AccountId, string DisplayName, string Role);
    public sealed record AdminChatGroupDto(
        Guid Id, string Status, DateTime CreatedAtUtc, DateTime? LastMessageAtUtc,
        IReadOnlyCollection<AdminChatParticipantDto> Participants);
    public sealed record JobDto(
        Guid Id, string Title, string CompanyName, string Location, string EmploymentType,
        string Status, string Position, string WorkingTime, decimal? SalaryMin,
        decimal? SalaryMax, string Benefits, string Description, string Requirements);
}
