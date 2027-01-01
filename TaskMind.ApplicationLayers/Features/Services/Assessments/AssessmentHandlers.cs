using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayers.Commons;
using TaskMind.ApplicationLayers.Models.Results;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities.AccountGroups;
using TaskMind.DomainLayers.Entities.AssessmentGroups;
using TaskMind.DomainLayers.Entities.SkillGroups;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.ApplicationLayers.Features.Services.Assessments;

public sealed class AssessmentHandlers(IApplicationDbContext db, ICurrentSessionProvider session) :
    IRequestHandler<ListAvailableAssessmentsQuery, ServiceResult<PageResult<AssessmentPaperSummary>>>,
    IRequestHandler<ListMyAssessmentPapersQuery, ServiceResult<PageResult<AssessmentPaperSummary>>>,
    IRequestHandler<CreateAssessmentPaperCommand, ServiceResult<AssessmentPaperDetails>>,
    IRequestHandler<GetAssessmentPaperQuery, ServiceResult<AssessmentPaperDetails>>,
    IRequestHandler<AddAssessmentQuestionCommand, ServiceResult<AssessmentQuestionDetails>>,
    IRequestHandler<RemoveAssessmentQuestionCommand, ServiceResult>,
    IRequestHandler<ListPendingAssessmentPapersQuery, ServiceResult<PageResult<AssessmentPaperSummary>>>,
    IRequestHandler<DecideAssessmentPaperCommand, ServiceResult>,
    IRequestHandler<StartAssessmentAttemptCommand, ServiceResult<AssessmentAttemptDetails>>,
    IRequestHandler<ListMyAssessmentAttemptsQuery, ServiceResult<PageResult<AssessmentAttemptSummary>>>,
    IRequestHandler<ListAssessmentAttemptsQuery, ServiceResult<PageResult<AssessmentAttemptSummary>>>,
    IRequestHandler<GetAssessmentAttemptQuery, ServiceResult<AssessmentAttemptDetails>>,
    IRequestHandler<SaveAssessmentAnswerCommand, ServiceResult<AssessmentAttemptDetails>>,
    IRequestHandler<SubmitAssessmentAttemptCommand, ServiceResult<AssessmentAttemptDetails>>,
    IRequestHandler<GradeAssessmentAnswerCommand, ServiceResult<AssessmentAttemptDetails>>
{
    public async Task<ServiceResult<PageResult<AssessmentPaperSummary>>> Handle(
        ListAvailableAssessmentsQuery q, CancellationToken ct)
    {
        if (await CurrentUser(ct) is null) return ServiceResult<PageResult<AssessmentPaperSummary>>.Unauthorized();
        var source = db.TestPapers.AsNoTracking().Include(p => p.Questions)
            .Where(p => p.Status == EntityStatus.Active && p.IsApproved);
        if (q.SkillId is { } skillId) source = source.Where(p => p.SkillId == skillId);
        return await PagePapers(source.OrderBy(p => p.Title), q.Page, q.PageSize, ct);
    }

    public async Task<ServiceResult<PageResult<AssessmentPaperSummary>>> Handle(
        ListMyAssessmentPapersQuery q, CancellationToken ct)
    {
        var user = await CurrentUser(ct);
        if (user is null) return ServiceResult<PageResult<AssessmentPaperSummary>>.Unauthorized();
        return await PagePapers(db.TestPapers.AsNoTracking().Include(p => p.Questions)
            .Where(p => p.AuthorId == user.Id && p.Status == EntityStatus.Active)
            .OrderByDescending(p => p.UpdateAt), q.Page, q.PageSize, ct);
    }

    public async Task<ServiceResult<AssessmentPaperDetails>> Handle(
        CreateAssessmentPaperCommand c, CancellationToken ct)
    {
        var user = await CurrentUser(ct);
        if (user is null) return ServiceResult<AssessmentPaperDetails>.Unauthorized();
        var skill = await db.Skills.SingleOrDefaultAsync(s => s.Id == c.Request.SkillId, ct);
        if (skill is null) return ServiceResult<AssessmentPaperDetails>.NotFound("Không tìm thấy kỹ năng.");
        var created = TestPaper.Create(skill, user.Id, c.Request.Level, c.Request.Title,
            c.Request.DurationMinutes, c.Request.PassPercent);
        if (!created.IsSuccess) return FromFailure<AssessmentPaperDetails>(created.Status, created.Message);
        db.TestPapers.Add(created.Data!);
        await db.SaveChangesAsync(ct);
        return await PaperDetails(created.Data!, ct);
    }

    public async Task<ServiceResult<AssessmentPaperDetails>> Handle(GetAssessmentPaperQuery q, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId)
            return ServiceResult<AssessmentPaperDetails>.Unauthorized();
        var paper = await LoadPaper(q.AssessmentId, ct);
        if (paper is null) return ServiceResult<AssessmentPaperDetails>.NotFound();
        var admin = await CurrentAdmin(ct);
        var user = await CurrentUser(ct);
        if (user is null && admin is null) return ServiceResult<AssessmentPaperDetails>.Forbidden();
        if (!paper.IsApproved && paper.AuthorId != user?.Id && admin is null)
            return ServiceResult<AssessmentPaperDetails>.Forbidden();
        if (paper.Status != EntityStatus.Active)
            return ServiceResult<AssessmentPaperDetails>.NotFound();
        return await PaperDetails(paper, ct);
    }

    public async Task<ServiceResult<AssessmentQuestionDetails>> Handle(
        AddAssessmentQuestionCommand c, CancellationToken ct)
    {
        var user = await CurrentUser(ct);
        if (user is null) return ServiceResult<AssessmentQuestionDetails>.Unauthorized();
        var paper = await db.TestPapers.Include(p => p.Questions).ThenInclude(q => q.Options)
            .SingleOrDefaultAsync(p => p.Id == c.AssessmentId, ct);
        if (paper is null) return ServiceResult<AssessmentQuestionDetails>.NotFound();
        if (paper.AuthorId != user.Id) return ServiceResult<AssessmentQuestionDetails>.Forbidden();

        var options = c.Request.Options?.Select(o => (o.Content, o.IsCorrect)).ToArray();
        var added = c.Request.BranchSkillId is { } branchId
            ? await AddBranchQuestion(paper, branchId, c.Request, options, ct)
            : paper.AddQuestion(c.Request.Content, c.Request.Type, c.Request.Points, options);
        if (!added.IsSuccess) return FromFailure<AssessmentQuestionDetails>(added);
        await db.SaveChangesAsync(ct);
        var question = paper.Questions.Last();
        return ServiceResult<AssessmentQuestionDetails>.Success(ToQuestion(question));
    }

    public async Task<ServiceResult> Handle(RemoveAssessmentQuestionCommand c, CancellationToken ct)
    {
        var user = await CurrentUser(ct);
        if (user is null) return ServiceResult.Unauthorized();
        var paper = await db.TestPapers.Include(p => p.Questions)
            .SingleOrDefaultAsync(p => p.Id == c.AssessmentId, ct);
        if (paper is null) return ServiceResult.NotFound();
        if (paper.AuthorId != user.Id) return ServiceResult.Forbidden();
        var result = paper.RemoveQuestion(c.QuestionId);
        if (result.IsSuccess) await db.SaveChangesAsync(ct);
        return result;
    }

    public async Task<ServiceResult<PageResult<AssessmentPaperSummary>>> Handle(
        ListPendingAssessmentPapersQuery q, CancellationToken ct)
    {
        if (await CurrentAdmin(ct) is null)
            return ServiceResult<PageResult<AssessmentPaperSummary>>.Forbidden();
        return await PagePapers(db.TestPapers.AsNoTracking().Include(p => p.Questions)
            .Where(p => p.Status == EntityStatus.Active && !p.IsApproved)
            .OrderBy(p => p.CreateAt), q.Page, q.PageSize, ct);
    }

    public async Task<ServiceResult> Handle(DecideAssessmentPaperCommand c, CancellationToken ct)
    {
        var admin = await CurrentAdmin(ct);
        if (admin is null) return ServiceResult.Forbidden();
        var paper = await db.TestPapers.Include(p => p.Questions)
            .SingleOrDefaultAsync(p => p.Id == c.AssessmentId, ct);
        if (paper is null) return ServiceResult.NotFound();
        var result = c.Approve ? admin.ApproveTest(paper) : admin.RejectTest(paper);
        if (result.IsSuccess) await db.SaveChangesAsync(ct);
        return result;
    }

    public async Task<ServiceResult<AssessmentAttemptDetails>> Handle(
        StartAssessmentAttemptCommand c, CancellationToken ct)
    {
        var user = await LoadCurrentUser(ct);
        if (user is null) return ServiceResult<AssessmentAttemptDetails>.Unauthorized();
        var paper = await LoadPaper(c.AssessmentId, ct);
        if (paper is null) return ServiceResult<AssessmentAttemptDetails>.NotFound();
        var branches = await db.UserBranchSkills.AsNoTracking().Where(b => b.UserId == user.Id).ToListAsync(ct);
        var started = TestAttempt.Start(user, paper, DateTime.UtcNow, branches);
        if (!started.IsSuccess) return FromFailure<AssessmentAttemptDetails>(started.Status, started.Message);
        db.TestAttempts.Add(started.Data!);
        await db.SaveChangesAsync(ct);
        return ServiceResult<AssessmentAttemptDetails>.Success(ToAttempt(started.Data!));
    }

    public async Task<ServiceResult<PageResult<AssessmentAttemptSummary>>> Handle(
        ListMyAssessmentAttemptsQuery q, CancellationToken ct)
    {
        var user = await CurrentUser(ct);
        if (user is null) return ServiceResult<PageResult<AssessmentAttemptSummary>>.Unauthorized();
        return await PageAttempts(db.TestAttempts.AsNoTracking().Include(a => a.TestPaper)
            .Where(a => a.UserId == user.Id).OrderByDescending(a => a.CreateAt), q.Page, q.PageSize, ct);
    }

    public async Task<ServiceResult<PageResult<AssessmentAttemptSummary>>> Handle(
        ListAssessmentAttemptsQuery q, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId)
            return ServiceResult<PageResult<AssessmentAttemptSummary>>.Unauthorized();
        var paper = await db.TestPapers.AsNoTracking().SingleOrDefaultAsync(p => p.Id == q.AssessmentId, ct);
        if (paper is null) return ServiceResult<PageResult<AssessmentAttemptSummary>>.NotFound();
        if ((await CurrentUser(ct))?.Id != paper.AuthorId && await CurrentAdmin(ct) is null)
            return ServiceResult<PageResult<AssessmentAttemptSummary>>.Forbidden();
        return await PageAttempts(db.TestAttempts.AsNoTracking().Include(a => a.TestPaper)
            .Where(a => a.TestPaperId == paper.Id).OrderByDescending(a => a.CreateAt),
            q.Page, q.PageSize, ct);
    }

    public async Task<ServiceResult<AssessmentAttemptDetails>> Handle(GetAssessmentAttemptQuery q, CancellationToken ct)
    {
        var attempt = await LoadAttempt(q.AttemptId, ct);
        if (attempt is null) return ServiceResult<AssessmentAttemptDetails>.NotFound();
        var access = await CheckAttemptReadAccess(attempt, ct);
        return access ?? ServiceResult<AssessmentAttemptDetails>.Success(ToAttempt(attempt));
    }

    public async Task<ServiceResult<AssessmentAttemptDetails>> Handle(
        SaveAssessmentAnswerCommand c, CancellationToken ct)
    {
        var attempt = await LoadAttempt(c.AttemptId, ct);
        if (attempt is null) return ServiceResult<AssessmentAttemptDetails>.NotFound();
        var access = await CheckAttemptOwner(attempt, ct);
        if (access is not null) return access;

        var request = c.Request;
        var question = attempt.TestPaper.Questions.FirstOrDefault(q => q.Id == request.QuestionId);
        if (question is null) return ServiceResult<AssessmentAttemptDetails>.NotFound("Không tìm thấy câu hỏi.");
        var now = DateTime.UtcNow;
        var result = question.Type switch
        {
            QuestionType.MultipleChoice => attempt.AnswerChoice(question.Id,
                request.OptionIds ?? Array.Empty<Guid>(), now),
            QuestionType.Essay => attempt.AnswerEssay(question.Id, request.Text ?? string.Empty, now),
            QuestionType.FileUpload => attempt.AnswerFile(question.Id, request.FileId ?? string.Empty,
                request.FileName ?? string.Empty, now),
            _ => ServiceResult.Failure("Kiểu câu hỏi không hợp lệ.")
        };
        if (!result.IsSuccess) return FromFailure<AssessmentAttemptDetails>(result);
        await db.SaveChangesAsync(ct);
        return ServiceResult<AssessmentAttemptDetails>.Success(ToAttempt(attempt));
    }

    public async Task<ServiceResult<AssessmentAttemptDetails>> Handle(
        SubmitAssessmentAttemptCommand c, CancellationToken ct)
    {
        var attempt = await LoadAttempt(c.AttemptId, ct);
        if (attempt is null) return ServiceResult<AssessmentAttemptDetails>.NotFound();
        var access = await CheckAttemptOwner(attempt, ct);
        if (access is not null) return access;
        var result = attempt.Submit();
        if (!result.IsSuccess) return FromFailure<AssessmentAttemptDetails>(result);
        if (attempt.Progress == AttemptStatus.Graded)
        {
            var user = await db.Users.Include(u => u.Skills)
                .SingleOrDefaultAsync(u => u.Id == attempt.UserId, ct);
            if (user is null) return ServiceResult<AssessmentAttemptDetails>.NotFound();
            var applied = user.ApplyTestResult(attempt);
            if (!applied.IsSuccess) return FromFailure<AssessmentAttemptDetails>(applied);
        }
        await db.SaveChangesAsync(ct);
        return ServiceResult<AssessmentAttemptDetails>.Success(ToAttempt(attempt), result.Message);
    }

    public async Task<ServiceResult<AssessmentAttemptDetails>> Handle(
        GradeAssessmentAnswerCommand c, CancellationToken ct)
    {
        var admin = await CurrentAdmin(ct);
        if (admin is null) return ServiceResult<AssessmentAttemptDetails>.Forbidden();
        var attempt = await LoadAttempt(c.AttemptId, ct);
        if (attempt is null) return ServiceResult<AssessmentAttemptDetails>.NotFound();
        var result = admin.GradeAnswer(attempt, c.Request.QuestionId, c.Request.Score);
        if (!result.IsSuccess) return FromFailure<AssessmentAttemptDetails>(result);
        if (attempt.Progress == AttemptStatus.Graded && !attempt.IsResultApplied)
        {
            var user = await db.Users.Include(u => u.Skills)
                .SingleOrDefaultAsync(u => u.Id == attempt.UserId, ct);
            if (user is null) return ServiceResult<AssessmentAttemptDetails>.NotFound();
            var applied = user.ApplyTestResult(attempt);
            if (!applied.IsSuccess) return FromFailure<AssessmentAttemptDetails>(applied);
        }
        await db.SaveChangesAsync(ct);
        return ServiceResult<AssessmentAttemptDetails>.Success(ToAttempt(attempt), result.Message);
    }

    private async Task<ServiceResult> AddBranchQuestion(TestPaper paper, Guid branchId,
        AddAssessmentQuestionRequest request, (string Content, bool IsCorrect)[]? options, CancellationToken ct)
    {
        var skills = await db.Skills.AsNoTracking().ToDictionaryAsync(s => s.Id, ct);
        if (!skills.TryGetValue(branchId, out var branch))
            return ServiceResult.NotFound("Không tìm thấy kỹ năng nhánh.");
        return paper.AddBranchQuestion(branch, skills, request.Content, request.Type, request.Points, options);
    }

    private async Task<User?> CurrentUser(CancellationToken ct)
    {
        if (session.GetUserId() is not { } id) return null;
        return await db.Users.AsNoTracking().SingleOrDefaultAsync(
            u => u.Id == id && u.Status == EntityStatus.Active, ct);
    }

    private async Task<User?> LoadCurrentUser(CancellationToken ct)
    {
        if (session.GetUserId() is not { } id) return null;
        return await db.Users.Include(u => u.Skills).Include(u => u.BranchSkills)
            .SingleOrDefaultAsync(u => u.Id == id && u.Status == EntityStatus.Active, ct);
    }

    private async Task<Admin?> CurrentAdmin(CancellationToken ct)
    {
        if (session.GetUserId() is not { } id) return null;
        return await db.Admins.SingleOrDefaultAsync(a => a.Id == id && a.Status == EntityStatus.Active, ct);
    }

    private async Task<TestPaper?> LoadPaper(Guid id, CancellationToken ct) =>
        await db.TestPapers.Include(p => p.Questions).ThenInclude(q => q.Options)
            .SingleOrDefaultAsync(p => p.Id == id, ct);

    private async Task<TestAttempt?> LoadAttempt(Guid id, CancellationToken ct) =>
        await db.TestAttempts.Include(a => a.Answers)
            .Include(a => a.TestPaper).ThenInclude(p => p.Questions).ThenInclude(q => q.Options)
            .SingleOrDefaultAsync(a => a.Id == id, ct);

    private async Task<ServiceResult<AssessmentAttemptDetails>?> CheckAttemptOwner(
        TestAttempt attempt, CancellationToken ct)
    {
        if (session.GetUserId() is not { } id) return ServiceResult<AssessmentAttemptDetails>.Unauthorized();
        if (attempt.UserId == id && await CurrentUser(ct) is not null) return null;
        return ServiceResult<AssessmentAttemptDetails>.Forbidden();
    }

    private async Task<ServiceResult<AssessmentAttemptDetails>?> CheckAttemptReadAccess(
        TestAttempt attempt, CancellationToken ct)
    {
        if (session.GetUserId() is not { } id) return ServiceResult<AssessmentAttemptDetails>.Unauthorized();
        if (attempt.UserId == id && await CurrentUser(ct) is not null) return null;
        if (attempt.TestPaper.AuthorId == id && await CurrentUser(ct) is not null) return null;
        return await CurrentAdmin(ct) is not null
            ? null
            : ServiceResult<AssessmentAttemptDetails>.Forbidden();
    }

    private async Task<ServiceResult<AssessmentPaperDetails>> PaperDetails(TestPaper paper, CancellationToken ct)
    {
        var skill = await db.Skills.AsNoTracking().SingleOrDefaultAsync(s => s.Id == paper.SkillId, ct);
        if (skill is null) return ServiceResult<AssessmentPaperDetails>.NotFound("Không tìm thấy kỹ năng.");
        return ServiceResult<AssessmentPaperDetails>.Success(new(
            ToSummary(paper, skill.SkillName, skill.Category.ToString()),
            paper.Questions.Select(ToQuestion).ToArray()));
    }

    private async Task<ServiceResult<PageResult<AssessmentPaperSummary>>> PagePapers(
        IOrderedQueryable<TestPaper> source, int page, int pageSize, CancellationToken ct)
    {
        var (p, size) = Normalize(page, pageSize);
        var total = await source.CountAsync(ct);
        var papers = await source.Skip((p - 1) * size).Take(size).ToListAsync(ct);
        var skillIds = papers.Select(x => x.SkillId).Distinct().ToArray();
        var skills = await db.Skills.AsNoTracking().Where(s => skillIds.Contains(s.Id))
            .ToDictionaryAsync(s => s.Id, ct);
        var rows = papers.Where(x => skills.ContainsKey(x.SkillId))
            .Select(x => ToSummary(x, skills[x.SkillId].SkillName, skills[x.SkillId].Category.ToString()))
            .ToArray();
        return ServiceResult<PageResult<AssessmentPaperSummary>>.Success(new(rows, p, size, total));
    }

    private static async Task<ServiceResult<PageResult<AssessmentAttemptSummary>>> PageAttempts(
        IOrderedQueryable<TestAttempt> source, int page, int pageSize, CancellationToken ct)
    {
        var (p, size) = Normalize(page, pageSize);
        var total = await source.CountAsync(ct);
        var attempts = await source.Skip((p - 1) * size).Take(size).ToListAsync(ct);
        return ServiceResult<PageResult<AssessmentAttemptSummary>>.Success(new(
            attempts.Select(ToSummary).ToArray(), p, size, total));
    }

    private static (int Page, int Size) Normalize(int page, int pageSize) =>
        (Math.Max(1, page), Math.Clamp(pageSize, 1, 100));

    private static AssessmentPaperSummary ToSummary(TestPaper paper, string skillName, string category) =>
        new(paper.Id, paper.SkillId, skillName, category, paper.Level.ToString(), paper.Title,
            paper.DurationMinutes, paper.PassPercent, paper.Questions.Count, paper.IsApproved);

    private static AssessmentAttemptSummary ToSummary(TestAttempt attempt) =>
        new(attempt.Id, attempt.TestPaperId, attempt.UserId, attempt.TestPaper.Title, attempt.Progress.ToString(),
            attempt.ScorePercent, attempt.IsPassed, Utc(attempt.DeadlineUtc));

    private static AssessmentQuestionDetails ToQuestion(Question question) =>
        new(question.Id, question.Content, question.Type.ToString(), question.Points, question.BranchSkillId,
            question.Options.Select(option => new AssessmentOptionDetails(option.Id, option.Content)).ToArray());

    private static AssessmentAttemptDetails ToAttempt(TestAttempt attempt)
    {
        var questions = attempt.TestPaper.Questions.ToDictionary(q => q.Id);
        var answers = attempt.Answers.Select(answer =>
        {
            questions.TryGetValue(answer.QuestionId, out var question);
            return new AssessmentAttemptAnswerDetails(answer.QuestionId, question?.Content ?? string.Empty,
                question?.Type.ToString() ?? string.Empty, answer.SelectedOptionIds.ToArray(), answer.Text,
                answer.FileId, answer.FileName, answer.Score);
        }).ToArray();
        return new(attempt.Id, attempt.TestPaperId, attempt.UserId, attempt.TestPaper.Title, attempt.Progress.ToString(),
            Utc(attempt.DeadlineUtc), attempt.ScorePercent, attempt.IsPassed, answers);
    }

    private static DateTimeOffset Utc(DateTime value) =>
        new(DateTime.SpecifyKind(value, DateTimeKind.Utc));

    private static ServiceResult<T> FromFailure<T>(ServiceResult result) =>
        FromFailure<T>(result.Status, result.Message);

    private static ServiceResult<T> FromFailure<T>(ResultStatus status, string message) => status switch
    {
        ResultStatus.NotFound => ServiceResult<T>.NotFound(message),
        ResultStatus.Unauthorized => ServiceResult<T>.Unauthorized(message),
        ResultStatus.Forbidden => ServiceResult<T>.Forbidden(message),
        ResultStatus.Conflict => ServiceResult<T>.Conflict(message),
        ResultStatus.Error => ServiceResult<T>.Error(message),
        _ => ServiceResult<T>.Failure(message)
    };
}
