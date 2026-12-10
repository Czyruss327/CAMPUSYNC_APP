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
    public IActionResult Login(string? returnUrl = null) { ViewBag.ReturnUrl = returnUrl; return View(new LoginModel()); }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginModel model, string? returnUrl = null)
    {
        if (!ModelState.IsValid) return View(model);
        var user = await db.Users.FirstOrDefaultAsync(x => x.Email == model.Email.Trim().ToLower());
        if (user is null || hasher.VerifyHashedPassword(user, user.PasswordHash, model.Password) == PasswordVerificationResult.Failed)
        {
            ModelState.AddModelError("", "Invalid email or password.");
            return View(model);
        }
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, UserClaims.Principal(user));
        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl)) return Redirect(returnUrl);
        return RedirectToAction("Index", user.UserType == "Admin" ? "Admin" : "Home");
    }

    [HttpGet]
    public IActionResult Register() => View(new RegisterModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterModel model)
    {
        var domain = config["InstitutionalEmailDomain"] ?? "pup.edu.ph";
        if (!model.Email.Trim().EndsWith("@" + domain, StringComparison.OrdinalIgnoreCase))
            ModelState.AddModelError(nameof(model.Email), $"Use your institutional email ending in @{domain}.");
        if (!new[] { "Student", "Faculty" }.Contains(model.UserType))
            ModelState.AddModelError(nameof(model.UserType), "Choose Student or Faculty.");
        if (await db.Users.AnyAsync(x => x.Email == model.Email.Trim().ToLowerInvariant()))
            ModelState.AddModelError(nameof(model.Email), "An account with this email already exists.");
        if (!ModelState.IsValid) return View(model);
        var user = new AppUser { FullName = model.FullName.Trim(), Email = model.Email.Trim().ToLowerInvariant(), UserType = model.UserType };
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
