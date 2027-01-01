using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskMind.DomainLayers.Entities;
using TaskMind.DomainLayers.Entities.AccountGroups;
using TaskMind.DomainLayers.Entities.ChatGroups;
using TaskMind.DomainLayers.Entities.CompanyGroups;
using TaskMind.DomainLayers.Entities.ContractGroups;
using TaskMind.DomainLayers.Entities.ProjectGroups;
using TaskMind.DomainLayers.Entities.SkillGroups;
using TaskMind.DomainLayers.Enums;

namespace TaskMInd.InfrastructureLayer.Datas;

/// <summary>Dự án, kho mã nguồn và hội thoại.</summary>
public sealed class ProjectConfigurations :
    IEntityTypeConfiguration<Project>,
    IEntityTypeConfiguration<ProjectMilestone>,
    IEntityTypeConfiguration<ProjectMilestoneRequirement>,
    IEntityTypeConfiguration<PersonalProject>,
    IEntityTypeConfiguration<PersonalProjectMember>,
    IEntityTypeConfiguration<ProjectRepository>,
    IEntityTypeConfiguration<ProjectEnvironment>,
    IEntityTypeConfiguration<ProjectRevision>,
    IEntityTypeConfiguration<RevisionReview>,
    IEntityTypeConfiguration<RevisionPromotion>,
    IEntityTypeConfiguration<LocalProjectWorkspace>,
    IEntityTypeConfiguration<WorkspaceSyncLog>,
    IEntityTypeConfiguration<ProjectLicense>,
    IEntityTypeConfiguration<ProjectPublication>,
    IEntityTypeConfiguration<ProjectReport>,
    IEntityTypeConfiguration<ProjectStaffRequest>,
    IEntityTypeConfiguration<ProjectStaffOffer>,
    IEntityTypeConfiguration<Chat>,
    IEntityTypeConfiguration<ChatMember>,
    IEntityTypeConfiguration<Message>,
    IEntityTypeConfiguration<PartnerChatRequest>
{
    public void Configure(EntityTypeBuilder<Project> b) =>
        b.HasMany(x => x.Milestones).WithOne(x => x.Project)
            .HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Cascade);

    public void Configure(EntityTypeBuilder<ProjectMilestone> b) =>
        b.HasMany(x => x.Requirements).WithOne(x => x.Milestone)
            .HasForeignKey(x => x.MilestoneId).OnDelete(DeleteBehavior.Cascade);

    public void Configure(EntityTypeBuilder<ProjectMilestoneRequirement> b)
    {
        b.Ref<Skill>(nameof(ProjectMilestoneRequirement.SkillId));
        // Không tạo FK: Id có thể là CompanyProjectMember hoặc PersonalProjectMember.
        b.HasIndex(x => x.AssigneeMemberId);
    }

    public void Configure(EntityTypeBuilder<PersonalProject> b)
    {
        b.HasOne(x => x.Project).WithMany().HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => x.ProjectId).IsUnique();
        b.Ref<User>(nameof(PersonalProject.OwnerUserId));
        b.HasOne(x => x.Chat).WithOne().HasForeignKey<PersonalProject>("ChatId").OnDelete(DeleteBehavior.Restrict);
        b.HasMany(x => x.Members).WithOne()
            .HasForeignKey(x => x.PersonalProjectId).OnDelete(DeleteBehavior.Cascade);
    }

    public void Configure(EntityTypeBuilder<PersonalProjectMember> b)
    {
        b.Ref<User>(nameof(PersonalProjectMember.UserId));
        b.HasIndex(x => new { x.PersonalProjectId, x.UserId }).IsUnique();
    }

    public void Configure(EntityTypeBuilder<ProjectRepository> b)
    {
        b.HasMany(x => x.Environments).WithOne(x => x.Repository)
            .HasForeignKey(x => x.RepositoryId).OnDelete(DeleteBehavior.Cascade);
        b.HasMany(x => x.History).WithOne(x => x.Repository)
            .HasForeignKey(x => x.RepositoryId).OnDelete(DeleteBehavior.Cascade);
        b.HasMany(x => x.Workspaces).WithOne(x => x.Repository)
            .HasForeignKey(x => x.RepositoryId).OnDelete(DeleteBehavior.Cascade);
    }

    public void Configure(EntityTypeBuilder<ProjectEnvironment> b)
    {
        b.HasOne(x => x.CurrentRevision).WithMany()
            .HasForeignKey(x => x.CurrentRevisionId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.RepositoryId, x.Type }).IsUnique();
    }

    public void Configure(EntityTypeBuilder<ProjectRevision> b)
    {
        b.HasOne(x => x.Repository).WithMany().HasForeignKey(x => x.RepositoryId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.ParentRevision).WithMany()
            .HasForeignKey(x => x.ParentRevisionId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.AuthorMember).WithMany()
            .HasForeignKey(x => x.AuthorMemberId).OnDelete(DeleteBehavior.Restrict);
        b.OwnsMany(x => x.Files, file =>
        {
            file.ToTable("RevisionFileEntries");
            file.WithOwner().HasForeignKey("RevisionId");
            file.HasKey("RevisionId", nameof(RevisionFile.Path));
        });
        b.HasMany(x => x.Reviews).WithOne(x => x.Revision)
            .HasForeignKey(x => x.RevisionId).OnDelete(DeleteBehavior.Cascade);
    }

    public void Configure(EntityTypeBuilder<RevisionReview> b)
    {
        b.HasOne(x => x.ReviewerMember).WithMany()
            .HasForeignKey(x => x.ReviewerMemberId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.RevisionId, x.ReviewerMemberId, x.Target, x.ApprovedAs }).IsUnique();
    }

    public void Configure(EntityTypeBuilder<RevisionPromotion> b)
    {
        b.HasOne(x => x.Revision).WithMany().HasForeignKey(x => x.RevisionId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.ActorMember).WithMany()
            .HasForeignKey(x => x.ActorMemberId).OnDelete(DeleteBehavior.Restrict);
    }

    public void Configure(EntityTypeBuilder<LocalProjectWorkspace> b)
    {
        b.HasOne(x => x.Member).WithMany().HasForeignKey(x => x.MemberId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.BaseRevision).WithMany()
            .HasForeignKey(x => x.BaseRevisionId).OnDelete(DeleteBehavior.Restrict);
        b.HasMany(x => x.SyncLogs).WithOne().HasForeignKey(x => x.WorkspaceId).OnDelete(DeleteBehavior.Cascade);
        b.HasIndex(x => new { x.RepositoryId, x.MemberId, x.DeviceName }).IsUnique()
            .HasFilter($"\"WorkspaceStatus\" = {(int)LocalWorkspaceStatus.Active}");
    }

    public void Configure(EntityTypeBuilder<WorkspaceSyncLog> b) =>
        b.Ref<ProjectRevision>(nameof(WorkspaceSyncLog.RevisionId));

    public void Configure(EntityTypeBuilder<ProjectLicense> b) =>
        b.Ref<EconomicContract>(nameof(ProjectLicense.ContractId))
            .Ref<CompanyProject>(nameof(ProjectLicense.CompanyProjectId))
            .Ref<Company>(nameof(ProjectLicense.LicenseeCompanyId));

    public void Configure(EntityTypeBuilder<ProjectPublication> b)
    {
        b.HasOne(x => x.Project).WithMany().HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Restrict);
        b.Ref<Company>(nameof(ProjectPublication.CompanyId))
            .Ref<User>(nameof(ProjectPublication.PublishedByUserId));
        b.HasMany(x => x.Reports).WithOne().HasForeignKey(x => x.PublicationId).OnDelete(DeleteBehavior.Cascade);
        b.HasIndex(x => x.ProjectId).IsUnique();
    }

    public void Configure(EntityTypeBuilder<ProjectReport> b) =>
        b.Ref<User>(nameof(ProjectReport.ReporterUserId));

    public void Configure(EntityTypeBuilder<ProjectStaffRequest> b)
    {
        b.Ref<Company>(nameof(ProjectStaffRequest.CompanyId))
            .Ref<CompanyProject>(nameof(ProjectStaffRequest.CompanyProjectId))
            .Ref<Skill>(nameof(ProjectStaffRequest.SkillId));
        b.HasMany(x => x.Offers).WithOne().HasForeignKey(x => x.RequestId).OnDelete(DeleteBehavior.Cascade);
    }

    public void Configure(EntityTypeBuilder<ProjectStaffOffer> b)
    {
        b.Ref<Company>(nameof(ProjectStaffOffer.CompanyId)).Ref<User>(nameof(ProjectStaffOffer.UserId));
        b.HasIndex(x => new { x.RequestId, x.UserId }).IsUnique();
    }

    public void Configure(EntityTypeBuilder<Chat> b)
    {
        b.HasMany(x => x.Members).WithOne().HasForeignKey(x => x.ChatId).OnDelete(DeleteBehavior.Cascade);
        b.HasMany(x => x.Messages).WithOne().HasForeignKey(x => x.ChatId).OnDelete(DeleteBehavior.Cascade);
        b.HasIndex(x => x.DirectKey).IsUnique();
        b.HasIndex(x => new { x.Kind, x.ScopeId });
    }

    public void Configure(EntityTypeBuilder<ChatMember> b)
    {
        b.Ref<Account>(nameof(ChatMember.AccountId));
        b.HasIndex(x => new { x.ChatId, x.AccountId }).IsUnique().HasFilter("\"LeftAtUtc\" IS NULL");
    }

    public void Configure(EntityTypeBuilder<Message> b) => b.Ref<Account>(nameof(Message.SenderId));

    public void Configure(EntityTypeBuilder<PartnerChatRequest> b)
    {
        // FromId/PartnerId có thể là công ty hoặc trường nên không tạo FK.
        b.Ref<User>(nameof(PartnerChatRequest.FromContactUserId))
            .Ref<User>(nameof(PartnerChatRequest.PartnerContactUserId));
        b.HasOne(x => x.Chat).WithOne().HasForeignKey<PartnerChatRequest>("ChatId").OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.FromId, x.PartnerId });
    }
}
