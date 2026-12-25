using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.ObjectValues;

namespace TaskMind.DomainLayers.Entities
{
    /// <summary>Hồ sơ cá nhân của tài khoản.</summary>
    [Owned]
    public class Profile
    {
        [Key]
        public Guid Id { get; private set; }
        public string FirstName { get; private set; } = string.Empty;
        public string LastName { get; private set; } = string.Empty;
        public string NickName { get; private set; } = string.Empty;
        public string ImageUrl { get; private set; } = string.Empty;
        public string Bio { get; private set; } = string.Empty;
        public string Email { get; private set; } = string.Empty;
        public string PhoneNumber { get; private set; } = string.Empty;
        public Address? Address { get; private set; }
        public string CitizenId { get; private set; } = string.Empty;

        private Profile(Guid id, string email, string citizenId)
        {
            Id = id;
            Email = email;
            CitizenId = citizenId;
            NickName = $"user{Guid.NewGuid().ToString().Substring(0, 8)}";
        }

        /// <summary>Tạo hồ sơ mới.</summary>
        public static ServiceResult<Profile> CreateProfile(Guid id, string email, string citizenId)
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                return ServiceResult<Profile>.Failure("Email không được để trống.");
            }
            if (!IsValidCitizenId(citizenId))
            {
                return ServiceResult<Profile>.Failure("Số căn cước công dân phải gồm đúng 12 chữ số.");
            }

            var profile = new Profile(id, email, citizenId);
            return ServiceResult<Profile>.Success(profile);
        }

        /// <summary>Kiểm tra số căn cước công dân gồm 12 chữ số.</summary>
        public static bool IsValidCitizenId(string? citizenId) =>
            citizenId is { Length: 12 } && citizenId.All(character => character is >= '0' and <= '9');

        /// <summary>Cập nhật thông tin cá nhân.</summary>
        public ServiceResult UpdatePersonalInfo(string firstName, string lastName, string? bio, string? imageUrl)
        {
            if (string.IsNullOrWhiteSpace(firstName))
            {
                return ServiceResult.Failure("Tên không được để trống.");
            }
            if (string.IsNullOrWhiteSpace(lastName))
            {
                return ServiceResult.Failure("Họ không được để trống.");
            }

            if (!string.IsNullOrWhiteSpace(imageUrl) && !IsValidImageUrl(imageUrl))
                return ServiceResult.Failure("Đường dẫn ảnh phải là URL HTTP hoặc HTTPS đầy đủ.");

            FirstName = firstName.Trim();
            LastName = lastName.Trim();
            Bio = bio?.Trim() ?? string.Empty;
            ImageUrl = imageUrl?.Trim() ?? string.Empty;

            return ServiceResult.Success();
        }

        /// <summary>Cập nhật thông tin liên hệ.</summary>
        public ServiceResult UpdateContactInfo(string phoneNumber, Address? address)
        {
            if (string.IsNullOrWhiteSpace(phoneNumber))
            {
                return ServiceResult.Failure("Số điện thoại không được để trống.");
            }

            PhoneNumber = phoneNumber.Trim();
            if (address != null)
            {
                Address = address;
            }

            return ServiceResult.Success();
        }

        /// <summary>Cập nhật một phần hồ sơ; tham số null được giữ nguyên.</summary>
        public ServiceResult UpdateProfile(
            string? firstName,
            string? lastName,
            string? nickName,
            string? bio,
            string? imageUrl,
            string? phoneNumber,
            string? street,
            string? city,
            string? country)
        {
            if (firstName is not null && string.IsNullOrWhiteSpace(firstName))
                return ServiceResult.Failure("Tên không được để trống.");
            if (lastName is not null && string.IsNullOrWhiteSpace(lastName))
                return ServiceResult.Failure("Họ không được để trống.");
            if (nickName is not null && string.IsNullOrWhiteSpace(nickName))
                return ServiceResult.Failure("Biệt danh không được để trống.");

            if (!string.IsNullOrWhiteSpace(imageUrl) && !IsValidImageUrl(imageUrl))
                return ServiceResult.Failure("Đường dẫn ảnh phải là URL HTTP hoặc HTTPS đầy đủ.");

            if (firstName is not null)
                FirstName = firstName.Trim();
            if (lastName is not null)
                LastName = lastName.Trim();
            if (nickName is not null)
                NickName = nickName.Trim();
            if (bio is not null)
                Bio = bio.Trim();
            if (imageUrl is not null)
                ImageUrl = imageUrl.Trim();
            if (phoneNumber is not null)
                PhoneNumber = phoneNumber.Trim();

            if (street is not null || city is not null || country is not null)
            {
                Address = new Address(
                    street?.Trim() ?? Address?.Street ?? string.Empty,
                    city?.Trim() ?? Address?.City ?? string.Empty,
                    country?.Trim() ?? Address?.Country ?? string.Empty);
            }

            return ServiceResult.Success();
        }


        private static bool IsValidImageUrl(string value) =>
            Uri.TryCreate(value.Trim(), UriKind.Absolute, out var uri) &&
            (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);

        /// <summary>Kiểm tra liên kết HTTPS thuộc đúng tên miền.</summary>
        private static bool IsValidProfileUrl(string value, string host)
        {
            if (string.IsNullOrWhiteSpace(value)) return true;
            if (!Uri.TryCreate(value.Trim(), UriKind.Absolute, out var uri) ||
                uri.Scheme != Uri.UriSchemeHttps)
                return false;
            var hostname = uri.Host.StartsWith("www.", StringComparison.OrdinalIgnoreCase)
                ? uri.Host[4..]
                : uri.Host;
            return hostname.Equals(host, StringComparison.OrdinalIgnoreCase) ||
                   hostname.EndsWith($".{host}", StringComparison.OrdinalIgnoreCase);
        }
    }

}