using Campusync.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Campusync.Services;

namespace Campusync.Controllers;

[Authorize]
public sealed class RoomsController(CampusDbContext db) : Controller
{
    public async Task<IActionResult> Index(string? q, int? category)
    {
        var rooms = db.Rooms.Include(x => x.Category).Where(x => x.IsActive);
        if (!string.IsNullOrWhiteSpace(q))
            rooms = rooms.Where(x => x.Name.Contains(q) || x.Code.Contains(q) || x.Location.Contains(q));
        if (category.HasValue) rooms = rooms.Where(x => x.CategoryId == category);
        ViewBag.Query = q;
        ViewBag.Category = category;
        ViewBag.Categories = await db.Categories.OrderBy(x => x.Name).ToListAsync();
        return View(await rooms.OrderBy(x => x.Location).ThenBy(x => x.Code).ToListAsync());
    }

    public async Task<IActionResult> Details(int id, DateTime? date)
    {
        var room = await db.Rooms.Include(x => x.Category).FirstOrDefaultAsync(x => x.Id == id && x.IsActive);
        if (room is null) return NotFound();
        var selected = (date ?? CampusTime.Today.AddDays(1)).Date;
        if (selected < CampusTime.Today) selected = CampusTime.Today;
        ViewBag.SelectedDate = selected;
        ViewBag.Reservations = await db.Reservations.Where(x => x.RoomId == id && x.Status == ReservationStatus.Approved
            && x.StartAt.Date == selected).OrderBy(x => x.StartAt).ToListAsync();
        return View(room);
    }
}
