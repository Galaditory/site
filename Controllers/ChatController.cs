using System.Security.Claims;
using CloudStorageNet.Data;
using CloudStorageNet.Models;
using CloudStorageNet.Models.Chat;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CloudStorageNet.Controllers;

[Authorize]
public class ChatController : Controller
{
    private readonly AppDbContext _db;

    public ChatController(AppDbContext db)
    {
        _db = db;
    }

    private string CurrentUserId =>
        User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var currentUserId = CurrentUserId;

        var users = await _db.Users
            .Where(u => u.Id != currentUserId)
            .ToListAsync();

        return View(users); // Views/Chat/Index.cshtml
    }

    [HttpGet]
    public async Task<IActionResult> WithUser(string friendUserId)
    {
        var currentUserId = CurrentUserId;

        var convo = await _db.ChatConversations
            .Include(c => c.Participants)
            .FirstOrDefaultAsync(c =>
                c.Participants.Count == 2 &&
                c.Participants.Any(p => p.UserId == currentUserId) &&
                c.Participants.Any(p => p.UserId == friendUserId));

        if (convo == null)
        {
            convo = new ChatConversation
            {
                Participants = new List<ChatParticipant>()
            };

            convo.Participants.Add(new ChatParticipant { UserId = currentUserId });
            convo.Participants.Add(new ChatParticipant { UserId = friendUserId });

            _db.ChatConversations.Add(convo);
            await _db.SaveChangesAsync();
        }

        var messages = await _db.ChatMessages
            .Where(m => m.ConversationId == convo.Id)
            .Include(m => m.User)
            .OrderBy(m => m.SentAt)
            .ToListAsync();

        ViewBag.CurrentUserId = currentUserId;
        ViewBag.ConversationId = convo.Id;

        return View("Conversation", messages); // Views/Chat/Conversation.cshtml
    }

    [HttpPost]
    public async Task<IActionResult> SendMessage(int conversationId, string text)
    {
        var currentUserId = CurrentUserId;

        if (string.IsNullOrWhiteSpace(text))
            return RedirectToAction("WithUser", new { friendUserId = currentUserId });

        var msg = new ChatMessage
        {
            ConversationId = conversationId,
            UserId = currentUserId,
            Text = text,
            SentAt = DateTime.UtcNow
        };

        _db.ChatMessages.Add(msg);
        await _db.SaveChangesAsync();

        return RedirectToAction("Open", new { id = conversationId });
    }

    [HttpGet]
    public async Task<IActionResult> Open(int id)
    {
        var currentUserId = CurrentUserId;

        var convo = await _db.ChatConversations
            .Include(c => c.Participants)
            .Include(c => c.Messages)
                .ThenInclude(m => m.User)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (convo == null)
            return NotFound();

        if (!convo.Participants.Any(p => p.UserId == currentUserId))
            return Forbid();

        ViewBag.CurrentUserId = currentUserId;
        ViewBag.ConversationId = convo.Id;

        return View("Conversation", convo.Messages.OrderBy(m => m.SentAt).ToList());
    }
}
