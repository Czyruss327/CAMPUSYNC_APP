using Campusync.Models;
using Campusync.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Campusync.Controllers;

[Authorize(Roles = "User")]
public sealed class ReservationsController(CampusDbContext db, IConfiguration config) : Controller
{
    private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    public async Task<IActionResult> Index()
    {
        var items = await db.Reservations.Include(x => x.Room).Where(x => x.UserId == CurrentUserId)
            .OrderByDescending(x => x.StartAt).ToListAsync();
        return View(items);
    }

    [HttpGet]
    public async Task<IActionResult> Create(int roomId, DateTime? date)
    {
        var room = await db.Rooms.FirstOrDefaultAsync(x => x.Id == roomId && x.IsActive);
        if (room is null) return NotFound();
        ViewBag.Room = room;
        return View(new ReservationForm { RoomId = roomId, Date = (date ?? CampusTime.Today.AddDays(1)).Date, Participants = 1 });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ReservationForm model)
    {
        var room = await db.Rooms.FirstOrDefaultAsync(x => x.Id == model.RoomId && x.IsActive);
        if (room is null) return NotFound();
        ViewBag.Room = room;
        if (!ModelState.IsValid) return View(model);
        var start = model.Date.Date.Add(model.StartTime);
        var end = model.Date.Date.Add(model.EndTime);
        await ValidateBooking(model, room, start, end);
        if (!ModelState.IsValid) return View(model);
        db.Reservations.Add(new Reservation
        {
            UserId = CurrentUserId, RequesterName = User.Identity!.Name!, RoomId = room.Id,
            StartAt = start, EndAt = end, Purpose = model.Purpose.Trim(), Participants = model.Participants,
            Status = ReservationStatus.Pending, CreatedAt = CampusTime.Now
        });
        await db.SaveChangesAsync();
        TempData["Success"] = "Request submitted. It will stay pending until an administrator reviews it.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var r = await OwnedPending(id);
        if (r is null) return NotFound();
        ViewBag.Room = r.Room;
        ViewBag.Rooms = await db.Rooms.Where(x => x.IsActive).OrderBy(x => x.Name).ToListAsync();
        return View(new ReservationForm { RoomId = r.RoomId, Date = r.StartAt.Date, StartTime = r.StartAt.TimeOfDay, EndTime = r.EndAt.TimeOfDay, Purpose = r.Purpose, Participants = r.Participants });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ReservationForm model)
    {
        var r = await OwnedPending(id);
        if (r is null) return NotFound();
        if (!ModelState.IsValid)
        {
            ViewBag.Room = r.Room;
            ViewBag.Rooms = await db.Rooms.Where(x => x.IsActive).OrderBy(x => x.Name).ToListAsync();
            return View(model);
        }
        var room = await db.Rooms.FirstOrDefaultAsync(x => x.Id == model.RoomId && x.IsActive);
        if (room is null) { ModelState.AddModelError(nameof(model.RoomId), "Choose an active room."); }
        else
        {
            ViewBag.Room = room;
            var start = model.Date.Date.Add(model.StartTime); var end = model.Date.Date.Add(model.EndTime);
            await ValidateBooking(model, room, start, end, r.Id);
            if (ModelState.IsValid)
            {
                r.RoomId = room.Id; r.StartAt = start; r.EndAt = end; r.Purpose = model.Purpose.Trim(); r.Participants = model.Participants;
                await db.SaveChangesAsync();
                TempData["Success"] = "Your pending request was updated.";
                return RedirectToAction(nameof(Index));
            }
        }
        ViewBag.Rooms = await db.Rooms.Where(x => x.IsActive).OrderBy(x => x.Name).ToListAsync();
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var r = await OwnedPending(id);
        if (r is null) return NotFound();
        r.Status = ReservationStatus.Cancelled;
        await db.SaveChangesAsync();
        TempData["Success"] = "Request cancelled.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<Reservation?> OwnedPending(int id) => await db.Reservations.Include(x => x.Room)
        .FirstOrDefaultAsync(x => x.Id == id && x.UserId == CurrentUserId && x.Status == ReservationStatus.Pending);

    private async Task ValidateBooking(ReservationForm model, Room room, DateTime start, DateTime end, int? ignoreId = null)
    {
        if (model.Purpose.Trim().Length < 3)
            ModelState.AddModelError(nameof(model.Purpose), "Enter a purpose with at least 3 non-space characters.");
        if (model.Date.Date < CampusTime.Today) ModelState.AddModelError(nameof(model.Date), "Choose today or a future date.");
        if (end <= start) ModelState.AddModelError(nameof(model.EndTime), "End time must be later than start time.");
        if (model.Participants > room.Capacity) ModelState.AddModelError(nameof(model.Participants), $"This room holds up to {room.Capacity} people.");
        if (TimeSpan.TryParse(config["OperatingHoursStart"], out var opens) && start.TimeOfDay < opens)
            ModelState.AddModelError(nameof(model.StartTime), $"Room reservations open at {opens.ToString(@"hh\:mm")}.");
        if (TimeSpan.TryParse(config["OperatingHoursEnd"], out var closes) && end.TimeOfDay > closes)
            ModelState.AddModelError(nameof(model.EndTime), $"Room reservations end by {closes.ToString(@"hh\:mm")}.");
        if (await BookingRules.HasConflict(db, room.Id, start, end, ignoreId))
            ModelState.AddModelError("", "This room is already reserved for the selected time.");
    }
}
