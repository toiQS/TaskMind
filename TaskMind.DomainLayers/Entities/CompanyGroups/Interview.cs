using System.ComponentModel.DataAnnotations.Schema;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities.CompanyGroups;
using TaskMind.DomainLayers.Enums;
using TaskMind.DomainLayers.ObjectValues;

namespace TaskMind.DomainLayers.Entities;

    /// <summary>Một vòng phỏng vấn: công ty đề xuất khung giờ, ứng viên chọn một.</summary>
    public partial class Interview : EntityBase
    {
        public Guid ApplicationId { get; private set; }
        public Guid CandidateUserId { get; private set; }
        public Guid InterviewerUserId { get; private set; }
        public InterviewMode Mode { get; private set; }
        /// <summary>Đường dẫn họp trực tuyến hoặc địa chỉ.</summary>
        public string Location { get; private set; } = string.Empty;
        public int DurationMinutes { get; private set; }
        public DateTime? ScheduledAtUtc { get; private set; }
        public InterviewStatus Progress { get; private set; }
        public bool? Passed { get; private set; }
        public string? Note { get; private set; }

        private readonly List<InterviewSlot> _slots = new();
        public IReadOnlyCollection<InterviewSlot> Slots => _slots.AsReadOnly();

        private Interview() { }

        internal static ServiceResult<Interview> Create(Guid applicationId, Guid candidateUserId,
            Guid interviewerUserId, InterviewMode mode, string location,
            IReadOnlyCollection<DateTime> slotsUtc, int durationMinutes, DateTime nowUtc)
        {
            if (!Enum.IsDefined(mode) || string.IsNullOrWhiteSpace(location))
                return ServiceResult<Interview>.Failure("Hình thức hoặc địa điểm không hợp lệ.");
            if (durationMinutes <= 0 || slotsUtc is null || slotsUtc.Count == 0 || slotsUtc.Any(s => s <= nowUtc))
                return ServiceResult<Interview>.Failure("Khung giờ phỏng vấn phải ở tương lai.");
            if (candidateUserId == interviewerUserId)
                return ServiceResult<Interview>.Failure("Không thể tự phỏng vấn.");

            var interview = new Interview
            {
                ApplicationId = applicationId,
                CandidateUserId = candidateUserId,
                InterviewerUserId = interviewerUserId,
                Mode = mode,
                Location = location.Trim(),
                DurationMinutes = durationMinutes
            };
            interview._slots.AddRange(slotsUtc.Distinct().Select(s => InterviewSlot.Create(interview.Id, s)));
            return ServiceResult<Interview>.Success(interview);
        }

        internal ServiceResult Confirm(DateTime slotUtc, IEnumerable<Interview> busy, DateTime nowUtc)
        {
            if (Progress != InterviewStatus.Invited)
                return ServiceResult.Conflict("Lịch không còn chờ xác nhận.");
            if (slotUtc <= nowUtc || _slots.All(s => s.StartsAtUtc != slotUtc))
                return ServiceResult.Failure("Khung giờ không hợp lệ hoặc đã qua.");

            var end = slotUtc.AddMinutes(DurationMinutes);
            var overlaps = (busy ?? Enumerable.Empty<Interview>()).Any(o =>
                o.Id != Id && o.Progress == InterviewStatus.Confirmed && o.ScheduledAtUtc is { } start &&
                (o.CandidateUserId == CandidateUserId || o.InterviewerUserId == InterviewerUserId) &&
                slotUtc < start.AddMinutes(o.DurationMinutes) && start < end);
            if (overlaps) return ServiceResult.Conflict("Khung giờ bị trùng lịch.");

            ScheduledAtUtc = slotUtc;
            return Set(InterviewStatus.Confirmed);
        }

        internal ServiceResult Decline(string? reason)
        {
            if (Progress != InterviewStatus.Invited)
                return ServiceResult.Conflict("Lịch không còn chờ xác nhận.");
            Note = reason?.Trim();
            return Set(InterviewStatus.Declined);
        }

        internal ServiceResult Cancel() =>
            Progress is InterviewStatus.Invited or InterviewStatus.Confirmed
                ? Set(InterviewStatus.Cancelled)
                : ServiceResult.Conflict("Không hủy được lịch này.");

        internal ServiceResult Complete(bool passed, string? note, DateTime nowUtc)
        {
            if (Progress != InterviewStatus.Confirmed || ScheduledAtUtc > nowUtc)
                return ServiceResult.Conflict("Chỉ ghi kết quả cho buổi đã xác nhận và đã diễn ra.");
            Passed = passed;
            Note = note?.Trim();
            return Set(InterviewStatus.Completed);
        }

        private ServiceResult Set(InterviewStatus status)
        {
            Progress = status;
            MarkUpdated();
            return ServiceResult.Success();
        }
    }
