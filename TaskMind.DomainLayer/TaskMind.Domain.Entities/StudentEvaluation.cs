using Microsoft.EntityFrameworkCore;
using TaskMind.DomainLayer.TaskMind.Domain.Commons.Cores;
using TaskMind.DomainLayer.TaskMind.Domain.Commons.Result;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.DomainLayer.TaskMind.Domain.Entities;

[Index(nameof(StudentId), nameof(EvaluatorAccountId), nameof(EvaluatedAtUtc))]
public sealed class StudentEvaluation : AggregateRoot
{
    public Guid StudentId { get; private set; }
    [System.ComponentModel.DataAnnotations.Schema.ForeignKey(nameof(StudentId))]
    public Student Student { get; private set; } = null!;
    public Guid EvaluatorAccountId { get; private set; }
    [System.ComponentModel.DataAnnotations.Schema.ForeignKey(nameof(EvaluatorAccountId))]
    public Account EvaluatorAccount { get; private set; } = null!;
    public string Title { get; private set; } = string.Empty;
    public decimal Score { get; private set; }
    public string Comment { get; private set; } = string.Empty;
    public StudentEvaluationStatus EvaluationStatus { get; private set; } = StudentEvaluationStatus.Draft;
    public DateTimeOffset EvaluatedAtUtc { get; private set; } = DateTimeOffset.UtcNow;

    private StudentEvaluation() { }

    public static Result<StudentEvaluation> Create(
        Guid studentId,
        Guid evaluatorAccountId,
        string title,
        decimal score,
        string? comment)
    {
        if (studentId == Guid.Empty || evaluatorAccountId == Guid.Empty)
            return Result<StudentEvaluation>.Failure("Học viên hoặc người đánh giá không hợp lệ.");
        if (string.IsNullOrWhiteSpace(title) || title.Trim().Length > 200)
            return Result<StudentEvaluation>.Failure("Tiêu đề đánh giá không hợp lệ.");
        if (score is < 0 or > 10)
            return Result<StudentEvaluation>.Failure("Điểm đánh giá phải từ 0 đến 10.");
        if (comment?.Length > 4000)
            return Result<StudentEvaluation>.Failure("Nhận xét không được vượt quá 4000 ký tự.");

        var evaluation = new StudentEvaluation
        {
            StudentId = studentId,
            EvaluatorAccountId = evaluatorAccountId,
            Title = title.Trim(),
            Score = score,
            Comment = comment?.Trim() ?? string.Empty
        };
        evaluation.SetName(title.Trim());
        return Result<StudentEvaluation>.Success(evaluation);
    }

    public Result Publish()
    {
        if (EvaluationStatus == StudentEvaluationStatus.Published)
            return Result.Failure("Đánh giá đã được công bố.");
        EvaluationStatus = StudentEvaluationStatus.Published;
        return Result.Success();
    }

    public Result Update(decimal score, string? comment)
    {
        if (EvaluationStatus == StudentEvaluationStatus.Archived)
            return Result.Failure("Không thể cập nhật đánh giá đã lưu trữ.");
        if (score is < 0 or > 10)
            return Result.Failure("Điểm đánh giá phải từ 0 đến 10.");
        Score = score;
        Comment = comment?.Trim() ?? string.Empty;
        return Result.Success();
    }
}
