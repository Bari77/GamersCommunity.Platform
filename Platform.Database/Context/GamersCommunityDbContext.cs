using Microsoft.EntityFrameworkCore;
using Platform.Database.Models;

namespace Platform.Database.Context;

public partial class GamersCommunityDbContext : DbContext
{
    public GamersCommunityDbContext(DbContextOptions<GamersCommunityDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Banned> Banneds { get; set; } = null!;

    public virtual DbSet<City> Cities { get; set; } = null!;

    public virtual DbSet<Country> Countries { get; set; } = null!;

    public virtual DbSet<Event> Events { get; set; } = null!;

    public virtual DbSet<EventsUsersInterest> EventsUsersInterests { get; set; } = null!;

    public virtual DbSet<EventsUsersStatus> EventsUsersStatuses { get; set; } = null!;

    public virtual DbSet<Friend> Friends { get; set; } = null!;

    public virtual DbSet<Conversation> Conversations { get; set; } = null!;

    public virtual DbSet<ConversationMember> ConversationMembers { get; set; } = null!;

    public virtual DbSet<FriendStatus> FriendStatuses { get; set; } = null!;

    public virtual DbSet<Game> Games { get; set; } = null!;

    public virtual DbSet<GameRole> GameRoles { get; set; } = null!;

    public virtual DbSet<GameType> GameTypes { get; set; } = null!;

    public virtual DbSet<GroupRole> GroupRoles { get; set; } = null!;

    public virtual DbSet<Message> Messages { get; set; } = null!;

    public virtual DbSet<Notification> Notifications { get; set; } = null!;

    public virtual DbSet<NotificationPreference> NotificationPreferences { get; set; } = null!;

    public virtual DbSet<Post> Posts { get; set; } = null!;

    public virtual DbSet<PostStatus> PostStatuses { get; set; } = null!;

    public virtual DbSet<Report> Reports { get; set; } = null!;

    public virtual DbSet<SiteRole> SiteRoles { get; set; } = null!;

    public virtual DbSet<User> Users { get; set; } = null!;

    public virtual DbSet<UserGameRole> UserGameRoles { get; set; } = null!;

    public virtual DbSet<UserGroupRole> UserGroupRoles { get; set; } = null!;

    public virtual DbSet<UserSiteRole> UserSiteRoles { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Banned>(entity =>
        {
            entity.ToTable("Banned");

            entity.Property(e => e.BeginDate).HasColumnType("datetime");
            entity.Property(e => e.CreationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.EndDate).HasColumnType("datetime");
            entity.Property(e => e.Entitled).HasMaxLength(255);
            entity.Property(e => e.Kind).HasMaxLength(16).IsRequired();
            entity.Property(e => e.Rule).HasMaxLength(32);
            entity.Property(e => e.RevokedAt).HasColumnType("datetime");
            entity.Property(e => e.ModificationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");

            entity.HasIndex(e => new { e.IdUserBan, e.Kind, e.RevokedAt });

            entity.HasOne(d => d.IdModoNavigation).WithMany(p => p.BannedIdModoNavigations)
                .HasForeignKey(d => d.IdModo)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Banned_Modo");

            entity.HasOne(d => d.IdUserBanNavigation).WithMany(p => p.BannedIdUserBanNavigations)
                .HasForeignKey(d => d.IdUserBan)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Banned_Users");
        });

        modelBuilder.Entity<City>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK_City");

            entity.Property(e => e.CreationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.ModificationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.Name).HasMaxLength(100);
            entity.Property(e => e.PostalCode).HasColumnType("numeric(10, 0)");

            entity.HasOne(d => d.IdCountryNavigation).WithMany(p => p.Cities)
                .HasForeignKey(d => d.IdCountry)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_City_Countries");
        });

        modelBuilder.Entity<Country>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK_Country");

            entity.Property(e => e.CreationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.ModificationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.Name).HasMaxLength(255);
        });

        modelBuilder.Entity<Event>(entity =>
        {
            entity.Property(e => e.Address).HasMaxLength(255);
            entity.Property(e => e.BeginDate).HasColumnType("datetime");
            entity.Property(e => e.CreationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.Description).HasColumnType("text");
            entity.Property(e => e.EndDate).HasColumnType("datetime");
            entity.Property(e => e.Image).HasMaxLength(255);
            entity.Property(e => e.Link).HasMaxLength(255);
            entity.Property(e => e.ModificationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.PlaceName).HasMaxLength(255);
            entity.Property(e => e.Title).HasMaxLength(255);

            entity.HasOne(d => d.IdCityNavigation).WithMany(p => p.Events)
                .HasForeignKey(d => d.IdCity)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Events_City");
        });

        modelBuilder.Entity<EventsUsersInterest>(entity =>
        {
            entity.ToTable("EventsUsersInterest");

            entity.Property(e => e.CreationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.ModificationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");

            entity.HasOne(d => d.IdEventNavigation).WithMany(p => p.EventsUsersInterests)
                .HasForeignKey(d => d.IdEvent)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_EventsUsersInterest_Events");

            entity.HasOne(d => d.IdStatusNavigation).WithMany(p => p.EventsUsersInterests)
                .HasForeignKey(d => d.IdStatus)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_EventsUsersInterest_EventsTypeStatusUser");

            entity.HasOne(d => d.IdUserNavigation).WithMany(p => p.EventsUsersInterests)
                .HasForeignKey(d => d.IdUser)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_EventsUsersInterest_Users");
        });

        modelBuilder.Entity<EventsUsersStatus>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK_Id");

            entity.ToTable("EventsUsersStatus");

            entity.Property(e => e.CreationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.Entitled).HasMaxLength(150);
            entity.Property(e => e.ModificationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
        });

        modelBuilder.Entity<Friend>(entity =>
        {
            entity.ToTable("Friend");

            entity.Property(e => e.CreationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.ModificationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");

            entity.HasOne(d => d.IdFriendAskingNavigation).WithMany(p => p.FriendIdFriendAskingNavigations)
                .HasForeignKey(d => d.IdFriendAsking)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Friend_UsersAsking");

            entity.HasOne(d => d.IdFriendReceiveNavigation).WithMany(p => p.FriendIdFriendReceiveNavigations)
                .HasForeignKey(d => d.IdFriendReceive)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Friend_UsersReceive");

            entity.HasOne(d => d.IdFriendStatusNavigation).WithMany(p => p.Friends)
                .HasForeignKey(d => d.IdFriendStatus)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Friend_FriendRequestStatus");
        });

        modelBuilder.Entity<FriendStatus>(entity =>
        {
            entity.ToTable("FriendStatus");

            entity.Property(e => e.CreationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.Entitled).HasMaxLength(150);
            entity.Property(e => e.ModificationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
        });

        modelBuilder.Entity<Game>(entity =>
        {
            entity.Property(e => e.CreationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.ModificationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.Picture).HasMaxLength(255);
            entity.Property(e => e.Title).HasMaxLength(255);
            entity.Property(e => e.UrlValue).HasMaxLength(255);
            entity.HasIndex(e => e.UrlValue).IsUnique();

            entity.HasOne(d => d.IdTypeNavigation).WithMany(p => p.Games)
                .HasForeignKey(d => d.IdType)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Games_GameType");
        });

        modelBuilder.Entity<GameType>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK_GameType");

            entity.Property(e => e.CreationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.Entitled).HasMaxLength(255);
            entity.Property(e => e.ModificationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
        });

        modelBuilder.Entity<Conversation>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK_Conversation");

            entity.Property(e => e.Kind).HasMaxLength(16).IsRequired();
            entity.Property(e => e.Title).HasMaxLength(80);
            entity.Property(e => e.PictureUrl).HasMaxLength(255);
            entity.Property(e => e.ManagedKey).HasMaxLength(64);
            entity.HasIndex(e => e.ManagedKey, "UQ_Conversations_ManagedKey")
                .IsUnique()
                .HasFilter("[ManagedKey] IS NOT NULL");
            entity.Property(e => e.CreationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.ModificationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");

            entity.HasOne(d => d.IdOwnerNavigation).WithMany(p => p.ConversationsOwned)
                .HasForeignKey(d => d.IdOwner)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("FK_Conversation_Owner");
        });

        modelBuilder.Entity<ConversationMember>(entity =>
        {
            entity.HasKey(e => new { e.IdConversation, e.IdUser });

            entity.Property(e => e.JoinedAt).HasColumnType("datetime");
            entity.Property(e => e.LastReadAt).HasColumnType("datetime");
            entity.Property(e => e.CreationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.ModificationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");

            entity.HasOne(d => d.IdConversationNavigation).WithMany(p => p.Members)
                .HasForeignKey(d => d.IdConversation)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("FK_ConversationMember_Conversation");

            entity.HasOne(d => d.IdUserNavigation).WithMany(p => p.ConversationMembers)
                .HasForeignKey(d => d.IdUser)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("FK_ConversationMember_User");

            entity.HasIndex(e => e.IdUser);
        });

        modelBuilder.Entity<Message>(entity =>
        {
            entity.HasKey(e => e.PublicId)
                .HasName("PK_Message")
                .IsClustered(false);

            entity.HasIndex(e => new { e.CreationDate, e.PublicId })
                .IsClustered();

            entity.HasIndex(e => new { e.IdConversation, e.CreationDate, e.PublicId });

            entity.Property(e => e.Content).HasColumnType("text");
            entity.Property(e => e.Kind)
                .HasMaxLength(32)
                .IsRequired()
                .HasDefaultValue(MessageKind.Text);
            entity.Property(e => e.CreationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.ModificationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");

            entity.HasOne(d => d.IdConversationNavigation).WithMany(p => p.Messages)
                .HasForeignKey(d => d.IdConversation)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("FK_Messages_Conversation");

            entity.HasOne(d => d.IdSenderNavigation).WithMany(p => p.MessageIdSenderNavigations)
                .HasForeignKey(d => d.IdSender)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Messages_Sender");

            entity.HasOne(d => d.ParentMessage).WithMany(p => p.Replies)
                .HasForeignKey(d => d.ParentPublicId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("FK_Messages_Parent");
        });

        modelBuilder.Entity<Notification>(entity =>
        {
            entity.ToTable("Notification");

            entity.Property(e => e.Body).HasMaxLength(2000);
            entity.Property(e => e.CreationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.Kind).HasMaxLength(64);
            entity.Property(e => e.LinkUrl).HasMaxLength(500);
            entity.Property(e => e.ModificationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.PayloadJson).HasColumnType("nvarchar(max)");
            entity.Property(e => e.Title).HasMaxLength(255);

            entity.HasOne(d => d.IdUserNavigation).WithMany(p => p.Notifications)
                .HasForeignKey(d => d.IdUser)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Notification_User");

            entity.HasOne(d => d.IdGameNavigation).WithMany()
                .HasForeignKey(d => d.IdGame)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Notification_Game");
        });

        modelBuilder.Entity<NotificationPreference>(entity =>
        {
            entity.ToTable("NotificationPreference");

            // One row per user, source and kind; nulls included (no filter), so a source has a single switch.
            entity.HasIndex(e => new { e.IdUser, e.IdGame, e.Kind }, "UX_NotificationPreference_User_Game_Kind")
                .IsUnique()
                .HasFilter(null);

            entity.Property(e => e.CreationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.Kind).HasMaxLength(64);
            entity.Property(e => e.ModificationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");

            entity.HasOne(d => d.IdUserNavigation).WithMany(p => p.NotificationPreferences)
                .HasForeignKey(d => d.IdUser)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("FK_NotificationPreference_User");

            entity.HasOne(d => d.IdGameNavigation).WithMany()
                .HasForeignKey(d => d.IdGame)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("FK_NotificationPreference_Game");
        });

        modelBuilder.Entity<Post>(entity =>
        {
            entity.ToTable("Post");

            entity.Property(e => e.Body).HasMaxLength(4000);
            entity.Property(e => e.CreationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.MediaKind).HasMaxLength(32);
            entity.Property(e => e.MediaUrl).HasMaxLength(500);
            entity.Property(e => e.ModificationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");

            entity.HasOne(d => d.IdAuthorNavigation).WithMany(p => p.Posts)
                .HasForeignKey(d => d.IdAuthor)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Post_Author");

            entity.HasOne(d => d.IdStatusNavigation).WithMany(p => p.Posts)
                .HasForeignKey(d => d.IdStatus)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Post_Status");
        });

        modelBuilder.Entity<PostStatus>(entity =>
        {
            entity.ToTable("PostStatus");

            entity.Property(e => e.CreationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.Entitled).HasMaxLength(150);
            entity.Property(e => e.ModificationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
        });

        modelBuilder.Entity<Report>(entity =>
        {
            entity.ToTable("Reports");

            entity.Property(e => e.CreationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.ModificationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.Reason).HasMaxLength(1000).IsRequired();
            entity.Property(e => e.Status).HasMaxLength(16).IsRequired();
            entity.Property(e => e.LinkUrl).HasMaxLength(500);
            entity.Property(e => e.Rule).HasMaxLength(32);
            entity.Property(e => e.Details).HasMaxLength(1000);
            entity.Property(e => e.VisitorName).HasMaxLength(100);
            entity.Property(e => e.VisitorEmail).HasMaxLength(255);
            entity.Property(e => e.DecisionDate).HasColumnType("datetime");

            entity.HasIndex(e => e.Status);
            entity.HasIndex(e => e.IdTarget);

            entity.HasOne(d => d.IdReporterNavigation).WithMany(p => p.ReportIdReporterNavigations)
                .HasForeignKey(d => d.IdReporter)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Reports_Reporter");

            entity.HasOne(d => d.IdTargetNavigation).WithMany(p => p.ReportIdTargetNavigations)
                .HasForeignKey(d => d.IdTarget)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Reports_Target");
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK_Uusers");

            entity.HasIndex(e => e.Mail, "IX_Users").IsUnique();

            entity.Property(e => e.AvatarUrl).HasMaxLength(255);
            entity.Property(e => e.CreationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.Discriminator).HasMaxLength(4);
            entity.Property(e => e.LastConnection).HasColumnType("datetime");
            entity.Property(e => e.Mail).HasMaxLength(255);
            entity.Property(e => e.ModificationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.Nickname).HasMaxLength(50);
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
