using TaskMind.DomainLayer.TaskMind.Domain.Commons.Cores;
using TaskMind.DomainLayer.TaskMind.Domain.Commons.Result;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.DomainLayer.TaskMind.Domain.Entities;

public sealed class CourseOffering : AggregateRoot
{
    public Guid CourseId { get; private set; }
    [System.ComponentModel.DataAnnotations.Schema.ForeignKey(nameof(CourseId))]
    public Course Course { get; private set; } = null!;
    public Guid SchoolId { get; private set; }
    [System.ComponentModel.DataAnnotations.Schema.ForeignKey(nameof(SchoolId))]
    public School School { get; private set; } = null!;
    public Guid TeacherId { get; private set; }
    [System.ComponentModel.DataAnnotations.Schema.ForeignKey(nameof(TeacherId))]
    public Teacher Teacher { get; private set; } = null!;
    public CourseScheduleDays ScheduleDays { get; private set; }
    public TimeOnly StartTime { get; private set; }
    public TimeOnly EndTime { get; private set; }
    public string Location { get; private set; } = string.Empty;
    public int Capacity { get; private set; }
    public bool IsRegistrationOpen { get; private set; }

    private readonly List<CourseOfferingEnrollment> _enrollments = new();
    public IReadOnlyCollection<CourseOfferingEnrollment> Enrollments => _enrollments.AsReadOnly();

    private CourseOffering() { }

    private CourseOffering(
        Guid courseId,
        Guid schoolId,
        Guid teacherId,
        CourseScheduleDays scheduleDays,
        TimeOnly startTime,
        TimeOnly endTime,
        string location,
        int capacity)
    {
        CourseId = courseId;
        SchoolId = schoolId;
        TeacherId = teacherId;
        ScheduleDays = scheduleDays;
        StartTime = startTime;
        EndTime = endTime;
        Location = location.Trim();
        Capacity = capacity;
    }

    public static Result<CourseOffering> Create(
        Course course,
        Teacher teacher,
        CourseScheduleDays scheduleDays,
        TimeOnly startTime,
        TimeOnly endTime,
        string location,
        int capacity)
    {
        if (course is null || course.Id == Guid.Empty || course.Status != EntityStatus.Active)
            return Result<CourseOffering>.Failure("Môn học không hợp lệ hoặc đã ngừng hoạt động.");
        if (teacher is null || teacher.Id == Guid.Empty || !teacher.IsActive ||
            teacher.SchoolId != course.SchoolId)
            return Result<CourseOffering>.Failure("Giảng viên phải đang hoạt động và thuộc cùng cơ sở đào tạo.");
        if (!IsValidSchedule(scheduleDays, startTime, endTime))
            return Result<CourseOffering>.Failure("Ngày hoặc khung giờ học không hợp lệ.");
        if (string.IsNullOrWhiteSpace(location) || location.Length > 200)
            return Result<CourseOffering>.Failure("Địa điểm học bắt buộc và tối đa 200 ký tự.");
        if (capacity <= 0)
            return Result<CourseOffering>.Failure("Sức chứa lớp học phải lớn hơn 0.");

        return Result<CourseOffering>.Success(new CourseOffering(
            course.Id, course.SchoolId, teacher.Id, scheduleDays,
            startTime, endTime, location, capacity));
    }

    public Result UpdateSchedule(
        CourseScheduleDays scheduleDays,
        TimeOnly startTime,
        TimeOnly endTime,
        string location,
        int capacity)
    {
        if (!IsValidSchedule(scheduleDays, startTime, endTime))
            return Result.Failure("Ngày hoặc khung giờ học không hợp lệ.");
        if (string.IsNullOrWhiteSpace(location) || location.Length > 200)
            return Result.Failure("Địa điểm học bắt buộc và tối đa 200 ký tự.");
        if (capacity <= 0 || capacity < _enrollments.Count)
            return Result.Failure("Sức chứa phải lớn hơn 0 và không thấp hơn số học viên đã ghi danh.");

        ScheduleDays = scheduleDays;
        StartTime = startTime;
        EndTime = endTime;
        Location = location.Trim();
        Capacity = capacity;
        return Result.Success();
    }

    public Result SetRegistrationOpen(bool isOpen)
    {
        if (isOpen && _enrollments.Count >= Capacity)
            return Result.Failure("Không thể mở đăng ký khi lớp đã đủ sức chứa.");
        IsRegistrationOpen = isOpen;
        return Result.Success();
    }

    public Result Enroll(Student student)
    {
        if (!IsRegistrationOpen)
            return Result.Failure("Lớp học chưa mở đăng ký.");
        if (student is null || student.Id == Guid.Empty || !student.IsActive || student.SchoolId != SchoolId)
            return Result.Failure("Học viên phải đang hoạt động và thuộc cùng cơ sở đào tạo.");
        if (_enrollments.Any(item => item.StudentId == student.Id))
            return Result.Failure("Học viên đã ghi danh vào lớp này.");
        if (_enrollments.Count >= Capacity)
            return Result.Failure("Lớp học đã đủ sức chứa.");

        _enrollments.Add(CourseOfferingEnrollment.Create(Id, student.Id));
        return Result.Success();
    }

    public Result Withdraw(Guid studentId)
    {
        if (_enrollments.RemoveAll(item => item.StudentId == studentId) == 0)
            return Result.Failure("Không tìm thấy học viên trong lớp.");
        return Result.Success();
    }

    public bool ConflictsWith(CourseOffering other)
    {
        ArgumentNullException.ThrowIfNull(other);
        var overlapsInTime = StartTime < other.EndTime && other.StartTime < EndTime;
        var overlapsInPlace = TeacherId == other.TeacherId ||
            string.Equals(Location, other.Location, StringComparison.OrdinalIgnoreCase);
        return SchoolId == other.SchoolId &&
               (ScheduleDays & other.ScheduleDays) != 0 &&
               overlapsInTime &&
               overlapsInPlace;
    }

    private static bool IsValidSchedule(
        CourseScheduleDays days,
        TimeOnly startTime,
        TimeOnly endTime) =>
        days != CourseScheduleDays.None &&
        (days & ~CourseScheduleDays.All) == 0 &&
        startTime < endTime;
}

public sealed class CourseOfferingEnrollment
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid CourseOfferingId { get; private set; }
    public Guid StudentId { get; private set; }
    [System.ComponentModel.DataAnnotations.Schema.ForeignKey(nameof(StudentId))]
    public Student Student { get; private set; } = null!;

    private CourseOfferingEnrollment() { }

    private CourseOfferingEnrollment(Guid courseOfferingId, Guid studentId)
    {
        CourseOfferingId = courseOfferingId;
        StudentId = studentId;
    }

    internal static CourseOfferingEnrollment Create(Guid courseOfferingId, Guid studentId) =>
        new(courseOfferingId, studentId);
}
