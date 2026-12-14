using Microsoft.EntityFrameworkCore;
using Platform.Database.Models;

namespace Platform.Database.Context;

/// <summary>
/// Days each user was active, for the administration dashboard.
/// </summary>
public partial class GamersCommunityDbContext
{
    public virtual DbSet<UserActivityDay> UserActivityDays { get; set; } = null!;

    private static void ConfigureActivity(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<UserActivityDay>(entity =>
        {
            entity.ToTable("UserActivityDays");
            entity.HasKey(e => new { e.IdUser, e.Day });
            entity.HasIndex(e => e.Day);
            entity.Property(e => e.Day).HasColumnType("date");
            entity.HasOne(e => e.IdUserNavigation)
                .WithMany(u => u.ActivityDays)
                .HasForeignKey(e => e.IdUser)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
