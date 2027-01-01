using System.ComponentModel.DataAnnotations.Schema;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities.AccountGroups;
using TaskMind.DomainLayers.Entities.AssessmentGroups;
using TaskMind.DomainLayers.Entities.ProjectGroups;
using TaskMind.DomainLayers.Entities.SkillGroups;
using TaskMind.DomainLayers.Enums;
using TaskMind.DomainLayers.ObjectValues;

namespace TaskMind.DomainLayers.Entities.CompanyGroups;

    /// <summary>Quyền đào tạo trong công ty: kiểm tra vai trò rồi gọi vào CompanyTrainingCourse.</summary>
    public static class CompanyTraining
    {
        private const string Denied = "Bạn không có quyền thực hiện thao tác này.";

        private static bool BelongsTo(CompanyTrainingCourse course, Company company) =>
            course is not null && company is not null &&
            course.CompanyId == company.Id;

        private static bool IsTrainerOf(Company company, CompanyTrainingCourse course, Guid userId) =>
            BelongsTo(course, company) && course.TrainerUserId == userId &&
            company.CanTrain(userId);

        private static bool IsAdminOf(Company company, CompanyTrainingCourse course, Guid userId) =>
            BelongsTo(course, company) && company.CanApproveTraining(userId);

        private static ServiceResult IfTrainer(Company company, CompanyTrainingCourse course, Guid userId,
            Func<ServiceResult> action) =>
            IsTrainerOf(company, course, userId) ? action() : ServiceResult.Forbidden(Denied);

        private static ServiceResult IfAdmin(Company company, CompanyTrainingCourse course, Guid userId,
            Func<ServiceResult> action) =>
            IsAdminOf(company, course, userId) ? action() : ServiceResult.Forbidden(Denied);

        #region Trainer
        public static ServiceResult<CompanyTrainingCourse> CreateCourse(Company company, Guid trainerUserId, Skill skill,
            SkillLevel targetLevel, string title, string content, DateTime dueAtUtc)
        {
            if (company is null || !company.CanTrain(trainerUserId))
                return ServiceResult<CompanyTrainingCourse>.Failure(Denied);
            return CompanyTrainingCourse.Create(company.Id, trainerUserId, skill,
                targetLevel, title, content, dueAtUtc);
        }

        public static ServiceResult UpdateCourse(Company company, CompanyTrainingCourse course, Guid userId,
            string title, string content, DateTime dueAtUtc) =>
            IfTrainer(company, course, userId, () => course.Update(title, content, dueAtUtc));

        public static ServiceResult SubmitCourse(Company company, CompanyTrainingCourse course, Guid userId) =>
            IfTrainer(company, course, userId, course.SubmitForApproval);

        public static ServiceResult AddLesson(Company company, CompanyTrainingCourse course, Guid userId,
            string title, string content, string? fileId = null) =>
            IfTrainer(company, course, userId, () => course.AddLesson(title, content, fileId));

        public static ServiceResult RemoveLesson(Company company, CompanyTrainingCourse course, Guid userId,
            Guid lessonId) =>
            IfTrainer(company, course, userId, () => course.RemoveLesson(lessonId));

        public static ServiceResult<TestPaper> AddTest(Company company, CompanyTrainingCourse course, Guid userId,
            Skill skill, string title, int durationMinutes, decimal passPercent, bool isFinal) =>
            IsTrainerOf(company, course, userId)
                ? course.AddTest(skill, title, durationMinutes, passPercent, isFinal)
                : ServiceResult<TestPaper>.Failure(Denied);

        public static ServiceResult<TestPaper> ReplaceTest(Company company, CompanyTrainingCourse course, Guid userId,
            Guid testPaperId, Skill skill, string title, int durationMinutes, decimal passPercent) =>
            IsTrainerOf(company, course, userId)
                ? course.ReplaceTest(testPaperId, skill, title, durationMinutes, passPercent)
                : ServiceResult<TestPaper>.Failure(Denied);

        public static ServiceResult AddQuestion(Company company, CompanyTrainingCourse course, Guid userId,
            Guid testPaperId, string content, QuestionType type, decimal points,
            IReadOnlyCollection<(string Content, bool IsCorrect)>? options = null) =>
            IfTrainer(company, course, userId,
                () => course.AddQuestion(testPaperId, content, type, points, options));

        public static ServiceResult RemoveQuestion(Company company, CompanyTrainingCourse course, Guid userId,
            Guid testPaperId, Guid questionId) =>
            IfTrainer(company, course, userId, () => course.RemoveQuestion(testPaperId, questionId));

        public static ServiceResult Grade(Company company, CompanyTrainingCourse course, Guid userId, User trainee,
            Guid testPaperId, Guid questionId, decimal score) =>
            IfTrainer(company, course, userId, () => course.Grade(trainee, testPaperId, questionId, score));

        public static ServiceResult CloseCourse(Company company, CompanyTrainingCourse course, Guid userId) =>
            IfTrainer(company, course, userId, () =>
            {
                var canClose = course.CanClose();
                if (!canClose.IsSuccess) return canClose;

                var ended = EndProjects(company, course, userId, ProjectStatus.Completed);
                return ended.IsSuccess ? course.Close() : ended;
            });

        private static ServiceResult EndProjects(Company company, CompanyTrainingCourse course, Guid trainerUserId,
            ProjectStatus status)
        {
            if (status is not (ProjectStatus.Completed or ProjectStatus.Cancelled))
                return ServiceResult.Failure("Trạng thái kết thúc dự án không hợp lệ.");

            var trainer = company.Members.FirstOrDefault(m =>
                m.UserId == trainerUserId && m.Status == EntityStatus.Active);

            var projects = new List<CompanyProject>();
            foreach (var projectId in course.Enrollments.Select(e => e.CompanyProjectId)
                         .OfType<Guid>().Distinct())
            {
                var project = company.Projects.FirstOrDefault(p => p.Id == projectId &&
                    p.Status == EntityStatus.Active);
                if (project is null)
                    return ServiceResult.NotFound("Không tìm thấy dự án của học viên.");

                var current = project.Project.ProjectStatus;
                if (current is ProjectStatus.Completed or ProjectStatus.Cancelled) continue;
                if (trainer is null || !company.IsActiveMember(trainerUserId))
                    return ServiceResult.Forbidden(Denied);
                if (!project.Members.Any(m => m.IsActive && m.CompanyMemberId == trainer.Id &&
                        m.Role is (ProjectRole.Owner or ProjectRole.ProjectManager)))
                    return ServiceResult.Forbidden(Denied);

                if (status == ProjectStatus.Completed)
                {
                    if (current is not (ProjectStatus.Pending or ProjectStatus.InProgress or ProjectStatus.Paused))
                        return ServiceResult.Conflict("Trạng thái dự án không thể hoàn tất.");
                    if (project.IsOutsourced && project.Project.Milestones.Any(m => !project.IsAccepted(m.Id)))
                        return ServiceResult.Conflict("Chủ sản phẩm chưa nghiệm thu hết các mốc.");
                }
                else if (current is not (ProjectStatus.Pending or ProjectStatus.InProgress or ProjectStatus.Paused))
                {
                    return ServiceResult.Conflict("Trạng thái dự án không thể hủy.");
                }

                projects.Add(project);
            }

            foreach (var project in projects)
            {
                if (status == ProjectStatus.Completed &&
                    project.Project.ProjectStatus is ProjectStatus.Pending or ProjectStatus.Paused)
                {
                    var resumed = company.ChangeProjectStatus(trainerUserId, project.Id, ProjectStatus.InProgress);
                    if (!resumed.IsSuccess) return resumed;
                }

                var result = company.ChangeProjectStatus(trainerUserId, project.Id, status);
                if (!result.IsSuccess) return result;
            }
            return ServiceResult.Success();
        }
        #endregion

        #region Owner/Admin
        /// <summary>Duyệt khóa và chọn nơi lưu mã nguồn. Dự án được tạo khi ghi danh.</summary>
        public static ServiceResult ApproveCourse(Company company, CompanyTrainingCourse course, Guid userId,
            ProjectStorageProvider provider, string storageRootRef) =>
            IfAdmin(company, course, userId, () =>
            {
                if (!Enum.IsDefined(provider) || string.IsNullOrWhiteSpace(storageRootRef))
                    return ServiceResult.Failure("Thông tin kho không hợp lệ.");
                var result = course.Approve();
                if (result.IsSuccess) course.SetStorage(provider, storageRootRef.Trim());
                return result;
            });

        public static ServiceResult ReturnCourse(Company company, CompanyTrainingCourse course, Guid userId,
            string reason) =>
            IfAdmin(company, course, userId, () => course.Return(reason));

        public static ServiceResult ApproveProgram(Company company, CompanyTrainingProgram program,
            Guid userId, int sequenceNumber)
        {
            if (company is null || program is null || program.CompanyId != company.Id)
                return ServiceResult.NotFound("Không tìm thấy chương trình đào tạo.");
            return company.CanUserApproveTraining(userId)
                ? program.Approve(userId, sequenceNumber)
                : ServiceResult.Forbidden(Denied);
        }

        public static ServiceResult RejectProgram(Company company, CompanyTrainingProgram program,
            Guid userId, string reason)
        {
            if (company is null || program is null || program.CompanyId != company.Id)
                return ServiceResult.NotFound("Không tìm thấy chương trình đào tạo.");
            return company.CanUserApproveTraining(userId)
                ? program.Reject(userId, reason)
                : ServiceResult.Forbidden(Denied);
        }

        public static ServiceResult CancelCourse(Company company, CompanyTrainingCourse course, Guid userId) =>
            IfAdmin(company, course, userId, () =>
            {
                var canCancel = course.CanCancel();
                if (!canCancel.IsSuccess) return canCancel;

                var ended = EndProjects(company, course, course.TrainerUserId, ProjectStatus.Cancelled);
                return ended.IsSuccess ? course.Cancel() : ended;
            });

        public static ServiceResult AssignTrainer(Company company, CompanyTrainingCourse course, Guid userId,
            Guid newTrainerUserId) =>
            IfAdmin(company, course, userId, () =>
            {
                if (!company.CanTrain(newTrainerUserId))
                    return ServiceResult.Failure("Người nhận phải là Trainer của công ty.");

                var oldTrainerUserId = course.TrainerUserId;
                if (oldTrainerUserId == newTrainerUserId)
                    return ServiceResult.Conflict("Người này đang phụ trách khóa.");

                var result = course.ChangeTrainer(newTrainerUserId);
                if (!result.IsSuccess) return result;
                foreach (var projectId in course.Enrollments.Select(e => e.CompanyProjectId).OfType<Guid>())
                {
                    var moved = HandOverProject(company, projectId, oldTrainerUserId, newTrainerUserId);
                    if (!moved.IsSuccess) return moved;
                }
                return result;
            });

        private static ServiceResult HandOverProject(Company company, Guid projectId, Guid fromUserId, Guid toUserId)
        {
            var added = company.AddTrainingMentor(projectId, toUserId);
            if (!added.IsSuccess) return added;

            var from = FindProjectMember(company, projectId, fromUserId)!;
            var to = FindProjectMember(company, projectId, toUserId)!;
            var changed = company.ChangeProjectOwner(fromUserId, projectId, to.Id);
            return changed.IsSuccess ? company.RemoveProjectMember(toUserId, projectId, from.Id) : changed;
        }

        private static CompanyProjectMember? FindProjectMember(Company company, Guid projectId, Guid userId)
        {
            var member = company.Members.FirstOrDefault(m => m.UserId == userId);
            return company.Projects.FirstOrDefault(p => p.Id == projectId)?.Members
                .FirstOrDefault(m => m.IsActive && m.CompanyMemberId == member?.Id);
        }
        #endregion

        #region ghi danh
        /// <summary>Trainer phụ trách hoặc HR ghi danh thành viên công ty.</summary>
        public static ServiceResult Enroll(Company company, CompanyTrainingCourse course, Guid actorUserId,
            User trainee, DateTime nowUtc)
        {
            if (!BelongsTo(course, company) ||
                !(IsTrainerOf(company, course, actorUserId) || company.CanManageHr(actorUserId)))
                return ServiceResult.Forbidden(Denied);
            if (trainee is null || !company.IsWorkingMember(trainee.Id))
                return ServiceResult.Failure("Học viên phải là thành viên đang hoạt động của công ty.");
            var result = course.Enroll(trainee, nowUtc);
            if (!result.IsSuccess) return result;

            var project = company.CreateTrainingProject(course.TrainerUserId, trainee.Id,
                $"Training: {course.Title}", course.StorageProvider,
                $"{course.StorageRootRef}/{course.Id:N}/{trainee.Id:N}");
            if (!project.IsSuccess) return ServiceResult.Failure(project.Message);

            course.AttachProject(trainee.Id, project.Data!.Id);
            return result;
        }
        #endregion

        #region mã nguồn học viên
        /// <summary>Học viên commit vào dự án training của riêng mình.</summary>
        public static ServiceResult<ProjectRevision> CommitCode(Company company, CompanyTrainingCourse course,
            Guid traineeUserId, Guid? expectedParentId, string message, IReadOnlyCollection<RevisionFile> files)
        {
            if (!BelongsTo(course, company) || course.Progress != CourseStatus.Open ||
                course.ProjectOf(traineeUserId) is not { } projectId)
                return ServiceResult<ProjectRevision>.Failure(Denied);
            return company.Commit(traineeUserId, projectId, expectedParentId, message, files);
        }
        #endregion

        #region thay đổi nhân sự
        // Gọi qua đây thay vì gọi thẳng Company để không bỏ rơi khóa đang phụ trách.
        // courses: các khóa chưa kết thúc của công ty.
        public static ServiceResult AssignPosition(Company company, IEnumerable<CompanyTrainingCourse> courses,
            Guid actorUserId, Guid userId, Enum position) =>
            IsResponsible(company, courses, userId)
                ? NeedHandover()
                : company.AssignPosition(actorUserId, userId, position);

        public static ServiceResult RemoveFromDepartment(Company company, IEnumerable<CompanyTrainingCourse> courses,
            Guid actorUserId, Guid userId) =>
            IsResponsible(company, courses, userId)
                ? NeedHandover()
                : company.RemoveFromDepartment(actorUserId, userId);

        public static ServiceResult RemoveMember(Company company, IEnumerable<CompanyTrainingCourse> courses,
            Guid actorUserId, Guid userId) =>
            IsResponsible(company, courses, userId) ? NeedHandover() : company.RemoveMember(actorUserId, userId);

        public static ServiceResult LeaveCompany(Company company, IEnumerable<CompanyTrainingCourse> courses,
            Guid userId) =>
            IsResponsible(company, courses, userId) ? NeedHandover() : company.LeaveCompany(userId);

        private static bool IsResponsible(Company company, IEnumerable<CompanyTrainingCourse> courses, Guid userId) =>
            courses.Any(c => BelongsTo(c, company) && !c.IsFinished && c.TrainerUserId == userId);

        private static ServiceResult NeedHandover() => ServiceResult.Conflict("Cần bàn giao khóa đào tạo trước.");
        #endregion
    }
