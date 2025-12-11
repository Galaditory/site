using System.Security.Claims;
using CloudStorageNet.Data;
using CloudStorageNet.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CloudStorageNet.Controllers;

[Authorize]
public class FilesController : Controller
{
    private readonly AppDbContext _db;
    private readonly IWebHostEnvironment _env;
    private readonly IConfiguration _config;

    public FilesController(AppDbContext db, IWebHostEnvironment env, IConfiguration config)
    {
        _db = db;
        _env = env;
        _config = config;
    }

    // Identity user ID is a string now
    private string CurrentUserId =>
        User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    private string UploadsPath =>
        Path.Combine(_env.ContentRootPath, _config["UploadSettings:UploadFolder"]!);

    public async Task<IActionResult> Index()
    {
        var userId = CurrentUserId;

        var files = await _db.Files
            .Where(f => f.UserId == userId)
            .OrderByDescending(f => f.UploadedAt)
            .ToListAsync();

        return View(files);
    }

    [HttpPost]
    public async Task<IActionResult> Upload(IFormFile file)
    {
        if (file == null || file.Length == 0)
        {
            TempData["Error"] = "No file!";
            return RedirectToAction("Index");
        }

        var max = long.Parse(_config["UploadSettings:MaxFileSizeBytes"]!);
        if (file.Length > max)
        {
            TempData["Error"] = "File too large!";
            return RedirectToAction("Index");
        }

        Directory.CreateDirectory(UploadsPath);

        var uniqueName = Guid.NewGuid().ToString("N") + "_" + file.FileName;
        var path = Path.Combine(UploadsPath, uniqueName);

        await using (var stream = System.IO.File.Create(path))
        {
            await file.CopyToAsync(stream);
        }

        var rec = new FileRecord
        {
            UserId = CurrentUserId,           // string user id
            Filename = uniqueName,
            OriginalName = file.FileName,
            Size = file.Length,
            UploadedAt = DateTime.UtcNow
        };

        _db.Files.Add(rec);
        await _db.SaveChangesAsync();

        TempData["Success"] = "Uploaded!";
        return RedirectToAction("Index");
    }

    public async Task<IActionResult> Download(int id)
    {
        var userId = CurrentUserId;

        var file = await _db.Files
            .FirstOrDefaultAsync(f => f.Id == id && f.UserId == userId);

        if (file == null) return NotFound();

        var path = Path.Combine(UploadsPath, file.Filename);

        if (!System.IO.File.Exists(path))
            return NotFound();

        return PhysicalFile(path, "application/octet-stream", file.OriginalName);
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var userId = CurrentUserId;

        var file = await _db.Files
            .FirstOrDefaultAsync(f => f.Id == id && f.UserId == userId);

        if (file == null) return NotFound();

        var path = Path.Combine(UploadsPath, file.Filename);
        if (System.IO.File.Exists(path))
            System.IO.File.Delete(path);

        _db.Files.Remove(file);
        await _db.SaveChangesAsync();

        TempData["Info"] = "Deleted.";
        return RedirectToAction("Index");
    }

    [HttpPost]
    public async Task<IActionResult> MakePublic(int id)
    {
        var userId = CurrentUserId;

        var file = await _db.Files
            .FirstOrDefaultAsync(f => f.Id == id && f.UserId == userId);

        if (file == null) return NotFound();

        if (file.IsPublic == false)
        {
            file.IsPublic = true;
            file.PublicToken ??= Guid.NewGuid().ToString("N");
        }
        else
        {
            file.IsPublic = false;
        }

        await _db.SaveChangesAsync();
        return RedirectToAction("Index");
    }

    // ---- PUBLIC ----
    [AllowAnonymous]
    public async Task<IActionResult> PublicFiles()
    {
        var list = await _db.Files
            .Where(f => f.IsPublic)
            .OrderByDescending(f => f.UploadedAt)
            .ToListAsync();

        return View(list);
    }

    [AllowAnonymous]
    public async Task<IActionResult> Public(string token)
    {
        var file = await _db.Files.FirstOrDefaultAsync(f =>
            f.IsPublic && f.PublicToken == token);

        return file == null ? NotFound() : View(file);
    }

    [AllowAnonymous]
    public async Task<IActionResult> PublicDownload(string token)
    {
        var file = await _db.Files.FirstOrDefaultAsync(f =>
            f.IsPublic && f.PublicToken == token);

        if (file == null) return NotFound();

        var path = Path.Combine(UploadsPath, file.Filename);
        return PhysicalFile(path, "application/octet-stream", file.OriginalName);
    }
}
