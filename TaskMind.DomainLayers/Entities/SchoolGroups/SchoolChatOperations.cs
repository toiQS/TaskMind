using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations.Schema;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities.ChatGroups;
using TaskMind.DomainLayers.Entities.SchoolGroups;
using TaskMind.DomainLayers.Enums;
using TaskMind.DomainLayers.ObjectValues;

namespace TaskMind.DomainLayers.Entities;

public partial class School : EntityBase
{
        #region hội thoại nội bộ cơ sở đào tạo
        private readonly List<Chat> _chats = new();
        public IReadOnlyCollection<Chat> Chats => _chats.AsReadOnly();

        internal bool IsStaff(Guid userId) =>
            IsOperational && FindMember(userId) is { Role: not SchoolRole.Student };

        internal IEnumerable<Guid> AdminUserIds() => _members
            .Where(m => m.Role == SchoolRole.Admin && m.Status == EntityStatus.Active).Select(m => m.UserId);

        internal void SyncChats()
        {
            var active = _members.Where(m => m.Status == EntityStatus.Active).ToDictionary(m => m.Id, m => m.UserId);
            IEnumerable<Guid> Users(IEnumerable<DepartmentMember> staff) => staff
                .Where(m => m.Status == EntityStatus.Active && active.ContainsKey(m.SchoolMemberId))
                .Select(m => active[m.SchoolMemberId]);

            var heads = _departments.SelectMany(d => Users(d.Members.Where(m =>
                m.Title is JobTitle.DepartmentManager or JobTitle.DeputyDepartmentManager)));
            Ensure(ChatKind.Leadership, Id, $"Lãnh đạo - {SchoolName}", AdminUserIds().Concat(heads));

            foreach (var department in _departments)
            {
                Ensure(ChatKind.Department, department.Id, department.Name, Users(department.Members));

                // Dự án môn học: sinh viên và giảng viên phụ trách
                foreach (var room in department.ClassRooms)
                    foreach (var project in room.Projects)
                    {
                        var student = room.Students.FirstOrDefault(s =>
                            s.ClassManagementMemberId == project.ClassManagementMemberId);
                        if (student is null) continue;
                        var studentUserId = student.ClassManagementMember.SchoolMember.UserId;
                        Ensure(ChatKind.Project, project.Id, $"Dự án - {room.NameRoom}",
                            new[] { studentUserId, room.Lecturer.SchoolMember.UserId }
                                .Where(active.ContainsValue));
                    }
            }
        }

        private void Ensure(ChatKind kind, Guid scopeId, string name, IEnumerable<Guid> accountIds)
        {
            var chat = _chats.FirstOrDefault(c => c.Kind == kind && c.ScopeId == scopeId);
            if (chat is null)
            {
                chat = Chat.Create(kind, scopeId, name, schoolId: Id);
                _chats.Add(chat);
            }
            chat.SyncMembers(accountIds);
        }
        #endregion
    
}
