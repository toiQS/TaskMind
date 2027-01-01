using System.ComponentModel.DataAnnotations.Schema;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities.ContractGroups;
using TaskMind.DomainLayers.Enums;
using TaskMind.DomainLayers.ObjectValues;

namespace TaskMind.DomainLayers.Entities;

    /// <summary>Phân quyền tuyển dụng phía công ty. Thao tác của ứng viên gọi thẳng trên JobPosting.</summary>
    public static partial class Recruitment
    {
        private const string Denied = "Bạn không có quyền thực hiện thao tác này.";

        private static bool CanRecruit(Company company, Guid userId) =>
            company is not null && company.CanRecruit(userId);

        private static ServiceResult IfRecruiter(Company company, JobPosting posting, Guid actorUserId,
            Func<ServiceResult> action) =>
            posting is not null && CanRecruit(company, actorUserId) && posting.CompanyId == company.Id
                ? action()
                : ServiceResult.Forbidden(Denied);

        /// <param name="position">Vị trí theo phòng ban, ví dụ ITPosition.BackendDeveloper.</param>
        public static ServiceResult<JobPosting> CreatePosting(Company company, Guid actorUserId, string title,
            string description, EmploymentType type, int openings, DateTime closesAtUtc, Enum? position = null)
        {
            if (!CanRecruit(company, actorUserId)) return ServiceResult<JobPosting>.Forbidden(Denied);
            DepartmentType? department = null;
            if (position is not null)
            {
                department = DepartmentPositions.DepartmentOf(position);
                if (department is null || !company.HasDepartment(department.Value))
                    return ServiceResult<JobPosting>.Failure("Công ty chưa có phòng ban của vị trí này.");
            }
            var result = JobPosting.Create(company.Id, title, description, type, openings, closesAtUtc);
            if (result.IsSuccess && position is not null)
                result.Data!.SetPosition(department!.Value, Convert.ToInt32(position));
            return result;
        }

        public static ServiceResult Publish(Company company, JobPosting posting, Guid actorUserId) =>
            IfRecruiter(company, posting, actorUserId, posting.Publish);

        public static ServiceResult Close(Company company, JobPosting posting, Guid actorUserId) =>
            IfRecruiter(company, posting, actorUserId, posting.Close);

        public static ServiceResult Cancel(Company company, JobPosting posting, Guid actorUserId) =>
            IfRecruiter(company, posting, actorUserId, posting.Cancel);

        /// <summary>Mời phỏng vấn kèm một hoặc nhiều khung giờ để ứng viên chọn.</summary>
        public static ServiceResult InviteToInterview(Company company, JobPosting posting, Guid actorUserId,
            Guid applicationId, Guid interviewerUserId, InterviewMode mode, string location,
            IReadOnlyCollection<DateTime> slotsUtc, int durationMinutes, DateTime nowUtc) =>
            IfRecruiter(company, posting, actorUserId, () =>
                company.IsWorkingMember(interviewerUserId)
                    ? posting.Invite(applicationId, interviewerUserId, mode, location, slotsUtc,
                        durationMinutes, nowUtc)
                    : ServiceResult.Failure("Người phỏng vấn phải là thành viên công ty."));

        public static ServiceResult CancelInterview(Company company, JobPosting posting, Guid actorUserId,
            Guid applicationId, Guid interviewId) =>
            IfRecruiter(company, posting, actorUserId, () => posting.CancelInterview(applicationId, interviewId));



        /// <summary>Kết quả đạt: trả ngày bắt đầu và thời gian làm việc.</summary>
        public static ServiceResult Offer(Company company, JobPosting posting, Guid actorUserId,
            Guid applicationId, DateTime startDateUtc, string workingSchedule, DateTime nowUtc) =>
            IfRecruiter(company, posting, actorUserId,
                () => posting.Offer(applicationId, startDateUtc, workingSchedule, nowUtc));



        /// <summary>Hợp đồng lao động đã hiệu lực: đánh dấu đã tuyển và thêm vào công ty.</summary>
        public static ServiceResult CompleteHiring(Company company, JobPosting posting, Guid actorUserId,
            LaborContract contract) =>
            IfRecruiter(company, posting, actorUserId, () =>
            {
                if (contract is null || contract.Progress != ContractStatus.Active ||
                    contract.CompanyId != company.Id || contract.ApplicationId is not { } applicationId)
                    return ServiceResult.Failure("Cần hợp đồng lao động đang hiệu lực của hồ sơ này.");

                var application = posting.FindApplication(applicationId);
                if (application is null || application.UserId != contract.UserId ||
                    application.Progress != ApplicationStatus.OfferAccepted)
                    return ServiceResult.Conflict("Hồ sơ chưa ở trạng thái nhận việc.");

                if (!company.IsWorkingMember(contract.UserId))
                {
                    var added = company.AddMember(actorUserId, contract.UserId,
                        posting.EmploymentType == EmploymentType.Internship);
                    if (!added.IsSuccess) return added;
                }
                // Đồng bộ tuyển dụng -> phòng ban (kéo theo hội thoại phòng ban)
                if (posting.Department is { } department && posting.PositionCode is { } code)
                {
                    var assigned = company.AssignPosition(actorUserId, contract.UserId,
                        DepartmentPositions.ToPosition(department, code));
                    if (!assigned.IsSuccess) return assigned;
                }
                application.MarkHired();
                return ServiceResult.Success("Hoàn tất tuyển dụng.");
            });
    }
