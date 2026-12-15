using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Features.Organizations;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Recruitment;

/// <summary>Handles the workflow to invite the successful applicant.</summary>
public sealed class InviteSuccessfulApplicantHandler
    : IRequestHandler<InviteSuccessfulApplicantCommand, ServiceResult<Guid>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;
    private readonly ISender _sender;

    public InviteSuccessfulApplicantHandler(
        IApplicationDbContext db, ICurrentSessionProvider session, ISender sender)
    {
        _db = db;
        _session = session;
        _sender = sender;
    }

    /// <summary>Processes the request to invite the successful applicant.</summary>
    public async Task<ServiceResult<Guid>> Handle(
        InviteSuccessfulApplicantCommand command, CancellationToken ct)
    {
        var currentAccount = await RecruitmentRules.GetCurrentAccount(_db, _session, ct);
        var companyId = currentAccount switch
        {
            AdminCompany adminCompany => adminCompany.CompanyId,
            Staff staff => staff.CompanyId,
            _ => Guid.Empty
        };
        if (companyId == Guid.Empty ||
            await RecruitmentRules.GetRecruitingCompany(_db, _session, companyId, ct) is null)
            return ServiceResult<Guid>.Forbidden(
                "Chỉ nhân sự được cấp quyền tuyển dụng mới có thể mời ứng viên.");

        var application = await _db.JobApplications.AsNoTracking()
            .Where(item => item.Id == command.ApplicationId &&
                _db.JobPostings.Any(posting =>
                    posting.Id == item.JobPostingId && posting.CompanyId == companyId))
            .SingleOrDefaultAsync(ct);
        if (application is null)
            return ServiceResult<Guid>.NotFound(
                "Không tìm thấy hồ sơ ứng tuyển của công ty.");
        if (application.ApplicationStatus != ApplicationStatus.Accepted)
            return ServiceResult<Guid>.Failure(
                "Chỉ có thể mời ứng viên sau khi hồ sơ được chấp nhận.");

        var posting = await _db.JobPostings.AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == application.JobPostingId, ct);
        if (posting is null)
            return ServiceResult<Guid>.NotFound("Không tìm thấy tin tuyển dụng.");

        var applicant = await _db.Users.AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == application.UserId, ct);
        if (applicant is not { IsVerified: true, Status: EntityStatus.Active })
            return ServiceResult<Guid>.Failure(
                "Ứng viên phải có tài khoản User đã xác minh và đang hoạt động.");

        return await _sender.Send(
            new InviteOrganizationMemberCommand(
                posting.CompanyId, applicant.Profile.Email, OrganizationMemberType.Staff),
            ct);
    }
}
