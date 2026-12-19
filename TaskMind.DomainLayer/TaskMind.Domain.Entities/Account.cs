using Microsoft.EntityFrameworkCore;
using TaskMind.DomainLayer.TaskMind.Domain.Commons.Cores;
using TaskMind.DomainLayer.TaskMind.Domain.Commons.Result;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.DomainLayer.TaskMind.Domain.Entities
{
    /// <summary>
    /// Account là lớp cơ sở trừu tượng cho tất cả các loại tài khoản trong hệ thống, bao gồm User, AdminCompany, AdminSchool, AdminSystem, Student, Teacher và Staff.
    /// </summary>
    [Index(nameof(Role), nameof(IsVerified))]
    public abstract class Account : AuditableAggregateRoot
    {
        public AccountRole Role { get; private set; }
        public bool IsVerified { get; protected set; } = false;

        public virtual Profile Profile { get; protected set; } = default!;
        public virtual Security Security { get; protected set; } = default!;

        protected Account() { }

        protected Result InitializeWithCredentials(
            string citizenId,
            string email,
            AccountRole role,
            string passwordHash)
        {

            var profileResult = Profile.CreateProfile(Id, email, citizenId);
            if (!profileResult.IsSuccess)
                return Result.Failure(profileResult.Message);

            var securityResult = Security.Create(Id, passwordHash);
            if (!securityResult.IsSuccess)
                return Result.Failure(securityResult.Message);

            Role = role;
            IsVerified = false;
            Profile = profileResult.Data!;
            Security = securityResult.Data!;

            return Result.Success();
        }

        public Result Verify()
        {
            if (IsVerified)
                return Result.Failure("Account is already verified.");

            IsVerified = true;
            return Result.Success();
        }

        public Result RestoreAccessAfterAppeal()
        {
            if (Status is not (EntityStatus.Paused or EntityStatus.Blocked))
                return Result.Failure("Only paused or blocked accounts can be restored.");

            UpdateStatus(EntityStatus.Active);
            return Result.Success();
        }
    }
}
