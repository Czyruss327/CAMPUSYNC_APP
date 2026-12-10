using Campusync.Models;
using Campusync.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Campusync.Controllers;

public sealed class AccountController(CampusDbContext db, PasswordHasher<AppUser> hasher, IConfiguration config) : Controller
{
    [HttpGet]
    public IActionResult Login() => View(new LoginModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var email = (model.Email ?? "").Trim().ToLowerInvariant();
        var user = await db.Users.FirstOrDefaultAsync(x => x.Email.ToLower() == email);
        if (user is null
            || hasher.VerifyHashedPassword(user, user.PasswordHash, model.Password) == PasswordVerificationResult.Failed
            || (model.LoginAs == "Admin") != (user.UserType == "Admin"))
        {
            ModelState.AddModelError("", "The email, password, or selected account type is incorrect.");
            return View(model);
        }
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, UserClaims.Principal(user));
        return RedirectToAction("Index", user.UserType == "Admin" ? "Admin" : "Home");
    }

    [HttpGet]
    public IActionResult Register() => View(new RegisterModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterModel model)
    {
        var domain = (config["InstitutionalEmailDomain"] ?? "pup.edu.ph").Trim().TrimStart('@');
        var email = (model.Email ?? "").Trim().ToLowerInvariant();
        var fullName = (model.FullName ?? "").Trim();
        if (!email.EndsWith("@" + domain, StringComparison.OrdinalIgnoreCase))
            ModelState.AddModelError(nameof(model.Email), $"Use your institutional email ending in @{domain}.");
        if (fullName.Length < 2)
            ModelState.AddModelError(nameof(model.FullName), "Enter a full name with at least 2 characters.");
        if (!new[] { "Student", "Faculty" }.Contains(model.UserType))
            ModelState.AddModelError(nameof(model.UserType), "Choose Student or Faculty.");
        if (email.Length > 0 && await db.Users.AnyAsync(x => x.Email.ToLower() == email))
            ModelState.AddModelError(nameof(model.Email), "An account with this email already exists.");
        if (!ModelState.IsValid) return View(model);
        var user = new AppUser { FullName = fullName, Email = email, UserType = model.UserType };
        user.PasswordHash = hasher.HashPassword(user, model.Password);
        db.Users.Add(user);
        await db.SaveChangesAsync();
        TempData["Success"] = "Your account is ready. Sign in to reserve a room.";
        return RedirectToAction(nameof(Login));
    }

    [HttpPost, Authorize, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(Login));
    }

    [AllowAnonymous]
    public IActionResult AccessDenied() => View();
}
