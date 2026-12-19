using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Models.Users;

namespace TaskMind.ApplicationLayer.Features.Auths;

public sealed record AddPersonalExperienceCommand(ExperienceRequest Request)
    : IRequest<ServiceResult<ExperienceResult>>;

public sealed class AddPersonalExperienceHandler
    : IRequestHandler<AddPersonalExperienceCommand, ServiceResult<ExperienceResult>>
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentSessionProvider _sessionProvider;

    public AddPersonalExperienceHandler(IApplicationDbContext dbContext, ICurrentSessionProvider sessionProvider)
    {
        _dbContext = dbContext;
        _sessionProvider = sessionProvider;
    }

    public async Task<ServiceResult<ExperienceResult>> Handle(
        AddPersonalExperienceCommand command,
        CancellationToken cancellationToken)
    {
        var accountId = _sessionProvider.GetUserId();
        if (!accountId.HasValue)
            return ServiceResult<ExperienceResult>.Forbidden("Không xác định được tài khoản hiện tại.");
        var account = await _dbContext.Accounts.Include(item => item.Profile)
            .SingleOrDefaultAsync(item => item.Id == accountId.Value, cancellationToken);
        if (account is null)
            return ServiceResult<ExperienceResult>.Forbidden("Không xác định được tài khoản hiện tại.");
        if (!PersonalExperienceSupport.TryCreateEducation(command.Request, out var education, out var error))
            return ServiceResult<ExperienceResult>.Failure(error);

        var update = account.Profile.UpdateProfessionalProfile(
            null, null, null, account.Profile.Education.Append(education).ToArray());
        if (!update.IsSuccess)
            return ServiceResult<ExperienceResult>.Failure(update.Message);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return ServiceResult<ExperienceResult>.Success(
            PersonalExperienceSupport.ToExperience(education), "Đã thêm kinh nghiệm.");
    }
}
