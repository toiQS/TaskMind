using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.DomainLayers.Entities.ExperienceGroups;

public sealed class PersonalExperience : EntityBase
{
    public Guid UserId { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string Organization { get; private set; } = string.Empty;
    public DateOnly StartedOn { get; private set; }
    public DateOnly? EndedOn { get; private set; }
    public string Description { get; private set; } = string.Empty;

    private PersonalExperience() { }

    public static ServiceResult<PersonalExperience> Create(
        Guid userId,
        string title,
        string organization,
        DateOnly startedOn,
        DateOnly? endedOn,
        string description)
    {
        if (userId == Guid.Empty)
            return ServiceResult<PersonalExperience>.Failure("Người dùng không hợp lệ.");
        if (!IsValid(title, organization, startedOn, endedOn, description, out var error))
            return ServiceResult<PersonalExperience>.Failure(error);

        return ServiceResult<PersonalExperience>.Success(new PersonalExperience
        {
            UserId = userId,
            Title = title.Trim(),
            Organization = organization.Trim(),
            StartedOn = startedOn,
            EndedOn = endedOn,
            Description = description.Trim()
        });
    }

    public ServiceResult Update(
        string title,
        string organization,
        DateOnly startedOn,
        DateOnly? endedOn,
        string description)
    {
        if (Status != EntityStatus.Active)
            return ServiceResult.Conflict("Kinh nghiệm không còn hoạt động.");
        if (!IsValid(title, organization, startedOn, endedOn, description, out var error))
            return ServiceResult.Failure(error);

        Title = title.Trim();
        Organization = organization.Trim();
        StartedOn = startedOn;
        EndedOn = endedOn;
        Description = description.Trim();
        MarkUpdated();
        return ServiceResult.Success("Cập nhật kinh nghiệm thành công.");
    }

    private static bool IsValid(
        string? title,
        string? organization,
        DateOnly startedOn,
        DateOnly? endedOn,
        string? description,
        out string error)
    {
        error = string.Empty;
        if (string.IsNullOrWhiteSpace(title) || title.Trim().Length > 100)
            error = "Chức danh bắt buộc và tối đa 100 ký tự.";
        else if (string.IsNullOrWhiteSpace(organization) || organization.Trim().Length > 150)
            error = "Tổ chức bắt buộc và tối đa 150 ký tự.";
        else if (endedOn is { } end && end < startedOn)
            error = "Ngày kết thúc không được trước ngày bắt đầu.";
        else if (description is null || description.Length > 2000)
            error = "Mô tả tối đa 2000 ký tự.";
        return error.Length == 0;
    }
}
