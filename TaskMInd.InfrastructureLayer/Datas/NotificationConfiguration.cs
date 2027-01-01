using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskMind.DomainLayers.Entities.AccountGroups;

namespace TaskMInd.InfrastructureLayer.Datas;

public sealed class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> b)
    {
        b.Ref<Account>(nameof(Notification.RecipientAccountId));
        b.Property(x => x.Title).HasMaxLength(200);
        b.Property(x => x.Message).HasMaxLength(2000);
        b.HasIndex(x => new { x.RecipientAccountId, x.IsRead });
    }
}
