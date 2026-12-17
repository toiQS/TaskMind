using System.Collections.Generic;
using System.Linq;
using ClosedXML.Excel;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.InfrastructorLayer.SeedingDatas
{
    public static class SeedingOrganizationInvitationData
    {
        public const string SheetName = "OrganizationInvitations";

        public static List<OrganizationInvitation> Read(IXLWorksheet sheet)
        {
            var result = new List<OrganizationInvitation>();
            var columns = SeedHelper.Headers(sheet);

            foreach (var row in sheet.RowsUsed().Skip(1)) // bỏ dòng header
            {
                string Get(string column) => SeedHelper.Get(row, columns, column);

                var item = SeedHelper.Create<OrganizationInvitation>();
                SeedHelper.Set(item, "Id", Get("Id"));
                SeedHelper.Set(item, "OrganizationId", Get("OrganizationId"));
                SeedHelper.Set(item, "InvitedUserId", Get("InvitedUserId"));
                SeedHelper.Set(item, "InvitedByAccountId", Get("InvitedByAccountId"));
                SeedHelper.Set(item, "Email", Get("Email"));
                SeedHelper.Set(item, "TokenHash", Get("TokenHash"));
                SeedHelper.Set(item, "MemberType", Get("MemberType"));
                SeedHelper.Set(item, "InvitationStatus", Get("InvitationStatus"));
                SeedHelper.Set(item, "ExpiresAtUtc", Get("ExpiresAtUtc"));
                SeedHelper.Set(item, "AcceptedAtUtc", Get("AcceptedAtUtc"));

                result.Add(item);
            }

            return result;
        }
    }
}
