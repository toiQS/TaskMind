using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Models.Users;

namespace TaskMind.ApplicationLayer.Features.Auths;

public sealed record UpdatePersonalExperienceCommand(Guid ExperienceId, ExperienceRequest Request)
    : IRequest<ServiceResult<ExperienceResult>>;

public sealed class UpdatePersonalExperienceHandler
    : IRequestHandler<UpdatePersonalExperienceCommand, ServiceResult<ExperienceResult>>
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentSessionProvider _sessionProvider;

    public UpdatePersonalExperienceHandler(IApplicationDbContext dbContext, ICurrentSessionProvider sessionProvider)
    {
        _dbContext = dbContext;
        _sessionProvider = sessionProvider;
    }

    public async Task<ServiceResult<ExperienceResult>> Handle(
        UpdatePersonalExperienceCommand command,
        CancellationToken cancellationToken)
    {
        var accountId = _sessionProvider.GetUserId();
        if (!accountId.HasValue)
            return ServiceResult<ExperienceResult>.Forbidden("Không xác định được tài khoản hiện tại.");
        var account = await _dbContext.Accounts.Include(item => item.Profile)
            .SingleOrDefaultAsync(item => item.Id == accountId.Value, cancellationToken);
        if (account is null)
            return ServiceResult<ExperienceResult>.Forbidden("Không xác định được tài khoản hiện tại.");

        var entries = account.Profile.Education.ToArray();
        var index = Array.FindIndex(entries, item =>
            PersonalExperienceSupport.GetExperienceId(item) == command.ExperienceId);
        if (index < 0)
            return ServiceResult<ExperienceResult>.NotFound("Không tìm thấy mục kinh nghiệm.");
        if (!PersonalExperienceSupport.TryCreateEducation(command.Request, out var education, out var error))
            return ServiceResult<ExperienceResult>.Failure(error);

        entries[index] = education;
        var update = account.Profile.UpdateProfessionalProfile(null, null, null, entries);
        if (!update.IsSuccess)
            return ServiceResult<ExperienceResult>.Failure(update.Message);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return ServiceResult<ExperienceResult>.Success(
            PersonalExperienceSupport.ToExperience(education), "Đã cập nhật kinh nghiệm.");
    }
}
