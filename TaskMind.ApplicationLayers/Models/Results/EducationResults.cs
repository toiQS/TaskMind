using TaskMind.ApplicationLayers.Models.Dtos;
using TaskMind.ApplicationLayers.Models.Requests;

namespace TaskMind.ApplicationLayers.Models.Results;

#region Class
/// <summary>
///     A school class and its current enrollment count.
/// <para>VI: Lớp học và số lượng học viên hiện tại.</para>
/// </summary>
public sealed record ClassResult(Guid Id, string Name, string Description, Guid? TeacherId,
    int StudentCount, string Status);
#endregion

#region Course
/// <summary>
///     Public details returned for a scheduled course offering.
/// <para>VI: Thông tin công khai trả về cho một đợt mở khóa học.</para>
/// </summary>
public sealed record CourseOfferingResult(Guid Id, Guid CourseId, string CourseName, string Term, DateTimeOffset StartsAt, DateTimeOffset EndsAt, int Capacity, bool IsRegistrationOpen);

/// <summary>
///     A subject or course available for student enrollment.
/// <para>VI: Môn học hoặc khóa học được mở cho học viên đăng ký.</para>
/// </summary>
public sealed record CourseResult(Guid Id, string Name, string Code, string TeacherName, string Status);
#endregion

#region Import
/// <summary>
///     Import counts and validation errors that need correction.
/// <para>VI: Kết quả nhập dữ liệu, bao gồm dòng thành công và lỗi cần sửa.</para>
/// </summary>
public sealed record ImportResult(int ImportedCount, int RejectedCount, IReadOnlyList<string> Errors);
#endregion

#region Project
/// <summary>
///     School project topic details returned to teachers and students.
/// <para>VI: Thông tin chủ đề dự án của trường trả về cho giáo viên và học viên.</para>
/// </summary>
public sealed record ProjectTopicResult(Guid Id, string Title, string Description, DateOnly? Deadline, bool IsOpen);
#endregion

#region Schedule
/// <summary>
///     A class, appointment or interview schedule entry.
/// <para>VI: Sự kiện lịch học, lịch hẹn hoặc lịch phỏng vấn.</para>
/// </summary>
public sealed record ScheduleEntryResult(
    Guid Id,
    string Title,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    string Location,
    string Category,
    string Status = "Scheduled");
#endregion

#region School
public sealed record SchoolDepartmentResult(Guid Id, Guid SchoolId, string Name, string Description, string Status);
#endregion

#region Student
/// <summary>
///     Student evaluation score and teacher feedback for a course or project.
/// <para>VI: Điểm đánh giá và phản hồi của giáo viên cho học viên trong khóa học hoặc dự án.</para>
/// </summary>
public sealed record StudentEvaluationResult(Guid Id, Guid StudentId, string StudentName, decimal Score, string Feedback, DateTimeOffset EvaluatedAt);
#endregion
