using CloudStorageNet.Data;
using CloudStorageNet.Hubs;
using CloudStorageNet.Models;
using CloudStorageNet.Middleware;   // <- for BlockedIpMiddleware (we’ll add file below)

using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;


var builder = WebApplication.CreateBuilder(args);

// MVC Views + Controllers
builder.Services.AddControllersWithViews();

// Database (SQLite)
builder.Services.AddDbContext<AppDbContext>(options =>
{
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection"));
});

// Identity (users + roles) using our User model
builder.Services.AddIdentity<User, IdentityRole>(options =>
    {
        options.SignIn.RequireConfirmedAccount = false;
    })
    .AddEntityFrameworkStores<AppDbContext>()
    .AddDefaultTokenProviders();

// Configure Identity cookie paths (so it still uses /Account/Login etc.)
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
});


// Session
builder.Services.AddSession();

// SignalR — must be before Build()
builder.Services.AddSignalR();

var app = builder.Build();



using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
    var userManager = services.GetRequiredService<UserManager<User>>();

    const string adminRole = "Admin";
    const string adminEmail = "admin@site.com";
    const string adminPassword = "Admin123!";

    if (!await roleManager.RoleExistsAsync(adminRole))
        await roleManager.CreateAsync(new IdentityRole(adminRole));

    var admin = await userManager.FindByEmailAsync(adminEmail);
    if (admin == null)
    {
        admin = new User
        {
            UserName = adminEmail,
            Email = adminEmail,
            EmailConfirmed = true
        };

        var result = await userManager.CreateAsync(admin, adminPassword);
        if (result.Succeeded)
            await userManager.AddToRoleAsync(admin, adminRole);
    }
}


// Ensure uploads folder exists
var uploadFolder = Path.Combine(app.Environment.ContentRootPath,
    builder.Configuration["UploadSettings:UploadFolder"] ?? "uploads");
Directory.CreateDirectory(uploadFolder);

// Ensure database exists
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
}

// Middleware pipeline
app.UseStaticFiles();

app.UseRouting();

app.UseSession();

app.UseMiddleware<BlockedIpMiddleware>();

app.UseAuthentication();
app.UseAuthorization();

// MVC routes
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Files}/{action=Index}/{id?}");

// SignalR endpoint — MUST match JS: .withUrl("/chathub")
app.MapHub<ChatHub>("/chathub");

app.Run();
