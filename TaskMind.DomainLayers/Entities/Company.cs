using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Enums;
using TaskMind.DomainLayers.ObjectValues;

namespace TaskMind.DomainLayers.Entities
{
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
    }
}