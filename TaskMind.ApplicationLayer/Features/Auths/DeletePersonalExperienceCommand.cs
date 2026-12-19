using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Auths;

public sealed record DeletePersonalExperienceCommand(Guid ExperienceId)
    : IRequest<ServiceResult>;

public sealed class DeletePersonalExperienceHandler
    : IRequestHandler<DeletePersonalExperienceCommand, ServiceResult>
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentSessionProvider _sessionProvider;

    public DeletePersonalExperienceHandler(IApplicationDbContext dbContext, ICurrentSessionProvider sessionProvider)
    {
        _dbContext = dbContext;
        _sessionProvider = sessionProvider;
    }

    public async Task<ServiceResult> Handle(
        DeletePersonalExperienceCommand command,
        CancellationToken cancellationToken)
    {
        var accountId = _sessionProvider.GetUserId();
        if (!accountId.HasValue)
            return ServiceResult.Forbidden("Không xác định được tài khoản hiện tại.");
        var account = await _dbContext.Accounts.Include(item => item.Profile)
            .SingleOrDefaultAsync(item => item.Id == accountId.Value, cancellationToken);
        if (account is null)
            return ServiceResult.Forbidden("Không xác định được tài khoản hiện tại.");

        var entries = account.Profile.Education.ToArray();
        var index = Array.FindIndex(entries, item =>
            PersonalExperienceSupport.GetExperienceId(item) == command.ExperienceId);
        if (index < 0)
            return ServiceResult.NotFound("Không tìm thấy mục kinh nghiệm.");

        var remaining = entries.Where((_, itemIndex) => itemIndex != index).ToArray();
        var update = account.Profile.UpdateProfessionalProfile(null, null, null, remaining);
        if (!update.IsSuccess)
            return ServiceResult.Failure(update.Message);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return ServiceResult.Success("Đã xóa kinh nghiệm.");
    }
}
