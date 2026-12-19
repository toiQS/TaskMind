using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations.Schema;
using TaskMind.DomainLayer.TaskMind.Domain.Commons.Cores;
using TaskMind.DomainLayer.TaskMind.Domain.Commons.Result;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.DomainLayer.TaskMind.Domain.Entities
{
    /// <summary>
    /// Aggregate Root Course (mục 4.10 - Quản lý khoá học) [MỚI]. Gắn với một School và một Teacher
    /// phụ trách; tận dụng Status có sẵn từ EntityBase (UpdateStatus) cho trạng thái khoá học.
    /// </summary>
    [Index(nameof(SchoolId), nameof(TeacherId))]
    public class Course : AggregateRoot
    {
        public Guid TeacherId { get; private set; }
        [System.ComponentModel.DataAnnotations.Schema.ForeignKey(nameof(TeacherId))]
        public Teacher Teacher { get; private set; } = null!;
        public Guid SchoolId { get; private set; }
        [System.ComponentModel.DataAnnotations.Schema.ForeignKey(nameof(SchoolId))]
        public School School { get; private set; } = null!;

        private readonly List<CourseStudent> _students = new();
        public IReadOnlyCollection<CourseStudent> Students => _students.AsReadOnly();
        [NotMapped]
        public IReadOnlyCollection<Guid> StudentIds => _students.Select(student => student.StudentId).ToArray();

        private Course() { }

        private Course(string name, Guid teacherId, Guid schoolId)
        {
            SetName(name);
            TeacherId = teacherId;
            SchoolId = schoolId;
        }

        public static Result<Course> Create(string name, Teacher teacher, School school)
        {
            if (string.IsNullOrWhiteSpace(name))
                return Result<Course>.Failure("Tên khoá học không được để trống.");
            if (teacher is null || teacher.Id == Guid.Empty || !teacher.IsActive)
                return Result<Course>.Failure("Giảng viên không hợp lệ hoặc đã ngừng hoạt động.");
            if (school is null || school.Id == Guid.Empty || school.Status != EntityStatus.Active)
                return Result<Course>.Failure("Cơ sở đào tạo không hợp lệ hoặc chưa hoạt động.");
            if (teacher.SchoolId != school.Id)
                return Result<Course>.Failure("Giảng viên phải thuộc cơ sở đào tạo của khoá học.");

            return Result<Course>.Success(new Course(name.Trim(), teacher.Id, school.Id));
        }

        public Result UpdateDetails(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return Result.Failure("Tên khoá học không được để trống.");
            SetName(name.Trim());
            return Result.Success();
        }

        public Result AssignTeacher(Teacher teacher)
        {
            if (teacher is null || teacher.Id == Guid.Empty || !teacher.IsActive)
                return Result.Failure("Giảng viên không hợp lệ hoặc đã ngừng hoạt động.");
            if (teacher.SchoolId != SchoolId)
                return Result.Failure("Giảng viên phải thuộc cơ sở đào tạo của khoá học.");

            TeacherId = teacher.Id;
            return Result.Success();
        }

        public Result AddStudent(Student student)
        {
            if (student is null || student.Id == Guid.Empty || !student.IsActive)
                return Result.Failure("Học viên không hợp lệ hoặc đã ngừng hoạt động.");
            if (student.SchoolId != SchoolId)
                return Result.Failure("Học viên phải thuộc cơ sở đào tạo của khoá học.");
            if (_students.Any(item => item.StudentId == student.Id))
                return Result.Failure("Học viên đã có trong khoá học.");
            _students.Add(CourseStudent.Create(student.Id));
            return Result.Success();
        }

        public Result RemoveStudent(Guid studentAccountId)
        {
            if (_students.RemoveAll(student => student.StudentId == studentAccountId) == 0)
                return Result.Failure("Không tìm thấy học viên trong khoá học.");
            return Result.Success();
        }
    }

    public sealed class CourseStudent
    {
        public Guid StudentId { get; private set; }
        [System.ComponentModel.DataAnnotations.Schema.ForeignKey(nameof(StudentId))]
        public Student Student { get; private set; } = null!;

        private CourseStudent() { }

        private CourseStudent(Guid studentId) => StudentId = studentId;

        internal static CourseStudent Create(Guid studentId) => new(studentId);
    }
}
