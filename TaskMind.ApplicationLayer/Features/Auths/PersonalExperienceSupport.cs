using System.Security.Cryptography;
using System.Text;
using TaskMind.ApplicationLayer.Models.Users;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.ApplicationLayer.Features.Auths;

internal static class PersonalExperienceSupport
{
    public static bool TryCreateEducation(
        ExperienceRequest request,
        out ProfileEducation education,
        out string error)
    {
        if (string.IsNullOrWhiteSpace(request.Title) ||
            string.IsNullOrWhiteSpace(request.Organization) ||
            request.EndedOn.HasValue && request.StartedOn > request.EndedOn.Value)
        {
            education = ProfileEducation.Create(string.Empty, null, null, null, null);
            error = "Thông tin kinh nghiệm không hợp lệ.";
            return false;
        }

        education = ProfileEducation.Create(
            request.Organization,
            request.Title,
            request.Description,
            request.StartedOn,
            request.EndedOn);
        error = string.Empty;
        return true;
    }

    public static ExperienceResult ToExperience(ProfileEducation education) =>
        new(GetExperienceId(education), education.Degree, education.Institution,
            education.StartDate ?? DateOnly.FromDateTime(DateTime.UtcNow),
            education.EndDate, education.FieldOfStudy);

    public static Guid GetExperienceId(ProfileEducation education)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(
            $"{education.Institution}|{education.Degree}|{education.FieldOfStudy}|{education.StartDate}|{education.EndDate}"));
        var guidBytes = new byte[16];
        Array.Copy(bytes, guidBytes, 16);
        return new Guid(guidBytes);
    }
}
