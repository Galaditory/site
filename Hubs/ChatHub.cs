using System;
using System.Security.Claims;
using System.Threading.Tasks;
using CloudStorageNet.Data;
using CloudStorageNet.Models.Chat;
using Microsoft.AspNetCore.SignalR;

namespace CloudStorageNet.Hubs;

public class ChatHub : Hub
{
    private readonly AppDbContext _db;

    public ChatHub(AppDbContext db)
    {
        _db = db;
    }

    public async Task SendMessage(int conversationId, string text)
    {
        var userId = Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        var userName = Context.User?.Identity?.Name ?? "Unknown";

        if (userId == null || string.IsNullOrWhiteSpace(text))
            return;

        var message = new ChatMessage
        {
            ConversationId = conversationId,
            UserId = userId,
            Text = text,
            SentAt = DateTime.UtcNow
        };

        _db.ChatMessages.Add(message);
        await _db.SaveChangesAsync();

        await Clients.Group($"conversation-{conversationId}")
            .SendAsync("ReceiveMessage", new
            {
                conversationId,
                userId,
                userName,
                text,
                sentAt = message.SentAt.ToString("u")
            });
    }

    public override async Task OnConnectedAsync()
    {
        var httpContext = Context.GetHttpContext();
        if (httpContext != null &&
            int.TryParse(httpContext.Request.Query["conversationId"], out var conversationId))
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, $"conversation-{conversationId}");
        }

        await base.OnConnectedAsync();
    }
}
