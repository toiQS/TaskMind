using System.ComponentModel.DataAnnotations.Schema;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities.AccountGroups;
using TaskMind.DomainLayers.Enums;
using TaskMind.DomainLayers.ObjectValues;

namespace TaskMind.DomainLayers.Entities;

    /// <summary>Tin tuyển dụng, là gốc quản lý hồ sơ ứng tuyển.</summary>
    public partial class JobPosting : EntityBase
    {
        public Guid CompanyId { get; private set; }
        public string Title { get; private set; } = string.Empty;
        public string Description { get; private set; } = string.Empty;
        public EmploymentType EmploymentType { get; private set; }
        public int Openings { get; private set; }
        public DateTime ClosesAtUtc { get; private set; }
        public JobPostingStatus Progress { get; private set; }
        public DepartmentType? Department { get; private set; }
        public int? PositionCode { get; private set; }

        internal void SetPosition(DepartmentType department, int positionCode)
        {
            Department = department;
            PositionCode = positionCode;
        }

        private readonly List<JobApplication> _applications = new();
        public IReadOnlyCollection<JobApplication> Applications => _applications.AsReadOnly();

        private JobPosting() { }

        internal static ServiceResult<JobPosting> Create(Guid companyId, string title, string description,
            EmploymentType type, int openings, DateTime closesAtUtc)
        {
            if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(description))
                return ServiceResult<JobPosting>.Failure("Tiêu đề và mô tả không được để trống.");
            if (!Enum.IsDefined(type) || openings <= 0)
                return ServiceResult<JobPosting>.Failure("Loại hình hoặc số lượng tuyển không hợp lệ.");
            if (closesAtUtc <= DateTime.UtcNow)
                return ServiceResult<JobPosting>.Failure("Hạn nộp phải ở tương lai.");

            return ServiceResult<JobPosting>.Success(new JobPosting
            {
                CompanyId = companyId,
                Title = title.Trim(),
                Description = description.Trim(),
                EmploymentType = type,
                Openings = openings,
                ClosesAtUtc = closesAtUtc
            });
        }

        internal ServiceResult Publish()
        {
            var check = CheckTransparency();
            return check.IsSuccess ? Move(Progress == JobPostingStatus.Draft, JobPostingStatus.Open) : check;
        }
        internal ServiceResult Close() => Move(Progress == JobPostingStatus.Open, JobPostingStatus.Closed);
        internal ServiceResult Cancel()
        {
            var result = Move(Progress is JobPostingStatus.Draft or JobPostingStatus.Open,
                JobPostingStatus.Cancelled);
            if (result.IsSuccess) CancelOpenInterviews();
            return result;
        }

        #region thao tác của ứng viên
        public ServiceResult<JobApplication> Apply(User candidate, string? cvFileId, DateTime nowUtc)
        {
            if (candidate is null || candidate.Status != EntityStatus.Active)
                return ServiceResult<JobApplication>.Forbidden("Tài khoản không hoạt động.");
            if (Progress != JobPostingStatus.Open || nowUtc > ClosesAtUtc)
                return ServiceResult<JobApplication>.Failure("Tin không còn nhận hồ sơ.");
            if (_applications.Any(a => a.UserId == candidate.Id && a.Progress != ApplicationStatus.Withdrawn))
                return ServiceResult<JobApplication>.Failure("Bạn đã ứng tuyển vị trí này.");

            var application = JobApplication.Create(Id, candidate.Id, cvFileId, nowUtc);
            _applications.Add(application);
            return ServiceResult<JobApplication>.Success(application);
        }

        /// <param name="busy">Các lịch đã xác nhận của ứng viên và người phỏng vấn.</param>
        public ServiceResult ConfirmInterview(Guid candidateUserId, Guid applicationId, Guid interviewId,
            DateTime slotUtc, IEnumerable<Interview> busy, DateTime nowUtc) =>
            AsCandidate(candidateUserId, applicationId,
                a => a.FindInterview(interviewId)?.Confirm(slotUtc, busy, nowUtc) ?? InterviewNotFound());

        public ServiceResult DeclineInterview(Guid candidateUserId, Guid applicationId, Guid interviewId,
            string? reason) =>
            AsCandidate(candidateUserId, applicationId,
                a => a.FindInterview(interviewId)?.Decline(reason) ?? InterviewNotFound());

        public ServiceResult RespondToOffer(Guid candidateUserId, Guid applicationId, bool accept) =>
            AsCandidate(candidateUserId, applicationId, a =>
            {
                if (accept && _applications.Count(x => x.Progress is ApplicationStatus.OfferAccepted
                        or ApplicationStatus.Hired) >= Openings)
                    return ServiceResult.Conflict("Vị trí đã đủ người.");
                var result = a.Respond(accept);
                if (result.IsSuccess && accept) MarkUpdated();
                return result;
            });

        public ServiceResult Withdraw(Guid candidateUserId, Guid applicationId)
        {
            var application = FindApplication(applicationId);
            if (application is null || application.UserId != candidateUserId)
                return ServiceResult.Forbidden("Bạn không có quyền với hồ sơ này.");
            return Progress == JobPostingStatus.Cancelled
                ? application.Withdraw()
                : OnApplication(applicationId, a => a.Withdraw());
        }
        #endregion

        #region thao tác của công ty (gọi qua Recruitment)
        internal ServiceResult Invite(Guid applicationId, Guid interviewerUserId, InterviewMode mode,
            string location, IReadOnlyCollection<DateTime> slotsUtc, int durationMinutes, DateTime nowUtc) =>
            OnApplication(applicationId,
                a => a.Invite(interviewerUserId, mode, location, slotsUtc, durationMinutes, nowUtc));

        internal ServiceResult CancelInterview(Guid applicationId, Guid interviewId) =>
            OnApplication(applicationId, a => a.FindInterview(interviewId)?.Cancel() ?? InterviewNotFound());

        internal ServiceResult RecordInterview(Guid applicationId, Guid interviewId, bool passed,
            string? note, DateTime nowUtc) =>
            OnApplication(applicationId,
                a => a.FindInterview(interviewId)?.Complete(passed, note, nowUtc) ?? InterviewNotFound());

        internal ServiceResult Offer(Guid applicationId, DateTime startDateUtc, string schedule, DateTime nowUtc) =>
            OnApplication(applicationId, a => a.Offer(startDateUtc, schedule, nowUtc));

        internal ServiceResult Reject(Guid applicationId, string reason) =>
            OnApplication(applicationId, a => a.Reject(reason));
        #endregion

        internal JobApplication? FindApplication(Guid applicationId) =>
            _applications.FirstOrDefault(a => a.Id == applicationId);

        internal void CancelOpenInterviews()
        {
            foreach (var application in _applications)
                application.CancelOpenInterviews();
        }

        private ServiceResult OnApplication(Guid applicationId, Func<JobApplication, ServiceResult> action)
        {
            if (Progress is JobPostingStatus.Draft or JobPostingStatus.Cancelled)
                return ServiceResult.Conflict("Tin tuyển dụng không còn xử lý hồ sơ.");
            var application = FindApplication(applicationId);
            return application is null ? ServiceResult.NotFound("Không tìm thấy hồ sơ.") : action(application);
        }

        private ServiceResult AsCandidate(Guid userId, Guid applicationId,
            Func<JobApplication, ServiceResult> action) =>
            FindApplication(applicationId)?.UserId == userId
                ? OnApplication(applicationId, action)
                : ServiceResult.Forbidden("Bạn không có quyền với hồ sơ này.");

        private static ServiceResult InterviewNotFound() => ServiceResult.NotFound("Không tìm thấy lịch phỏng vấn.");

        private ServiceResult Move(bool allowed, JobPostingStatus to)
        {
            if (!allowed) return ServiceResult.Conflict("Trạng thái tin tuyển dụng không phù hợp.");
            Progress = to;
            MarkUpdated();
            return ServiceResult.Success();
        }
    }
