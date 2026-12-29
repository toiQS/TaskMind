using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System.Text.Json;
using TaskMind.DomainLayers.Entities;
using TaskMind.DomainLayers.Enums;
using TaskMInd.InfrastructureLayer.Datas;

namespace TaskMInd.InfrastructureLayer.Datas;

/// <summary>Nhà trường.</summary>
public sealed class SchoolConfigurations :
    IEntityTypeConfiguration<School>,
    IEntityTypeConfiguration<SchoolMember>,
    IEntityTypeConfiguration<SchoolDepartment>,
    IEntityTypeConfiguration<DepartmentMember>,
    IEntityTypeConfiguration<ClassManagement>,
    IEntityTypeConfiguration<ClassManagementMember>,
    IEntityTypeConfiguration<Subject>,
    IEntityTypeConfiguration<SubjectPrerequisite>,
    IEntityTypeConfiguration<ClassRoom>,
    IEntityTypeConfiguration<ClassRoomMember>,
    IEntityTypeConfiguration<StorageSubmit>,
    IEntityTypeConfiguration<SchoolProject>,
    IEntityTypeConfiguration<AcademicTranscript>,
    IEntityTypeConfiguration<SubTable>,
    IEntityTypeConfiguration<TableRow>
{
    public void Configure(EntityTypeBuilder<School> b)
    {
        b.OwnsOne(x => x.Address);
        b.Navigation(x => x.Address).IsRequired();
        b.HasMany(x => x.Members).WithOne(x => x.School)
            .HasForeignKey(x => x.SchoolId).OnDelete(DeleteBehavior.Cascade);
        b.HasMany(x => x.Departments).WithOne(x => x.School)
            .HasForeignKey(x => x.SchoolId).OnDelete(DeleteBehavior.Cascade);
        b.HasMany(x => x.Chats).WithOne().HasForeignKey(x => x.SchoolId).OnDelete(DeleteBehavior.Restrict);
    }

    public void Configure(EntityTypeBuilder<SchoolMember> b)
    {
        b.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.SchoolId, x.UserId }).IsUnique()
            .HasFilter($"\"Status\" <> {(int)EntityStatus.Deleted}");
    }

    public void Configure(EntityTypeBuilder<SchoolDepartment> b)
    {
        b.HasMany(x => x.Members).WithOne(x => x.SchoolDepartment)
            .HasForeignKey(x => x.DepartmentId).OnDelete(DeleteBehavior.Cascade);
        b.HasMany(x => x.Subjects).WithOne(x => x.SchoolDepartment)
            .HasForeignKey(x => x.DepartmentId).OnDelete(DeleteBehavior.Cascade);
        b.HasMany(x => x.ClassManagements).WithOne(x => x.SchoolDepartment)
            .HasForeignKey(x => x.DepartmentId).OnDelete(DeleteBehavior.Cascade);
        b.HasMany(x => x.ClassRooms).WithOne().HasForeignKey("DepartmentId")
            .IsRequired().OnDelete(DeleteBehavior.Cascade);
    }

    public void Configure(EntityTypeBuilder<DepartmentMember> b)
    {
        b.HasOne(x => x.SchoolMember).WithMany()
            .HasForeignKey(x => x.SchoolMemberId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.DepartmentId, x.SchoolMemberId }).IsUnique();
    }

    public void Configure(EntityTypeBuilder<ClassManagement> b)
    {
        b.HasOne(x => x.DepartmentMember).WithMany()
            .HasForeignKey(x => x.AdviserId).OnDelete(DeleteBehavior.Restrict);
        b.HasMany(x => x.Members).WithOne(x => x.ClassManagement)
            .HasForeignKey(x => x.ClassId).OnDelete(DeleteBehavior.Cascade);
    }

    public void Configure(EntityTypeBuilder<ClassManagementMember> b)
    {
        b.HasOne(x => x.SchoolMember).WithMany()
            .HasForeignKey(x => x.SchoolMemberId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Transcript).WithOne()
            .HasForeignKey<AcademicTranscript>(x => x.ClassManagementMemberId).OnDelete(DeleteBehavior.Cascade);
        b.HasIndex(x => x.SchoolMemberId).IsUnique();
    }

    public void Configure(EntityTypeBuilder<Subject> b)
    {
        b.HasOne(x => x.Skill).WithMany().HasForeignKey(x => x.SkillId).OnDelete(DeleteBehavior.Restrict);
        b.HasMany(x => x.Prerequisites).WithOne(x => x.Subject)
            .HasForeignKey(x => x.SubjectId).OnDelete(DeleteBehavior.Cascade);
    }

    public void Configure(EntityTypeBuilder<SubjectPrerequisite> b)
    {
        b.HasKey(x => new { x.SubjectId, x.RequiredSubjectId });
        b.HasOne(x => x.RequiredSubject).WithMany()
            .HasForeignKey(x => x.RequiredSubjectId).OnDelete(DeleteBehavior.Restrict);
    }

    public void Configure(EntityTypeBuilder<ClassRoom> b)
    {
        b.HasOne(x => x.Subject).WithMany().HasForeignKey(x => x.SubjectId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Lecturer).WithMany().HasForeignKey(x => x.LecturerId).OnDelete(DeleteBehavior.Restrict);
        b.HasMany(x => x.Students).WithOne().HasForeignKey(x => x.ClassRoomId).OnDelete(DeleteBehavior.Cascade);
        b.HasMany(x => x.Exams).WithOne().HasForeignKey(x => x.ClassRoomId).OnDelete(DeleteBehavior.Cascade);
        b.HasMany(x => x.Submits).WithOne().HasForeignKey("ClassRoomId")
            .IsRequired().OnDelete(DeleteBehavior.Cascade);
        b.HasMany(x => x.Projects).WithOne().HasForeignKey(x => x.ClassRoomId).OnDelete(DeleteBehavior.Cascade);
    }

    public void Configure(EntityTypeBuilder<ClassRoomMember> b)
    {
        b.HasOne(x => x.ClassManagementMember).WithMany()
            .HasForeignKey(x => x.ClassManagementMemberId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.ClassRoomId, x.ClassManagementMemberId }).IsUnique();
    }

    public void Configure(EntityTypeBuilder<StorageSubmit> b)
    {
        b.Ref<StorageExam>(nameof(StorageSubmit.ExamId))
            .Ref<ClassManagementMember>(nameof(StorageSubmit.ClassManagementMemberId));
        b.HasIndex(x => new { x.ExamId, x.ClassManagementMemberId }).IsUnique();
    }

    public void Configure(EntityTypeBuilder<SchoolProject> b)
    {
        b.HasOne(x => x.Project).WithMany().HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Restrict);
        b.Ref<ClassManagementMember>(nameof(SchoolProject.ClassManagementMemberId));
        b.HasIndex(x => x.ProjectId).IsUnique();
        b.HasIndex(x => new { x.ClassRoomId, x.ClassManagementMemberId }).IsUnique();
    }

    public void Configure(EntityTypeBuilder<AcademicTranscript> b) =>
        b.HasMany(x => x.SubTables).WithOne()
            .HasForeignKey(x => x.AcademicTranscriptId).OnDelete(DeleteBehavior.Cascade);

    public void Configure(EntityTypeBuilder<SubTable> b)
    {
        b.HasOne(x => x.Subject).WithMany().HasForeignKey(x => x.SubjectId).OnDelete(DeleteBehavior.Restrict);
        b.Ref<ClassRoom>(nameof(SubTable.ClassRoomId));
        b.HasMany(x => x.Rows).WithOne().HasForeignKey(x => x.SubTableId).OnDelete(DeleteBehavior.Cascade);
        b.HasIndex(x => new { x.AcademicTranscriptId, x.ClassRoomId }).IsUnique();
    }

    public void Configure(EntityTypeBuilder<TableRow> b)
    {
        b.HasOne(x => x.StorageExam).WithMany().HasForeignKey(x => x.ExamId).OnDelete(DeleteBehavior.Restrict);
        b.Ref<SchoolProject>(nameof(TableRow.SchoolProjectId));
    }
}
