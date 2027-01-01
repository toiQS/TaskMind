using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskMind.DomainLayers.Entities.AccountGroups;
using TaskMind.DomainLayers.Entities.ChatGroups;

namespace TaskMInd.InfrastructureLayer.Datas;

public sealed class AdminChatAccessRequestConfiguration : IEntityTypeConfiguration<AdminChatAccessRequest>
{
    public void Configure(EntityTypeBuilder<AdminChatAccessRequest> builder)
    {
        builder.HasOne<Chat>()
            .WithMany()
            .HasForeignKey(request => request.ChatId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Admin>()
            .WithMany()
            .HasForeignKey(request => request.AdminUserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(request => new { request.ChatId, request.AdminUserId, request.CreateAt });
        builder.Property(request => request.Reason).HasMaxLength(1000).IsRequired();
    }
}
