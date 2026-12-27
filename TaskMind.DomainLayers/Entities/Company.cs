using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Net.Http.Headers;
using System.Net.NetworkInformation;
using System.Reflection.PortableExecutable;
using System.Runtime;
using System.Text;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Enums;
using TaskMind.DomainLayers.ObjectValues;

namespace TaskMind.DomainLayers.Entities
{
    #region company
    public class Company : EntityBase
    {
        public string CompanyName { get; private set; } = string.Empty;
        public string TaxCode { get; private set; } = string.Empty;
        public Address Address { get; private set; } = new Address();
        public string Email { get; private set; } = string.Empty;
        public string Phone { get; private set; } = string.Empty;
        public DateTime JoinDate { get; private set; }

        public Guid RequestedByUserId { get; private set; }
        [ForeignKey(nameof(RequestedByUserId))]
        public User RequestedByUser { get; private set; } = null!;

        private Company() { }

        private Company(string companyName, string taxCode, string email, string phone,
                Address address, Guid requestedByUserId)
    : base(EntityStatus.Pending)
        {
            CompanyName = companyName;
            TaxCode = taxCode;
            Email = email;
            Phone = phone;
            Address = address;
            JoinDate = DateTime.UtcNow;
            RequestedByUserId = requestedByUserId;
        }



        #region interacts with members of company

        #endregion
        #region interact with company
        /// <summary>Đăng ký công ty mới, chờ duyệt.</summary>
        public static ServiceResult<Company> Create(string companyName, string taxCode,
            string email, string phone, Address address, Guid requestedByUserId)
        {
            if (string.IsNullOrWhiteSpace(companyName))
                return ServiceResult<Company>.Failure("Tên công ty không được để trống.");
            if (string.IsNullOrWhiteSpace(taxCode))
                return ServiceResult<Company>.Failure("Mã số thuế không được để trống.");
            if (string.IsNullOrWhiteSpace(email))
                return ServiceResult<Company>.Failure("Email không được để trống.");
            if (string.IsNullOrWhiteSpace(phone))
                return ServiceResult<Company>.Failure("Số điện thoại không được để trống.");
            if (address is null)
                return ServiceResult<Company>.Failure("Địa chỉ không được để trống.");
            if (requestedByUserId == Guid.Empty)
                return ServiceResult<Company>.Failure("Người yêu cầu không hợp lệ.");

            return ServiceResult<Company>.Success(new Company(companyName.Trim(), taxCode.Trim(),
                email.Trim(), phone.Trim(), address, requestedByUserId));
        }

        /// <summary>Duyệt yêu cầu đăng ký công ty.</summary>
        public ServiceResult Approve()
        {
            if (Status != EntityStatus.Pending)
                return ServiceResult.Conflict("Chỉ duyệt được công ty đang chờ xác nhận.");

            return UpdateStatus(EntityStatus.Active);
        }

        public ServiceResult RejectRegistration()
        {
            if (Status != EntityStatus.Pending)
                return ServiceResult.Failure("Chỉ yêu cầu đăng ký đang chờ mới có thể bị từ chối.");
            return UpdateStatus(EntityStatus.Deleted);
        }

        public ServiceResult Suspend()
        {
            if (Status != Enums.EntityStatus.Active)
                return ServiceResult.Failure("Chỉ công ty đang hoạt động mới có thể tạm ngưng.");
            UpdateStatus(Enums.EntityStatus.Blocked);
            return ServiceResult.Success();
        }
        #endregion

        #region
        #endregion
        #region
        #endregion
        #region
        #endregion
        #region
        #endregion
    }
    #endregion

    #region company member
    public class CompanyMember : EntityBase
    {
        public Guid UserId { get; private set; }
        public Guid CompanyId { get; private set; }
        public CompanyType Type { get; private set; } = CompanyType.None;
        [ForeignKey(nameof(User))]
        public User User { get; private set; }
        [ForeignKey(nameof(Company))]
        public Company Company { get; private set; }
        public bool CanLeave { get; private set; } = false;

        private CompanyMember() { }

        private CompanyMember(Guid userId, Guid companyId, CompanyType type)
        {
            UserId = userId;
            CompanyId = companyId;
            Type = type;
            CanLeave = false;
        }

        public static ServiceResult<CompanyMember> AddMember(Guid userId, Guid companyId, CompanyType type)
        {
            if (userId.Equals(Guid.Empty)) return ServiceResult<CompanyMember>.Failure("");
            if (companyId.Equals(Guid.Empty)) return ServiceResult<CompanyMember>.Failure("");
            if (type.Equals(CompanyType.None)) return ServiceResult<CompanyMember>.Failure("");
            return ServiceResult<CompanyMember>.Success(new CompanyMember(userId, companyId, type));
        }

        public ServiceResult<CompanyMember> LeaveCompany()
        {
            if (!CanLeave) return ServiceResult<CompanyMember>.Failure();
            if (Status != EntityStatus.Active)
                return ServiceResult<CompanyMember>.Failure("");
            UpdateStatus(EntityStatus.Paused);
            return ServiceResult<CompanyMember>.Success(this);
        }


    }
    #endregion

