using GamersCommunity.Core.Outbox;
using Microsoft.EntityFrameworkCore;
using Platform.Database.Models;

namespace Platform.Database.Context;

public partial class GamersCommunityDbContext
{
    public virtual DbSet<BannedEmail> BannedEmails { get; set; } = null!;

    private static void ConfigureDeletion(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<BannedEmail>(entity =>
        {
            entity.ToTable("BannedEmails");
            entity.Property(e => e.Fingerprint).HasMaxLength(64).IsRequired();
            entity.HasIndex(e => e.Fingerprint).IsUnique();
            entity.HasOne<User>().WithMany().HasForeignKey(e => e.IdUser).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<User>().HasIndex(e => e.DeletedAt);
        modelBuilder.AddOutbox();
    }
}
