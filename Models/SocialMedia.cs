using System;
using System.Collections.Generic;

namespace CloudStorageNet.Models;

public enum FriendRequestStatus
{
    Pending,
    Accepted,
    Declined
}

public class FriendRequest
{
    public int Id { get; set; }

    public string FromUserId { get; set; } = string.Empty;
    public User FromUser { get; set; } = null!;

    public string ToUserId { get; set; } = string.Empty;
    public User ToUser { get; set; } = null!;

    public FriendRequestStatus Status { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class Friendship
{
    public int Id { get; set; }

    public string UserId { get; set; } = string.Empty;
    public User User { get; set; } = null!;

    public string FriendId { get; set; } = string.Empty;
    public User Friend { get; set; } = null!;
}

public class Conversation
{
    public int Id { get; set; }

    public string User1Id { get; set; } = string.Empty;
    public User User1 { get; set; } = null!;

    public string User2Id { get; set; } = string.Empty;
    public User User2 { get; set; } = null!;

    public ICollection<Message> Messages { get; set; } = new List<Message>();
}

public class Message
{
    public int Id { get; set; }

    public int ConversationId { get; set; }
    public Conversation Conversation { get; set; } = null!;

    public string SenderId { get; set; } = string.Empty;
    public User Sender { get; set; } = null!;

    public string Text { get; set; } = string.Empty;
    public DateTime SentAt { get; set; } = DateTime.UtcNow;
    public bool IsDeleted { get; set; }
}

public class PublicFile
{
    public int Id { get; set; }

    public string OwnerId { get; set; } = string.Empty;
    public User Owner { get; set; } = null!;

    public string OriginalFileName { get; set; } = string.Empty;
    public string StoredFileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;

    public bool VisibleToAllFriends { get; set; }

    public ICollection<FileShare> SharedWith { get; set; } = new List<FileShare>();
}

public class FileShare
{
    public int Id { get; set; }

    public int PublicFileId { get; set; }
    public PublicFile PublicFile { get; set; } = null!;

    public string FriendId { get; set; } = string.Empty;
    public User Friend { get; set; } = null!;
}

public class BlockedIp
{
    public int Id { get; set; }
    public string IpAddress { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