    #region company project
    public class CompanyProject : EntityBase
    {
        public Guid ProjectId { get; private set; }
        public Guid CompanyId { get; private set; }

        [ForeignKey(nameof(Company))]
        public Company Company { get; private set; }
        [ForeignKey(nameof(Project))]
        public Project Project { get; private set; }

        private readonly List<CompanyProjectMember> _members = new();
        public IReadOnlyCollection<CompanyProjectMember> Members => _members.AsReadOnly();

        private CompanyProject() { }

        private CompanyProject(Guid projectId, Guid companyId, Project project, CompanyProjectMember member)
        {
            ProjectId = projectId;
            CompanyId = companyId;
            Project = project;
            _members.Add(member);
        }

        public static ServiceResult<CompanyProject> Create(Guid companyId, string title, string description, Guid createdbyId)
        {
            var project = Project.Create(title, description);
            if (!project.IsSuccess || project.Data == null) return ServiceResult<CompanyProject>.Failure(project.Message);
            var companyProjectMember = CompanyProjectMember.Add(project.Data.Id, createdbyId, ProjectRole.Owner);
            if (!companyProjectMember.IsSuccess || companyProjectMember.Data == null) return ServiceResult<CompanyProject>.Failure(companyProjectMember.Message);
            var companyProject = new CompanyProject(project.Data.Id, companyId, project.Data, companyProjectMember.Data);
            return ServiceResult<CompanyProject>.Success(companyProject);
        }

        #region interacts with members of project

        public ServiceResult<CompanyProject> AddMember(Guid newMemberId, ProjectRole role)
        {
            if (newMemberId.Equals(Guid.Empty)) return ServiceResult<CompanyProject>.Failure();
            var newMember = CompanyProjectMember.Add(this.ProjectId, newMemberId, role);
            if (newMember.Data == null || !newMember.IsSuccess) return ServiceResult<CompanyProject>.Failure(newMember.Message);
            this._members.Add(newMember.Data);
            return ServiceResult<CompanyProject>.Success(this);
            
        }
        public ServiceResult<CompanyProject> RemoveMember(Guid memberId)
        {
            var member = this._members.Where(x => x.Id == memberId).FirstOrDefault();
            if (member.Role == ProjectRole.Owner) return ServiceResult<CompanyProject>.Failure();
            if (member is null) return ServiceResult<CompanyProject>.NotFound();
            var memberResult = member.Leave();
            if (!memberResult.IsSuccess || memberResult.Data is null) return ServiceResult<CompanyProject>.Failure();
            return ServiceResult<CompanyProject>.Success(this);

        }
        public ServiceResult<CompanyProject> ChangeOwner(Guid newOwnerId)
        {
            return ServiceResult<CompanyProject>.Success(this);
        }
        #endregion

        #region interacts with miles of projects

        #endregion

        #region interacts with repostiry

        #endregion
    }
    #endregion

    #region company project member

    public class CompanyProjectMember : EntityBase
    {
        public Guid CompanyProjectId { get; private set;}
        public Guid CompanyMemberId { get; private set; }
        public ProjectRole Role { get; private set; }
        public DateTime JoinedAt { get; private set; }
        public DateTime? LeftAt { get; private set; }
        public bool IsActive => LeftAt == null;


        public CompanyProject CompanyProject { get; private set; }
        public CompanyMember CompanyMember { get; private set; }


        private CompanyProjectMember(Guid projectId, Guid companyMemberId, ProjectRole role)
        {
            CompanyProjectId = projectId;
            CompanyMemberId = companyMemberId;
            Role = role;
        }

        public static ServiceResult<CompanyProjectMember> Add(Guid projectId, Guid memberId, ProjectRole role)
        {
            if (projectId.Equals(Guid.Empty)) return ServiceResult<CompanyProjectMember>.Failure();
            if(memberId.Equals(Guid.Empty)) return ServiceResult<CompanyProjectMember>.Failure();
            if (role.Equals(ProjectRole.None)) return ServiceResult<CompanyProjectMember>.Failure("");
            return ServiceResult<CompanyProjectMember>.Success(new CompanyProjectMember(projectId, memberId, role));
        }

        public ServiceResult<CompanyProjectMember> ChangeRole(ProjectRole newRole)
        {
            if (!IsActive) return ServiceResult<CompanyProjectMember>.Failure("Không thể đổi vai trò của thành viên đã rời dự án.");
            Role = newRole;
            return ServiceResult<CompanyProjectMember>.Success(this);
        }

        public ServiceResult<CompanyProjectMember> Leave()
        {
            if (!IsActive) return ServiceResult<CompanyProjectMember>.Failure("Thành viên đã rời dự án trước đó.");
            LeftAt = DateTime.UtcNow;
            return ServiceResult<CompanyProjectMember>.Success(this);
        }

    }

    #endregion

    #region 

    #endregion

}