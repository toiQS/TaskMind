using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Net.NetworkInformation;
using System.Security.Principal;
using System.Text;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Enums;
using TaskMind.DomainLayers.ObjectValues;

namespace TaskMind.DomainLayers.Entities
{

    #region school
    public class School : EntityBase
    {
        public string SchoolName { get; private set; } = string.Empty;
        public string Field { get; private set; } = string.Empty;
        public Address Address { get; private set; } = new Address();
        public string Email { get; private set; } = string.Empty;
        public string Phone { get; private set; } = string.Empty;
        public DateTime JoinDate { get; private set; }
        public bool IsVerified { get; private set; }
    }
    #endregion

    #region school member - thành viên nhà trường
    public class SchoolMember : EntityBase
    {
        public Guid UseId { get; private set; }
        [ForeignKey(nameof(User))]
        public User User { get; private set; }

        public Guid SchooldId { get; private set; }
        [ForeignKey(nameof(School))]
        public School School { get; private set; }

        public SchoolRole Role { get; private set; }
    }
    #endregion

    #region department - phòng ban
    public class Department : EntityBase
    {
        public string Name { get; private set; } = string.Empty;
        public Guid SchoolId { get; private set; }
        public School School { get; private set; }
        public List<DepartmentMember> Members = new List<DepartmentMember>();
        public List<ClassManagement> ClassManagements = new();
        
    }
    #endregion

    #region department member
    public class DepartmentMember : EntityBase
    {
        public Guid SchoolMemberId { get; private set; }
        public Guid DepartmentId { get; private set; }
        public JobTitle Title { get; private set; }

        [ForeignKey(nameof(SchoolMember))]
        public SchoolMember SchoolMember { get; private set; }
        [ForeignKey(nameof(Department))]
        public Department Department { get; private set; }

    }
    #endregion

    #region class management - phân lớp quản lý sinh viên 
    public class ClassManagement : EntityBase
    {
        public string Name { get; private set; }

        public Guid DepartmentId { get; private set; }
        [ForeignKey(nameof(Department))]
        public Department Department { get; private set; }

        public int AcademicYear { get; private set; }
        
        public Guid AdviserId { get; private set; }
        [ForeignKey(nameof(SchoolMember))]
        public DepartmentMember DepartmentMember { get; private set; }
    }
    #endregion

    #region class mamagement member
    public class ClassManagementMember : EntityBase
    {
        public Guid SchoolMemberId { get; private set; }
        [ForeignKey(nameof(SchoolMember))]
        public SchoolMember SchoolMember { get; private set; }


        public Guid ClassId { get; private set; }
        [ForeignKey(nameof(ClassManagement))]
        public ClassManagement ClassManagement { get; private set; }



    }
    #endregion

    #region academic transcript - bảng điểm học tập
    public class AcademicTranscript : EntityBase
    {
        public Guid ClassManagementMemberId { get; private set; }
        
        public ClassManagementMember ClassManagementMember { get; private set; }
    }
    #endregion

    #region bảng con của bảng điểm
    public class SubTable : EntityBase
    {
        public Guid SubjectId { get; private set; }
        [ForeignKey(nameof(Subject))]
        public Subject Subject { get; private set; }

        
    }
    public class TableRow : EntityBase
    {
        public Guid ExamId { get; private set; }
        [ForeignKey(nameof(StorageExam))]
        public StorageExam StorageExam { get; private set; }

        public double Point { get; private set; }
        public RatingExam RatingExam { get; private set; }
    }
    #endregion


    #region subject - môn học
    public class Subject : EntityBase
    {
        public string Name { get; private set; }
        public bool IsOpen { get; private set; }

        public Guid DepartmentId { get; private set; }
        [ForeignKey(nameof(Department))]
        public Department Department { get; private set; }

        public string Description { get; private set; }

    }
    #endregion

    #region classroom - lớp học để học môn học
    public class ClassRoom : EntityBase
    {
        public string NameRoom { get; private set; }
        public Guid LecturerId { get; private set; }
        [ForeignKey(nameof(DepartmentMember))]
        public DepartmentMember DepartmentMember { get; private set; }
        public List<ClassManagementMember> StudentIds { get; private set; } = new();
    }
    #endregion

    #region storage exam - lưu trữ bài kiểm
    public class StorageExam : EntityBase
    {
        public Guid ClassRoomId { get; private set; }
        [ForeignKey(nameof(ClassRoom))]
        public ClassRoom ClassRoom { get; private set; }

        public string Name { get; private set; }
        public string LocalPath { get; private set; } // lưu trữ trên máy
        public string StoragePath { get; private set; } //lưu trữ bộ nhớ khác
    }
    #endregion

    #region storage submit - lưu trữ bài nộp
    public class StorageSubmit : EntityBase
    {
        public Guid ExamId { get; private set; }
        [ForeignKey(nameof(StorageExam))]
        public StorageExam StorageExam { get; private set; }

        public Guid ClassManagementMemberId { get; private set; }
        [ForeignKey(nameof(ClassManagementMember))]
        public ClassManagementMember ClassManagementMember { get; private set; }

        public string LocalPath { get; private set; } // lưu trữ trên máy
        public string StoragePath { get; private set; } //lưu trữ bộ nhớ khác

    }
    #endregion
}
