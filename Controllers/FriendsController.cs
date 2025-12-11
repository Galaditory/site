using CloudStorageNet.Data;
using CloudStorageNet.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace CloudStorageNet.Controllers;

[Authorize]
public class FriendsController : Controller
{
    private readonly AppDbContext _db;
    private readonly UserManager<User> _userManager;

    public FriendsController(AppDbContext db, UserManager<User> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    private string CurrentUserId =>
        User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    public async Task<IActionResult> Index()
    {
        var currentUserId = CurrentUserId;

        var friends = await _db.Friendships
            .Include(f => f.Friend)
            .Where(f => f.UserId == currentUserId)
            .ToListAsync();

        var incoming = await _db.FriendRequests
            .Include(fr => fr.FromUser)
            .Where(fr => fr.ToUserId == currentUserId && fr.Status == FriendRequestStatus.Pending)
            .ToListAsync();

        var outgoing = await _db.FriendRequests
            .Include(fr => fr.ToUser)
            .Where(fr => fr.FromUserId == currentUserId && fr.Status == FriendRequestStatus.Pending)
            .ToListAsync();

        var model = new FriendsViewModel
        {
            Friends = friends,
            IncomingRequests = incoming,
            OutgoingRequests = outgoing
        };

        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> SendRequest(string toUserId)
    {
        var currentUserId = CurrentUserId;

        if (currentUserId == toUserId)
            return RedirectToAction("Index");

        bool exists = await _db.FriendRequests.AnyAsync(fr =>
            fr.FromUserId == currentUserId &&
            fr.ToUserId == toUserId &&
            fr.Status == FriendRequestStatus.Pending);

        if (!exists)
        {
            _db.FriendRequests.Add(new FriendRequest
            {
                FromUserId = currentUserId,
                ToUserId = toUserId,
                Status = FriendRequestStatus.Pending
            });
            await _db.SaveChangesAsync();
        }

        return RedirectToAction("Index");
    }

    [HttpPost]
    public async Task<IActionResult> Accept(int requestId)
    {
        var currentUserId = CurrentUserId;

        var req = await _db.FriendRequests.FindAsync(requestId);
        if (req == null || req.ToUserId != currentUserId)
            return Forbid();

        req.Status = FriendRequestStatus.Accepted;

        _db.Friendships.AddRange(
            new Friendship { UserId = req.FromUserId, FriendId = req.ToUserId },
            new Friendship { UserId = req.ToUserId, FriendId = req.FromUserId }
        );

        await _db.SaveChangesAsync();
        return RedirectToAction("Index");
    }

    [HttpPost]
    public async Task<IActionResult> Decline(int requestId)
    {
        var currentUserId = CurrentUserId;

        var req = await _db.FriendRequests.FindAsync(requestId);
        if (req == null || req.ToUserId != currentUserId)
            return Forbid();

        req.Status = FriendRequestStatus.Declined;
        await _db.SaveChangesAsync();
        return RedirectToAction("Index");
    }

    [HttpPost]
    public async Task<IActionResult> RemoveFriend(string friendId)
    {
        var currentUserId = CurrentUserId;

        var links = await _db.Friendships
            .Where(f =>
                (f.UserId == currentUserId && f.FriendId == friendId) ||
                (f.UserId == friendId && f.FriendId == currentUserId))
            .ToListAsync();

        _db.Friendships.RemoveRange(links);
        await _db.SaveChangesAsync();

        return RedirectToAction("Index");
    }
}

public class FriendsViewModel
{
    public List<Friendship> Friends { get; set; } = new();
    public List<FriendRequest> IncomingRequests { get; set; } = new();
    public List<FriendRequest> OutgoingRequests { get; set; } = new();
}
