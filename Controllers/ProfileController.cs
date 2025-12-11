using CloudStorageNet.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace CloudStorageNet.Controllers;

[Authorize]
public class ProfileController : Controller
{
    private readonly UserManager<User> _userManager;

    public ProfileController(UserManager<User> userManager)
    {
        _userManager = userManager;
    }

    private string CurrentUserId =>
        User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    public async Task<IActionResult> Me()
    {
        var user = await _userManager.FindByIdAsync(CurrentUserId);
        if (user == null) return NotFound();
        return View("Profile", user);
    }

    [HttpGet]
    public async Task<IActionResult> Edit()
    {
        var user = await _userManager.FindByIdAsync(CurrentUserId);
        if (user == null) return NotFound();

        var model = new ProfileEditViewModel
        {
            DisplayName = user.DisplayName,
            Bio = user.Bio,
            AvatarUrl = user.AvatarUrl
        };

        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(ProfileEditViewModel model)
    {
        var user = await _userManager.FindByIdAsync(CurrentUserId);
        if (user == null) return NotFound();

        user.DisplayName = model.DisplayName;
        user.Bio = model.Bio;
        user.AvatarUrl = model.AvatarUrl;

        await _userManager.UpdateAsync(user);

        return RedirectToAction(nameof(Me));
    }
}
