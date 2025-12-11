using System.Security.Claims;
using CloudStorageNet.Data;
using CloudStorageNet.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;

namespace CloudStorageNet.Controllers;

public class AccountController : Controller
{
    private readonly AppDbContext _db;
    private readonly PasswordHasher<User> _hasher = new();

    public AccountController(AppDbContext db)
    {
        _db = db;
    }

    public IActionResult Login() => View();

    public IActionResult Register() => View();

    [HttpPost]
    public async Task<IActionResult> Register(string username, string password)
    {
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
        {
            TempData["Error"] = "Invalid fields";
            return RedirectToAction(nameof(Register));
        }

        if (await _db.Users.AnyAsync(u => u.UserName == username))
        {
            TempData["Error"] = "Username taken";
            return RedirectToAction(nameof(Register));
        }

        var user = new User { UserName = username };
        user.PasswordHash = _hasher.HashPassword(user, password);

        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        await SignIn(user);
        return RedirectToAction("Index", "Files");
    }

    [HttpPost]
    public async Task<IActionResult> Login(string username, string password)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.UserName == username);
        if (user == null)
        {
            TempData["Error"] = "Wrong login";
            return RedirectToAction(nameof(Login));
        }

        var result = _hasher.VerifyHashedPassword(user, user.PasswordHash, password);
        if (result == PasswordVerificationResult.Failed)
        {
            TempData["Error"] = "Wrong login";
            return RedirectToAction(nameof(Login));
        }

        await SignIn(user);
        return RedirectToAction("Index", "Files");
    }

     // make sure this is at the top

// ...

private async Task SignIn(User user)
{
    var claims = new List<Claim>
    {
        new Claim(ClaimTypes.NameIdentifier, user.Id),                     // Id is string
        new Claim(ClaimTypes.Name, user.UserName ?? string.Empty),
    };

    var principal = new ClaimsPrincipal(
        new ClaimsIdentity(claims, IdentityConstants.ApplicationScheme)
    );

    // Use Identity's application cookie scheme instead of "Cookies"
    await HttpContext.SignInAsync(IdentityConstants.ApplicationScheme, principal);
}

}

