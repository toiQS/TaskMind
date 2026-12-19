using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Assessments;

public sealed partial class SubmissionGradedEventHandler
{
    private async Task ApplyCompanySkillReflectionAsync(
        Submission submission,
        CancellationToken cancellationToken)
    {
        var request = await _dbContext.CompanySkillReflectionRequests.SingleOrDefaultAsync(
            item => item.VerificationSubmissionId == submission.Id &&
                    item.RequestStatus == SkillReflectionStatus.PendingVerification,
            cancellationToken);
        if (request is null)
        {
            if (await _dbContext.CompanySkillReflectionRequests.AnyAsync(
                    item => item.VerificationSubmissionId == submission.Id,
                    cancellationToken))
                _logger.LogWarning(
                    "Submission {SubmissionId} is linked to a company skill reflection request that is no longer pending",
                    submission.Id);
            return;
        }

        var profile = await _dbContext.SkillProfiles
            .Include(item => item.Records)
            .ThenInclude(record => record.Endorsements)
            .SingleOrDefaultAsync(item => item.UserId == request.UserId, cancellationToken);
        if (profile is null)
        {
            var profileResult = SkillProfile.Create(request.UserId);
            if (!profileResult.IsSuccess || profileResult.Data is null)
                throw new InvalidOperationException(
                    $"Could not create SkillProfile for reflected User {request.UserId}: {profileResult.Message}");
            profile = profileResult.Data;
            _dbContext.SkillProfiles.Add(profile);
        }

        var result = request.ApplyVerificationResult(submission, profile);
        if (!result.IsSuccess)
            throw new InvalidOperationException(
                $"Could not apply company skill reflection {request.Id} for submission {submission.Id}: {result.Message}");

        var outcome = request.RequestStatus == SkillReflectionStatus.Applied
            ? SkillHistoryOutcome.Applied
            : SkillHistoryOutcome.Rejected;
        var historyResult = SkillHistoryEntry.Record(
            userId: request.UserId,
            skillId: request.SkillId,
            changeSource: SkillChangeSource.CompanyReflection,
            responsibleAccountId: request.ResponsibleAccountId,
            outcome: outcome,
            levelBefore: request.CurrentLevelAtRequest,
            levelAfter: outcome == SkillHistoryOutcome.Applied ? request.ResultLevel : null,
            isNewlyAdded: request.ReflectionType == SkillReflectionType.Add,
            companyId: request.CompanyId,
            projectId: request.ProjectId,
            evidenceDescription: request.EvidenceDescription,
            relatedSubmissionId: submission.Id,
            relatedRequestId: request.Id,
            rejectionReason: request.RejectionReason);
        if (!historyResult.IsSuccess || historyResult.Data is null)
            throw new InvalidOperationException(
                $"Could not record history for company skill reflection {request.Id}: {historyResult.Message}");

        _dbContext.SkillHistoryEntries.Add(historyResult.Data);
    }
}
