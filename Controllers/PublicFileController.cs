using CloudStorageNet.Data;
using CloudStorageNet.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace CloudStorageNet.Controllers;

[Authorize]
public class PublicFileController : Controller
{
    private readonly AppDbContext _db;
    private readonly UserManager<User> _userManager;
    private readonly IWebHostEnvironment _env;

    public PublicFileController(AppDbContext db, UserManager<User> userManager, IWebHostEnvironment env)
    {
        _db = db;
        _userManager = userManager;
        _env = env;
    }

    private string CurrentUserId =>
        User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    private string PublicFilesPath =>
        Path.Combine(_env.WebRootPath, "publicfiles");

    public async Task<IActionResult> MyFiles()
    {
        var userId = CurrentUserId;

        var files = await _db.PublicFiles
            .Include(f => f.SharedWith)
            .Where(f => f.OwnerId == userId)
            .ToListAsync();

        var friends = await _db.Friendships
            .Include(f => f.Friend)
            .Where(f => f.UserId == userId)
            .Select(f => f.Friend)
            .ToListAsync();

        ViewBag.Friends = friends;

        return View(files);
    }

    public async Task<IActionResult> Index()
    {
        var userId = CurrentUserId;

        var friendIds = await _db.Friendships
            .Where(f => f.UserId == userId)
            .Select(f => f.FriendId)
            .ToListAsync();

        var files = await _db.PublicFiles
            .Include(f => f.Owner)
            .Include(f => f.SharedWith)
            .Where(f =>
                friendIds.Contains(f.OwnerId) &&
                (f.VisibleToAllFriends || f.SharedWith.Any(sw => sw.FriendId == userId)))
            .ToListAsync();

        return View(files);
    }

    [HttpPost]
    public async Task<IActionResult> Upload(IFormFile file, bool visibleToAllFriends, List<string>? friendIds)
    {
        if (file == null || file.Length == 0)
            return RedirectToAction(nameof(MyFiles));

        Directory.CreateDirectory(PublicFilesPath);

        var storedName = Guid.NewGuid().ToString("N") + Path.GetExtension(file.FileName);
        var path = Path.Combine(PublicFilesPath, storedName);

        await using (var stream = System.IO.File.Create(path))
        {
            await file.CopyToAsync(stream);
        }

        var publicFile = new PublicFile
        {
            OwnerId = CurrentUserId,
            OriginalFileName = file.FileName,
            StoredFileName = storedName,
            ContentType = file.ContentType,
            VisibleToAllFriends = visibleToAllFriends,
            SharedWith = new List<CloudStorageNet.Models.FileShare>()
        };

        if (!visibleToAllFriends && friendIds != null)
        {
            foreach (var fid in friendIds)
            {
                publicFile.SharedWith.Add(new CloudStorageNet.Models.FileShare
                {
                    FriendId = fid
                });
            }
        }

        _db.PublicFiles.Add(publicFile);
        await _db.SaveChangesAsync();

        return RedirectToAction(nameof(MyFiles));
    }

    public async Task<IActionResult> Download(int id)
    {
        var userId = CurrentUserId;

        var file = await _db.PublicFiles
            .Include(f => f.SharedWith)
            .FirstOrDefaultAsync(f => f.Id == id);

        if (file == null) return NotFound();

        if (file.OwnerId != userId)
        {
            bool isFriend = await _db.Friendships
                .AnyAsync(fr => fr.UserId == userId && fr.FriendId == file.OwnerId);

            if (!isFriend) return Forbid();

            if (!file.VisibleToAllFriends &&
                !file.SharedWith.Any(sw => sw.FriendId == userId))
            {
                return Forbid();
            }
        }

        var path = Path.Combine(PublicFilesPath, file.StoredFileName);
        if (!System.IO.File.Exists(path))
            return NotFound();

        var bytes = await System.IO.File.ReadAllBytesAsync(path);
        var contentType = file.ContentType ?? "application/octet-stream";
        return File(bytes, contentType, file.OriginalFileName);
    }
}
