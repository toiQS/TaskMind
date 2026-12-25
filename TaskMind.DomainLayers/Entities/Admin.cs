using System;
using System.Collections.Generic;
using System.Text;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.DomainLayers.Entities.Personals
{
    public class Admin : Account
    {
        public AccountGroup Group { get; private set; } = AccountGroup.Admins;

        private Admin() : base() { }
        public static ServiceResult<Admin> Create(
            string citizenId,
            string email,
            string passwordHash)
        {
            var admin = new Admin();
            var initResult = admin.InitializeWithCredentials(citizenId, email, passwordHash);
            if (!initResult.IsSuccess)
            {
                return ServiceResult<Admin>.Failure(initResult.Message);
            }
            return ServiceResult<Admin>.Success(admin);
        }

    }
}