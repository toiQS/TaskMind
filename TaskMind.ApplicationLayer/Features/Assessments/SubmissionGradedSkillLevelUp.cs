using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Assessments;

public sealed partial class SubmissionGradedEventHandler
{
    private async Task ApplySkillLevelUpAssessmentAsync(
        Submission submission,
        CancellationToken cancellationToken)
    {
        var request = await _dbContext.SkillLevelUpRequests.SingleOrDefaultAsync(
            item => item.SubmissionId == submission.Id &&
                    item.RequestType == SkillLevelUpMethod.Assessment &&
                    item.RequestStatus == SkillLevelUpRequestStatus.PendingAssessment,
            cancellationToken);
        if (request is null)
        {
            if (await _dbContext.SkillLevelUpRequests.AnyAsync(
                    item => item.SubmissionId == submission.Id,
                    cancellationToken))
                _logger.LogWarning(
                    "Submission {SubmissionId} is linked to a skill level-up request that is no longer pending",
                    submission.Id);
            return;
        }

        var result = request.ApplyAssessmentResult(submission);
        if (!result.IsSuccess)
            throw new InvalidOperationException(
                $"Could not apply assessment result to skill level-up request {request.Id}: {result.Message}");

        SkillLevel? levelAfter = null;
        SkillLevel? levelBefore = request.CurrentLevel;
        if (request.RequestStatus == SkillLevelUpRequestStatus.Approved)
        {
            var profile = await _dbContext.SkillProfiles
                .Include(item => item.Records)
                .ThenInclude(record => record.Endorsements)
                .SingleOrDefaultAsync(item => item.UserId == request.UserId, cancellationToken);
            if (profile is null)
                throw new InvalidOperationException(
                    $"Skill profile for assessed User {request.UserId} was not found.");

            var levelUpResult = profile.ApplyLevelUp(request);
            if (!levelUpResult.IsSuccess)
                throw new InvalidOperationException(
                    $"Could not apply approved skill level-up request {request.Id}: {levelUpResult.Message}");

            levelAfter = request.CurrentLevel.Next();
        }

        AddSkillHistory(
            userId: request.UserId,
            skillId: request.SkillId,
            changeSource: SkillChangeSource.UserInitiated,
            responsibleAccountId: request.UserId,
            outcome: request.RequestStatus == SkillLevelUpRequestStatus.Approved
                ? SkillHistoryOutcome.Applied
                : SkillHistoryOutcome.Rejected,
            levelBefore: levelBefore,
            levelAfter: levelAfter,
            isNewlyAdded: false,
            relatedSubmissionId: submission.Id,
            relatedRequestId: request.Id,
            rejectionReason: request.RejectionReason);
    }

    private void AddSkillHistory(
        Guid userId,
        Guid skillId,
        SkillChangeSource changeSource,
        Guid responsibleAccountId,
        SkillHistoryOutcome outcome,
        SkillLevel? levelBefore,
        SkillLevel? levelAfter,
        bool isNewlyAdded,
        Guid? relatedSubmissionId,
        Guid? relatedRequestId,
        string? rejectionReason)
    {
        var historyResult = SkillHistoryEntry.Record(
            userId: userId,
            skillId: skillId,
            changeSource: changeSource,
            responsibleAccountId: responsibleAccountId,
            outcome: outcome,
            levelBefore: levelBefore,
            levelAfter: levelAfter,
            isNewlyAdded: isNewlyAdded,
            relatedSubmissionId: relatedSubmissionId,
            relatedRequestId: relatedRequestId,
            rejectionReason: rejectionReason);
        if (!historyResult.IsSuccess || historyResult.Data is null)
            throw new InvalidOperationException(
                $"Could not record skill assessment history for User {userId}, Skill {skillId}: " +
                historyResult.Message);
        _dbContext.SkillHistoryEntries.Add(historyResult.Data);
    }
}
