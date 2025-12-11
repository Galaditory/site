using CloudStorageNet.Models;
using CloudStorageNet.Models.Chat;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace CloudStorageNet.Data;

public class AppDbContext : IdentityDbContext<User>
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    // ===== Existing tables from your project =====

    public DbSet<FileRecord> Files { get; set; }
    public DbSet<Friend> Friends { get; set; }

    public DbSet<ChatConversation> ChatConversations { get; set; }
    public DbSet<ChatParticipant> ChatParticipants { get; set; }
    public DbSet<ChatMessage> ChatMessages { get; set; }

    // ===== New social / file / admin tables =====

    public DbSet<FriendRequest> FriendRequests { get; set; }
    public DbSet<Friendship> Friendships { get; set; }
    public DbSet<Conversation> Conversations { get; set; }
    public DbSet<Message> Messages { get; set; }
    public DbSet<PublicFile> PublicFiles { get; set; }

    // Fully-qualified so we don’t clash with System.IO.FileShare
    public DbSet<CloudStorageNet.Models.FileShare> FileShares { get; set; }

    public DbSet<BlockedIp> BlockedIps { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    base.OnModelCreating(modelBuilder);

    // ==== NEW: Friendships config ====
    modelBuilder.Entity<Friendship>()
        .HasOne(f => f.User)
        .WithMany(u => u.Friendships)
        .HasForeignKey(f => f.UserId)
        .OnDelete(DeleteBehavior.Restrict);

    modelBuilder.Entity<Friendship>()
        .HasOne(f => f.Friend)
        .WithMany()
        .HasForeignKey(f => f.FriendId)
        .OnDelete(DeleteBehavior.Restrict);

    // ==== NEW: FriendRequests config (this fixes the EF error) ====
    modelBuilder.Entity<FriendRequest>()
        .HasOne(fr => fr.FromUser)
        .WithMany(u => u.SentFriendRequests)
        .HasForeignKey(fr => fr.FromUserId)
        .OnDelete(DeleteBehavior.Restrict);

    modelBuilder.Entity<FriendRequest>()
        .HasOne(fr => fr.ToUser)
        .WithMany(u => u.ReceivedFriendRequests)
        .HasForeignKey(fr => fr.ToUserId)
        .OnDelete(DeleteBehavior.Restrict);

    // ==== ORIGINAL CONFIG FROM YOUR CONTEXT ====
    // USERS
    modelBuilder.Entity<User>()
        .HasIndex(u => u.UserName)
        .IsUnique();

    // FILES
    modelBuilder.Entity<FileRecord>()
        .HasOne(f => f.User)
        .WithMany()
        .HasForeignKey(f => f.UserId)
        .OnDelete(DeleteBehavior.Cascade);

    // FRIENDS
    modelBuilder.Entity<Friend>()
        .HasOne(f => f.User)
        .WithMany()
        .HasForeignKey(f => f.UserId)
        .OnDelete(DeleteBehavior.Cascade);

    modelBuilder.Entity<Friend>()
        .HasOne(f => f.FriendUser)
        .WithMany()
        .HasForeignKey(f => f.FriendUserId)
        .OnDelete(DeleteBehavior.NoAction);

    // PRIVATE CHAT RELATIONS
    modelBuilder.Entity<ChatParticipant>()
        .HasOne(p => p.Conversation)
        .WithMany(c => c.Participants)
        .HasForeignKey(p => p.ConversationId);

    modelBuilder.Entity<ChatMessage>()
        .HasOne(m => m.Conversation)
        .WithMany(c => c.Messages)
        .HasForeignKey(m => m.ConversationId);

    modelBuilder.Entity<ChatMessage>()
        .HasOne(m => m.User)
        .WithMany()
        .HasForeignKey(m => m.UserId);
}
}
