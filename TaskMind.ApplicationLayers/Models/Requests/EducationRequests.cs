using TaskMind.ApplicationLayers.Models.Dtos;
using TaskMind.ApplicationLayers.Models.Results;

namespace TaskMind.ApplicationLayers.Models.Requests;

#region Class
/// <summary>
///     Fields used to create or update a school class.
/// <para>VI: Tạo hoặc cập nhật lớp học.</para>
/// </summary>
public sealed record ClassRequest(string Name, string? Description, Guid? TeacherId);
#endregion

#region Course
/// <summary>
///     Course offering schedule and enrollment window for a term.
/// <para>VI: Lịch mở khóa học và khoảng thời gian ghi danh trong học kỳ.</para>
/// </summary>
public sealed record CourseOfferingRequest(Guid CourseId, string Term, DateTimeOffset StartsAt, DateTimeOffset EndsAt, int Capacity);

/// <summary>
///     Opens or closes registration for a course offering.
/// <para>VI: Thay đổi trạng thái mở đăng ký của đợt khóa học.</para>
/// </summary>
public sealed record CourseRegistrationRequest(bool IsOpen);

/// <summary>
///     Fields used to create or update a course.
/// <para>VI: Tạo hoặc chỉnh sửa khóa học.</para>
/// </summary>
public sealed record CourseRequest(string Name, string Code, string Description, Guid? TeacherId);

/// <summary>
///     Identifier of the teacher assigned to a course.
/// <para>VI: Mã giáo viên được phân công cho khóa học.</para>
/// </summary>
public sealed record CourseTeacherRequest(Guid TeacherId);
#endregion

#region Import
/// <summary>
///     External-storage upload reference used to import students, subjects or other school data.
/// <para>VI: Thông tin nhập danh sách học viên/môn học từ tệp.</para>
/// </summary>
public sealed record ImportRequest(string FileName, string ContentType, string StorageReference);
#endregion

#region Project
/// <summary>
///     School project topic details, deadline and enrollment state.
/// <para>VI: Thông tin chủ đề dự án trường học, hạn chót và trạng thái đăng ký.</para>
/// </summary>
public sealed record ProjectTopicRequest(string Title, string Description, DateOnly? Deadline, bool IsOpen);

public sealed record SetSchoolProjectTopicOpenRequest(bool IsOpen);

public sealed record SubmitSchoolProjectTeamRequest(
    Guid ClassRoomId,
    string Title,
    string Description,
    IReadOnlyList<Guid> MemberUserIds);
#endregion

#region Schedule
/// <summary>
///     Fields used to create or update a schedule entry.
/// <para>VI: Tạo hoặc cập nhật một sự kiện lịch.</para>
/// </summary>
public sealed record ScheduleEntryRequest(string Title, DateTimeOffset StartsAt, DateTimeOffset EndsAt, string Location, string Category, Guid? RelatedEntityId);
#endregion

#region Student
/// <summary>
///     Student identifier supplied when enrolling in a course.
/// <para>VI: Mã học viên được cung cấp khi ghi danh vào khóa học.</para>
/// </summary>
public sealed record StudentEnrollmentRequest(Guid StudentId);

/// <summary>
///     Evaluates a student against class or project criteria.
/// <para>VI: Đánh giá học viên theo tiêu chí của lớp học hoặc dự án.</para>
/// </summary>
public sealed record StudentEvaluationRequest(Guid StudentId, string Criteria, decimal Score, string Feedback);
#endregion
