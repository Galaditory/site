using CloudStorageNet.Models;

namespace CloudStorageNet.Models.Chat;

public class ChatParticipant
{
    public int Id { get; set; }

    public int ConversationId { get; set; }
    public ChatConversation Conversation { get; set; } = null!;

    public string UserId { get; set; } = string.Empty;
    public User User { get; set; } = null!;
}
