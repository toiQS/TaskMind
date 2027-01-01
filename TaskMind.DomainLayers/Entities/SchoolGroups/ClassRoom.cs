using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations.Schema;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities.AccountGroups;
using TaskMind.DomainLayers.Entities.SkillGroups;
using TaskMind.DomainLayers.Enums;
using TaskMind.DomainLayers.ObjectValues;

namespace TaskMind.DomainLayers.Entities.SchoolGroups;

    /// <summary>Lớp học phần. Người gọi truyền UserId của mình để kiểm tra quyền.</summary>
    public class ClassRoom : EntityBase
    {
        private const string Denied = "Bạn không có quyền thực hiện thao tác này.";

        public string NameRoom { get; private set; } = string.Empty;
        /// <summary>Tỷ trọng điểm dự án (%). Bằng 0 nếu môn không thuộc CNTT.</summary>
        public int ProjectWeight { get; private set; }
        public bool IsFinished { get; private set; }
        public DateTime? ProjectDueAtUtc { get; private set; }

        public Guid SubjectId { get; private set; }
        [ForeignKey(nameof(SubjectId))]
        public Subject Subject { get; private set; } = null!;

        public Guid LecturerId { get; private set; }
        [ForeignKey(nameof(LecturerId))]
        public DepartmentMember Lecturer { get; private set; } = null!;

        private readonly List<ClassRoomMember> _students = new();
        public IReadOnlyCollection<ClassRoomMember> Students => _students.AsReadOnly();
        private readonly List<StorageExam> _exams = new();
        public IReadOnlyCollection<StorageExam> Exams => _exams.AsReadOnly();
        private readonly List<StorageSubmit> _submits = new();
        public IReadOnlyCollection<StorageSubmit> Submits => _submits.AsReadOnly();
        private readonly List<SchoolProject> _projects = new();
        public IReadOnlyCollection<SchoolProject> Projects => _projects.AsReadOnly();

        private ClassRoom() { }

        internal static ClassRoom Create(Subject subject, string name, DepartmentMember lecturer, int projectWeight) =>
            new()
            {
                Subject = subject,
                SubjectId = subject.Id,
                NameRoom = name,
                Lecturer = lecturer,
                LecturerId = lecturer.Id,
                ProjectWeight = projectWeight
            };

        private bool IsSchoolOperational =>
            Subject?.SchoolDepartment?.School is { IsVerified: true, Status: EntityStatus.Active };

        private bool IsLecturer(Guid userId) =>
            IsSchoolOperational &&
            Lecturer.Status == EntityStatus.Active &&
            Lecturer.SchoolMember.Status == EntityStatus.Active &&
            Lecturer.SchoolMember.SchoolId == Subject.SchoolDepartment.SchoolId &&
            Lecturer.SchoolMember.UserId == userId;

        private ClassRoomMember? FindStudent(Guid userId) =>
            IsSchoolOperational
                ? _students.FirstOrDefault(s =>
                    s.ClassManagementMember.Status == EntityStatus.Active &&
                    s.ClassManagementMember.SchoolMember.Status == EntityStatus.Active &&
                    s.ClassManagementMember.SchoolMember.SchoolId == Subject.SchoolDepartment.SchoolId &&
                    s.ClassManagementMember.SchoolMember.UserId == userId)
                : null;

        internal ServiceResult Enroll(ClassManagementMember student, bool needsProject)
        {
            if (!IsSchoolOperational || student is null ||
                student.Status != EntityStatus.Active ||
                student.SchoolMember.Status != EntityStatus.Active ||
                student.SchoolMember.SchoolId != Subject.SchoolDepartment.SchoolId)
                return ServiceResult.Forbidden(Denied);
            if (IsFinished) return ServiceResult.Conflict("Lớp đã kết thúc.");
            if (_students.Any(s => s.ClassManagementMemberId == student.Id))
                return ServiceResult.Conflict("Sinh viên đã ở trong lớp.");
            var passed = student.Transcript.SubTables.Where(t => t.IsPassed).Select(t => t.SubjectId).ToHashSet();
            var missing = Subject.Prerequisites.Where(p => !passed.Contains(p.RequiredSubjectId)).ToList();
            if (missing.Count > 0)
                return ServiceResult.Failure("Cần đạt môn bắt buộc trước: " +
                    string.Join(", ", missing.Select(p => p.RequiredSubject.Name)) + ".");

            if (needsProject)
            {
                var project = SchoolProject.Create(Id, student, $"{Subject.Name} - {NameRoom}");
                if (!project.IsSuccess) return ServiceResult.Failure(project.Message);
                _projects.Add(project.Data!);
            }
            _students.Add(ClassRoomMember.Create(Id, student));
            MarkUpdated();
            return ServiceResult.Success();
        }

        public ServiceResult<StorageExam> CreateExam(Guid userId, string name, int weight, DateTime dueAtUtc,
            string localPath, string storagePath)
        {
            if (IsFinished || !IsLecturer(userId)) return ServiceResult<StorageExam>.Forbidden(Denied);
            if (string.IsNullOrWhiteSpace(name) || dueAtUtc <= DateTime.UtcNow)
                return ServiceResult<StorageExam>.Failure("Tên bài hoặc hạn nộp không hợp lệ.");
            if (weight < 1 || _exams.Sum(e => e.Weight) + weight + ProjectWeight > 100)
                return ServiceResult<StorageExam>.Failure("Tổng tỷ trọng không được vượt 100%.");

            var exam = StorageExam.Create(Id, name.Trim(), weight, dueAtUtc, localPath, storagePath);
            _exams.Add(exam);
            MarkUpdated();
            return ServiceResult<StorageExam>.Success(exam);
        }

        /// <summary>Sinh viên nộp bài; được nộp lại khi chưa chấm và còn hạn.</summary>
        public ServiceResult Submit(Guid userId, Guid examId, string localPath, string storagePath, DateTime nowUtc)
        {
            var student = FindStudent(userId);
            var exam = _exams.FirstOrDefault(e => e.Id == examId);
            if (IsFinished || student is null || exam is null) return ServiceResult.Forbidden(Denied);
            if (nowUtc > exam.DueAtUtc) return ServiceResult.Failure("Đã quá hạn nộp.");
            if (string.IsNullOrWhiteSpace(storagePath)) return ServiceResult.Failure("Thiếu tệp nộp.");

            var submit = _submits.FirstOrDefault(s => s.ExamId == examId &&
                s.ClassManagementMemberId == student.ClassManagementMemberId);
            if (submit is null)
                _submits.Add(StorageSubmit.Create(examId, student.ClassManagementMemberId, localPath, storagePath, nowUtc));
            else if (submit.Point is null)
                submit.Resubmit(localPath, storagePath, nowUtc);
            else
                return ServiceResult.Conflict("Bài đã được chấm.");

            return ServiceResult.Success();
        }

        public ServiceResult GradeSubmit(Guid userId, Guid submitId, double point)
        {
            var submit = _submits.FirstOrDefault(s => s.Id == submitId);
            if (IsFinished || !IsLecturer(userId) || submit is null) return ServiceResult.Forbidden(Denied);
            return submit.Grade(point);
        }

        public ServiceResult SetProjectDeadline(Guid userId, DateTime dueAtUtc)
        {
            if (IsFinished || !IsLecturer(userId) || ProjectWeight == 0) return ServiceResult.Forbidden(Denied);
            if (dueAtUtc <= DateTime.UtcNow) return ServiceResult.Failure("Hạn nộp phải ở tương lai.");
            ProjectDueAtUtc = dueAtUtc;
            MarkUpdated();
            return ServiceResult.Success();
        }

        internal void ChangeLecturer(DepartmentMember lecturer)
        {
            Lecturer = lecturer;
            LecturerId = lecturer.Id;
            MarkUpdated();
        }

        public ServiceResult SubmitProject(Guid userId, string sourcePath, DateTime nowUtc)
        {
            var student = FindStudent(userId);
            var project = _projects.FirstOrDefault(p => p.ClassManagementMemberId == student?.ClassManagementMemberId);
            if (IsFinished || project is null) return ServiceResult.Forbidden(Denied);
            if (ProjectDueAtUtc is not { } due || nowUtc > due)
                return ServiceResult.Failure("Dự án chưa mở nộp hoặc đã quá hạn.");
            return project.Submit(sourcePath, nowUtc);
        }

        public ServiceResult GradeProject(Guid userId, Guid projectId, double point)
        {
            var project = _projects.FirstOrDefault(p => p.Id == projectId);
            if (IsFinished || !IsLecturer(userId) || project is null) return ServiceResult.Forbidden(Denied);
            return project.Grade(point);
        }

        /// <summary>Kết thúc lớp và đẩy điểm vào bảng điểm. Bài không nộp tính 0.</summary>
        public ServiceResult Finish(Guid userId, DateTime nowUtc)
        {
            if (IsFinished || !IsLecturer(userId)) return ServiceResult.Forbidden(Denied);
            if (_exams.Sum(e => e.Weight) + ProjectWeight != 100)
                return ServiceResult.Failure("Tổng tỷ trọng bài kiểm và dự án phải bằng 100%.");
            if (_exams.Any(e => e.DueAtUtc > nowUtc && _students.Any(s => !_submits.Any(x =>
                    x.ExamId == e.Id && x.ClassManagementMemberId == s.ClassManagementMemberId))))
                return ServiceResult.Conflict("Còn bài chưa đến hạn nộp.");
            if (_projects.Any(p => p.SubmittedAtUtc is null) && (ProjectDueAtUtc is not { } due || nowUtc <= due))
                return ServiceResult.Conflict("Dự án môn học chưa đến hạn nộp.");
            if (_submits.Any(s => s.Point is null) ||
                _projects.Any(p => p.SubmittedAtUtc is not null && p.Point is null))
                return ServiceResult.Conflict("Còn bài chưa chấm.");

            foreach (var student in _students)
            {
                var table = student.ClassManagementMember.Transcript.AddSubTable(SubjectId, Id);
                foreach (var exam in _exams)
                {
                    var point = _submits.FirstOrDefault(s => s.ExamId == exam.Id &&
                        s.ClassManagementMemberId == student.ClassManagementMemberId)?.Point ?? 0;
                    table.AddRow(exam.Name, exam.Id, null, point, exam.Weight);
                }
                var project = _projects.FirstOrDefault(p => p.ClassManagementMemberId == student.ClassManagementMemberId);
                if (project is not null)
                {
                    table.AddRow("Dự án môn học", null, project.Id, project.Point ?? 0, ProjectWeight);
                    // Môn CNTT: không nộp dự án thì rớt môn
                    if (project.SubmittedAtUtc is null) table.MarkFailed();
                    project.Close();
                }
            }

            IsFinished = true;
            MarkUpdated();
            return ServiceResult.Success();
        }

        /// <summary>
        /// Gọi sau Finish cho từng sinh viên: nếu đạt môn thì cập nhật kỹ năng vào tài khoản.
        /// Mỗi bảng điểm chỉ được áp dụng một lần.
        /// </summary>
        public ServiceResult RecordResult(User trainee) =>
            RecordResult(trainee, SubjectSkillHierarchy());

        public ServiceResult RecordResult(User trainee, IReadOnlyDictionary<Guid, Skill> skills)
        {
            if (!IsFinished) return ServiceResult.Conflict("Lớp chưa kết thúc.");
            var student = trainee is null ? null : FindStudent(trainee.Id);
            if (student is null) return ServiceResult.NotFound("Người này không thuộc lớp.");
            var table = student.ClassManagementMember.Transcript.SubTables
                .FirstOrDefault(t => t.ClassRoomId == Id);
            if (table is null) return ServiceResult.NotFound("Chưa có bảng điểm.");
            if (!table.IsPassed) return ServiceResult.Failure("Sinh viên chưa đạt môn.");
            if (table.IsSkillApplied) return ServiceResult.Conflict("Kết quả đã được áp dụng.");

            var result = trainee!.ApplySubjectSkill(Subject.Skill, Subject.TargetLevel, skills);
            if (result.IsSuccess) table.MarkSkillApplied();
            return result;
        }

        private IReadOnlyDictionary<Guid, Skill> SubjectSkillHierarchy()
        {
            var skills = new Dictionary<Guid, Skill>();
            var current = Subject.Skill;
            while (skills.TryAdd(current.Id, current) && current.ParentSkillId is { } parentId)
            {
                if (current.ParentSkill is not { } parent || parent.Id != parentId) break;
                current = parent;
            }
            return skills;
        }
    }
