using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;
using TaskMind.DomainLayer.TaskMind.Domain.Events;

namespace TaskMind.ApplicationLayer.Features.Assessments;

/// <summary>Handles post-grading actions for a completed assessment submission.</summary>
public sealed partial class SubmissionGradedEventHandler : INotificationHandler<SubmissionGradedEvent>
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ILogger<SubmissionGradedEventHandler> _logger;

    public SubmissionGradedEventHandler(
        IApplicationDbContext dbContext,
        ILogger<SubmissionGradedEventHandler> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    /// <summary>Issues eligible certificates, applies skill-review outcomes, and notifies the learner.</summary>
    public async Task Handle(SubmissionGradedEvent notification, CancellationToken cancellationToken)
    {
        var submission = await _dbContext.Submissions.SingleOrDefaultAsync(
            item => item.Id == notification.SubmissionId &&
                    item.TestPaperId == notification.TestPaperId &&
                    item.UserId == notification.UserId &&
                    item.Score == notification.Score,
            cancellationToken);
        if (submission is null)
            throw new InvalidOperationException(
                $"Graded submission {notification.SubmissionId} could not be reloaded consistently.");

        var testPaper = await _dbContext.TestPapers.SingleOrDefaultAsync(
            item => item.Id == notification.TestPaperId,
            cancellationToken);
        if (testPaper is null)
            throw new InvalidOperationException(
                $"Test paper {notification.TestPaperId} for graded submission {submission.Id} was not found.");

        if (testPaper.OwnerType == TestOwnerType.School &&
            notification.Score >= 5m &&
            !await _dbContext.Certificates.AnyAsync(
                certificate => certificate.SubmissionId == submission.Id,
                cancellationToken))
        {
            var certificateResult = Certificate.Issue(submission.UserId, submission.Id);
            if (!certificateResult.IsSuccess || certificateResult.Data is null)
                throw new InvalidOperationException(
                    $"Could not issue a certificate for passed School submission {submission.Id}: " +
                    certificateResult.Message);
            _dbContext.Certificates.Add(certificateResult.Data);
        }

        await ApplySkillLevelUpAssessmentAsync(submission, cancellationToken);
        await ApplyCompanySkillReflectionAsync(submission, cancellationToken);
        await CreateGradeNotificationAsync(submission, testPaper, cancellationToken);
    }

    private async Task CreateGradeNotificationAsync(
        Submission submission,
        TestPaper testPaper,
        CancellationToken cancellationToken)
    {
        var notificationResult = Notification.Create(
            submission.UserId,
            "Kết quả bài kiểm tra",
            $"Bài kiểm tra \"{testPaper.Title}\" đã được chấm: {submission.Score:0.##} điểm." +
            (submission.Score >= 5m ? " Bạn đã đạt." : " Bạn chưa đạt."),
            submission.Score >= 5m ? NotificationType.Success : NotificationType.Warning);
        if (!notificationResult.IsSuccess || notificationResult.Data is null)
        {
            _logger.LogError(
                "Could not create grade notification for submission {SubmissionId}: {Reason}",
                submission.Id,
                notificationResult.Message);
            throw new InvalidOperationException(
                $"Could not notify User about graded submission {submission.Id}: {notificationResult.Message}");
        }
        _dbContext.Notifications.Add(notificationResult.Data);
        _dbContext.Notifications.Add(notificationResult.Data);
    }

}
