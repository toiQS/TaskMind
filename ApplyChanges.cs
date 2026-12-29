// Chạy tại thư mục chứa file .slnx:  dotnet run ApplyChanges.cs
// Sửa Project.cs, Company.cs, TestPaper.cs. Có đoạn nào không khớp thì không ghi file nào.
#:property PublishAot=false
using System.Text;
using System.Text.RegularExpressions;

const string Dir = "TaskMind.DomainLayers/Entities/";
var output = new Dictionary<string, string>();
var errors = new List<string>();

void Edit(string file, string oldText, string newText)
{
    var path = Dir + file;
    if (!output.TryGetValue(path, out var text)) text = File.ReadAllText(path);
    var pattern = string.Join(@"\s+", oldText.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
        .Select(Regex.Escape));
    var regex = new Regex(pattern);
    var count = regex.Matches(text).Count;
    if (count != 1) { errors.Add($"{file}: tìm thấy {count} chỗ cho \"{oldText.Trim()}\""); return; }
    var newLine = text.Contains("\r\n") ? "\r\n" : "\n";
    var replacement = newText.Replace("\r\n", "\n").Replace("\n", newLine);
    output[path] = regex.Replace(text, _ => replacement);
}

// ---------- Project.cs ----------
Edit("Project.cs", "internal ServiceResult<ProjectMilestone> AddRequirement(string title, int weight)",
    "internal ServiceResult<ProjectMilestone> AddRequirement(string title, int weight, Skill? technology = null)");
Edit("Project.cs", "_requirements.Add(new ProjectMilestoneRequirement(Id, title.Trim(), weight));",
    """
    if (technology is not null && (!technology.IsApproved || technology.Status != EntityStatus.Active ||
                    technology.ParentSkillId is null))
                return ServiceResult<ProjectMilestone>.Failure("Công nghệ phải là nhánh kỹ năng đã duyệt.");
            _requirements.Add(new ProjectMilestoneRequirement(Id, title.Trim(), weight, technology?.Id));
    """);
Edit("Project.cs", """
    [ForeignKey(nameof(AssigneeMemberId))]
    public CompanyProjectMember? AssigneeMember { get; private set; }
    """,
    """
    /// <summary>Nhánh công nghệ dùng cho yêu cầu này.</summary>
            public Guid? SkillId { get; private set; }
    """);
Edit("Project.cs", """
    internal ProjectMilestoneRequirement(Guid milestoneId, string title, int weight)
    {
    """,
    """
    internal ProjectMilestoneRequirement(Guid milestoneId, string title, int weight, Guid? skillId = null)
            {
                SkillId = skillId;
    """);

// ---------- Company.cs ----------
Edit("Company.cs", "public ServiceResult AddRequirement(Guid userId, Guid companyProjectId, Guid milestoneId, string title, int weight)",
    """
    public ServiceResult AddRequirement(Guid userId, Guid companyProjectId, Guid milestoneId, string title,
                int weight, Skill? technology = null)
    """);
Edit("Company.cs", "return From(milestone.AddRequirement(title, weight));",
    "return From(milestone.AddRequirement(title, weight, technology));");
Edit("Company.cs", "internal ServiceResult<TestAttempt> StartTest(User trainee, TestPaper testPaper, DateTime nowUtc)",
    """
    internal ServiceResult<TestAttempt> StartTest(User trainee, TestPaper testPaper, DateTime nowUtc,
                IEnumerable<UserBranchSkill>? branches = null)
    """);
Edit("Company.cs", "var result = TestAttempt.Start(trainee, testPaper, nowUtc);",
    "var result = TestAttempt.Start(trainee, testPaper, nowUtc, branches);");
Edit("Company.cs", "public ServiceResult<TestAttempt> StartTest(User trainee, Guid testPaperId, DateTime nowUtc)",
    """
    public ServiceResult<TestAttempt> StartTest(User trainee, Guid testPaperId, DateTime nowUtc,
                IEnumerable<UserBranchSkill>? branches = null)
    """);
