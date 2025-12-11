using System;
using CloudStorageNet.Models;

namespace CloudStorageNet.Models.Chat;

public class ChatMessage
{
    public int Id { get; set; }

    public int ConversationId { get; set; }
    public ChatConversation Conversation { get; set; } = null!;

    public string UserId { get; set; } = string.Empty;
    public User User { get; set; } = null!;

    public string Text { get; set; } = string.Empty;
    public DateTime SentAt { get; set; }
}
