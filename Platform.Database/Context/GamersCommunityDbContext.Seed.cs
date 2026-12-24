using Microsoft.EntityFrameworkCore;

namespace Platform.Database.Context;

public partial class GamersCommunityDbContext
{
    partial void OnModelCreatingPartial(ModelBuilder modelBuilder)
    {
        ConfigureAuthZ(modelBuilder);
        ConfigureAccounts(modelBuilder);
        ConfigureActivity(modelBuilder);
        ConfigureDeletion(modelBuilder);
        PublicIdConvention.Apply(modelBuilder);
    }
}