Edit("Company.cs", "return enrollment.StartTest(trainee!, test.TestPaper, nowUtc);",
    "return enrollment.StartTest(trainee!, test.TestPaper, nowUtc, branches);");

// ---------- TestPaper.cs ----------
Edit("TestPaper.cs", "TestPaper.Questions.First(q => q.Id == answer.QuestionId)",
    "Questions.First(q => q.Id == answer.QuestionId)");
Edit("TestPaper.cs", "TestPaper.Questions.First(q => q.Id == questionId)",
    "Questions.First(q => q.Id == questionId)");
Edit("TestPaper.cs", "TestPaper.Questions.Sum(q => q.Points)", "Questions.Sum(q => q.Points)");
Edit("TestPaper.cs", "TestPaper.Questions.FirstOrDefault(q => q.Id == questionId)",
    "Questions.FirstOrDefault(q => q.Id == questionId)");
Edit("TestPaper.cs", "public decimal Points { get; private set; }",
    """
    public decimal Points { get; private set; }
            /// <summary>null là câu chung; có giá trị là câu của một nhánh.</summary>
            public Guid? BranchSkillId { get; internal set; }
    """);
Edit("TestPaper.cs", "public ServiceResult RemoveQuestion(Guid questionId)",
    """
    public ServiceResult AddBranchQuestion(Skill branch, IReadOnlyDictionary<Guid, Skill> skills,
                string content, QuestionType type, decimal points,
                IReadOnlyCollection<(string Content, bool IsCorrect)>? options = null)
            {
                if (branch is null || branch.Id == SkillId || UserBranchSkill.RootOf(branch, skills) != SkillId)
                    return ServiceResult.Failure("Nhánh không thuộc kỹ năng của đề.");
                var result = AddQuestion(content, type, points, options);
                if (result.IsSuccess) _questions[^1].BranchSkillId = branch.Id;
                return result;
            }

            public ServiceResult RemoveQuestion(Guid questionId)
    """);
Edit("TestPaper.cs", "private TestAttempt() { }",
    """
    /// <summary>Các nhánh được đánh dấu lúc bắt đầu thi.</summary>
            public List<Guid> BranchSkillIds { get; private set; } = new();
            private IEnumerable<Question> Questions => TestPaper.Questions
                .Where(q => q.BranchSkillId is not { } id || BranchSkillIds.Contains(id));

            private TestAttempt() { }
    """);
Edit("TestPaper.cs", "public static ServiceResult<TestAttempt> Start(User user, TestPaper testPaper, DateTime nowUtc)",
    """
    public static ServiceResult<TestAttempt> Start(User user, TestPaper testPaper, DateTime nowUtc,
                IEnumerable<UserBranchSkill>? branches = null)
    """);
Edit("TestPaper.cs", "testPaper.MarkAttempted();",
    """
    if (testPaper.Questions.All(q => q.BranchSkillId is not null))
                    return ServiceResult<TestAttempt>.Failure("Đề chưa có câu hỏi chung.");
                testPaper.MarkAttempted();
    """);
Edit("TestPaper.cs", "TestPaper = testPaper,",
    """
    TestPaper = testPaper,
                    BranchSkillIds = (branches ?? Enumerable.Empty<UserBranchSkill>())
                        .Where(b => b.UserId == user.Id && b.RootSkillId == testPaper.SkillId && b.IsMarkedForTest)
                        .Select(b => b.SkillId).ToList(),
    """);

if (errors.Count > 0)
{
    errors.ForEach(Console.WriteLine);
    Console.WriteLine("Chưa ghi file nào.");
    return 1;
}
foreach (var (path, text) in output) File.WriteAllText(path, text, new UTF8Encoding(true));
Console.WriteLine($"Đã sửa {output.Count} file.");
return 0;
