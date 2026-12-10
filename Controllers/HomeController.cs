using Campusync.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Campusync.Controllers;

[Authorize(Roles = "User")]
public sealed class HomeController(CampusDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        var id = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var reservations = await db.Reservations.Include(x => x.Room).Where(x => x.UserId == id)
            .OrderByDescending(x => x.StartAt).ToListAsync();
        ViewBag.Pending = reservations.Count(x => x.Status == ReservationStatus.Pending);
        ViewBag.Approved = reservations.Count(x => x.Status == ReservationStatus.Approved);
        ViewBag.Rejected = reservations.Count(x => x.Status == ReservationStatus.Rejected);
        ViewBag.Cancelled = reservations.Count(x => x.Status == ReservationStatus.Cancelled);
        return View(reservations.Take(5).ToList());
    }

    [AllowAnonymous]
    public IActionResult Error() => View("Error", new ErrorViewModel { RequestId = HttpContext.TraceIdentifier });
}
