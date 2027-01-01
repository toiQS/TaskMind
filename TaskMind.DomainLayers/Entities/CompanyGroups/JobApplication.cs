using System.ComponentModel.DataAnnotations.Schema;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Enums;
using TaskMind.DomainLayers.ObjectValues;

namespace TaskMind.DomainLayers.Entities;

    public partial class JobApplication : EntityBase
    {
        public Guid JobPostingId { get; private set; }
        public Guid UserId { get; private set; }
        public string? CvFileId { get; private set; }
        public DateTime AppliedAtUtc { get; private set; }
        public ApplicationStatus Progress { get; private set; }
        public DateTime? StartDateUtc { get; private set; }
        public string? WorkingSchedule { get; private set; }
        public string? RejectReason { get; private set; }

        private readonly List<Interview> _interviews = new();
        public IReadOnlyCollection<Interview> Interviews => _interviews.AsReadOnly();

        private bool IsInProcess =>
            Progress is ApplicationStatus.Submitted or ApplicationStatus.Interviewing;

        private bool HasOpenInterview =>
            _interviews.Any(i => i.Progress is InterviewStatus.Invited or InterviewStatus.Confirmed);

        private JobApplication() { }

        internal static JobApplication Create(Guid postingId, Guid userId, string? cvFileId, DateTime nowUtc) =>
            new() { JobPostingId = postingId, UserId = userId, CvFileId = cvFileId, AppliedAtUtc = nowUtc };

        internal Interview? FindInterview(Guid interviewId) => _interviews.FirstOrDefault(i => i.Id == interviewId);

        internal ServiceResult Invite(Guid interviewerUserId, InterviewMode mode, string location,
            IReadOnlyCollection<DateTime> slotsUtc, int durationMinutes, DateTime nowUtc)
        {
            if (!IsInProcess || HasOpenInterview)
                return ServiceResult.Conflict("Hồ sơ đã kết thúc hoặc còn lịch phỏng vấn chưa xong.");
            var created = Interview.Create(Id, UserId, interviewerUserId, mode, location, slotsUtc,
                durationMinutes, nowUtc);
            if (!created.IsSuccess) return ServiceResult.Failure(created.Message);
            _interviews.Add(created.Data!);
            return Set(ApplicationStatus.Interviewing);
        }

        internal ServiceResult Offer(DateTime startDateUtc, string schedule, DateTime nowUtc)
        {
            var last = _interviews.Where(i => i.Progress == InterviewStatus.Completed)
                .MaxBy(i => i.ScheduledAtUtc);
            if (!IsInProcess || HasOpenInterview || last?.Passed != true)
                return ServiceResult.Conflict("Cần đạt vòng phỏng vấn gần nhất.");
            if (startDateUtc <= nowUtc || string.IsNullOrWhiteSpace(schedule))
                return ServiceResult.Failure("Ngày bắt đầu hoặc thời gian làm việc không hợp lệ.");
            StartDateUtc = startDateUtc;
            WorkingSchedule = schedule.Trim();
            return Set(ApplicationStatus.Offered);
        }

        internal ServiceResult Respond(bool accept) =>
            Progress != ApplicationStatus.Offered
                ? ServiceResult.Conflict("Không có lời mời nhận việc đang chờ.")
                : Set(accept ? ApplicationStatus.OfferAccepted : ApplicationStatus.OfferDeclined);

        internal ServiceResult Reject(string reason)
        {
            if (!IsInProcess) return ServiceResult.Conflict("Không từ chối được ở trạng thái này.");
            if (string.IsNullOrWhiteSpace(reason)) return ServiceResult.Failure("Phải nêu lý do.");
            CancelOpenInterviews();
            RejectReason = reason.Trim();
            return Set(ApplicationStatus.Failed);
        }

        internal ServiceResult Withdraw()
        {
            if (!IsInProcess && Progress != ApplicationStatus.Offered)
                return ServiceResult.Conflict("Không rút được hồ sơ ở trạng thái này.");
            CancelOpenInterviews();
            return Set(ApplicationStatus.Withdrawn);
        }

        internal void CancelForPostingClosure()
        {
            if (Progress is not (ApplicationStatus.Submitted or ApplicationStatus.Interviewing
                or ApplicationStatus.Offered))
                return;
            CancelOpenInterviews();
            Set(ApplicationStatus.CancelledByPosting);
        }

        internal void MarkHired() => Set(ApplicationStatus.Hired);

        internal void CancelOpenInterviews()
        {
            foreach (var interview in _interviews.Where(i =>
                         i.Progress is InterviewStatus.Invited or InterviewStatus.Confirmed))
                interview.Cancel();
        }

        private ServiceResult Set(ApplicationStatus status)
        {
            Progress = status;
            MarkUpdated();
            return ServiceResult.Success();
        }
    }
