using Campusync.Models;
using Campusync.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Campusync.Controllers;

[Authorize(Roles = "Admin")]
public sealed class AdminController(CampusDbContext db, IConfiguration config) : Controller
{
    public async Task<IActionResult> Index()
    {
        ViewBag.PendingCount = await db.Reservations.CountAsync(x => x.Status == ReservationStatus.Pending);
        ViewBag.RoomCount = await db.Rooms.CountAsync(x => x.IsActive);
        ViewBag.UserCount = await db.Users.CountAsync(x => x.UserType != "Admin");
        return View(await db.Reservations.Include(x => x.Room).Where(x => x.Status == ReservationStatus.Pending)
            .OrderBy(x => x.StartAt).ToListAsync());
    }

    public async Task<IActionResult> AllReservations(string? status, DateTime? date)
    {
        var q = db.Reservations.Include(x => x.Room).AsQueryable();
        if (Enum.TryParse<ReservationStatus>(status, true, out var parsed)) q = q.Where(x => x.Status == parsed);
        if (date.HasValue) q = q.Where(x => x.StartAt.Date == date.Value.Date);
        ViewBag.Status = status; ViewBag.Date = date?.ToString("yyyy-MM-dd");
        return View(await q.OrderByDescending(x => x.StartAt).ToListAsync());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Review(int id, string decision, string? reason)
    {
        reason = reason?.Trim();
        if (decision == "reject" && (string.IsNullOrWhiteSpace(reason) || reason.Length > 500))
        {
            TempData["Error"] = "Enter a rejection reason between 1 and 500 characters.";
            return RedirectToAction(nameof(Index));
        }
        await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        var r = await db.Reservations.FirstOrDefaultAsync(x => x.Id == id && x.Status == ReservationStatus.Pending);
        if (r is null) return NotFound();
        if (decision == "approve")
        {
            if (await BookingRules.HasConflict(db, r.RoomId, r.StartAt, r.EndAt, r.Id))
            {
                await transaction.RollbackAsync();
                TempData["Error"] = "This request now conflicts with an approved reservation. It remains pending.";
                return RedirectToAction(nameof(Index));
            }
            r.Status = ReservationStatus.Approved;
            r.RejectionReason = null;
            r.ApprovedByUserId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        }
        else if (decision == "reject")
        {
            r.Status = ReservationStatus.Rejected;
            r.RejectionReason = reason;
        }
        else return BadRequest();
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        TempData["Success"] = decision == "approve" ? "Reservation approved." : "Request rejected with your reason.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Rooms()
    {
        ViewBag.Categories = await db.Categories.Include(x => x.Rooms).OrderBy(x => x.Name).ToListAsync();
        return View(await db.Rooms.Include(x => x.Category).OrderBy(x => x.Code).ToListAsync());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveRoom(RoomForm model)
    {
        var code = (model.Code ?? "").Trim().ToUpperInvariant();
        var name = (model.Name ?? "").Trim();
        var location = (model.Location ?? "").Trim();
        if (code.Length is < 1 or > 20) ModelState.AddModelError(nameof(model.Code), "Room code is required and must be at most 20 characters.");
        if (name.Length is < 2 or > 120) ModelState.AddModelError(nameof(model.Name), "Room name must be 2–120 characters after trimming.");
        if (location.Length is < 2 or > 180) ModelState.AddModelError(nameof(model.Location), "Location must be 2–180 characters after trimming.");
        if (!ModelState.IsValid)
        {
            var errors = ModelState.Values.SelectMany(value => value.Errors)
                .Select(error => error.ErrorMessage).Where(message => !string.IsNullOrWhiteSpace(message));
            TempData["Error"] = string.Join(" ", errors.DefaultIfEmpty("Check the room details and try again."));
            return RedirectToAction(nameof(Rooms));
        }
        if (await db.Rooms.AnyAsync(x => x.Code.ToUpper() == code && x.Id != model.Id))
        {
            TempData["Error"] = "That room code is already in use.";
            return RedirectToAction(nameof(Rooms));
        }
        if (!await db.Categories.AnyAsync(x => x.Id == model.CategoryId))
        {
            TempData["Error"] = "Choose a valid room category.";
            return RedirectToAction(nameof(Rooms));
        }
        var room = model.Id.HasValue ? await db.Rooms.FindAsync(model.Id.Value) : new Room();
        if (room is null) return NotFound();
        room.Code = code; room.Name = name; room.Location = location;
        room.Capacity = model.Capacity; room.CategoryId = model.CategoryId; room.IsActive = model.IsActive; room.IsAirConditioned = model.IsAirConditioned;
        if (!model.Id.HasValue) db.Rooms.Add(room);
        await db.SaveChangesAsync();
        TempData["Success"] = model.Id.HasValue ? "Room updated." : "Room added.";
        return RedirectToAction(nameof(Rooms));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveRoom(int id)
    {
        var room = await db.Rooms.FindAsync(id);
        if (room is null) return NotFound();
        if (await db.Reservations.AnyAsync(x => x.RoomId == id))
        {
            room.IsActive = false;
            TempData["Success"] = "Room has reservation history, so it was marked inactive.";
        }
        else
        {
            db.Rooms.Remove(room);
            TempData["Success"] = "Room removed.";
        }
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Rooms));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddCategory(string name)
    {
        name = (name ?? "").Trim();
        if (name.Length is < 2 or > 80 || await db.Categories.AnyAsync(x => x.Name.ToUpper() == name.ToUpper()))
            TempData["Error"] = "Enter a unique category name (2–80 characters).";
        else { db.Categories.Add(new RoomCategory { Name = name }); await db.SaveChangesAsync(); TempData["Success"] = "Category added."; }
        return RedirectToAction(nameof(Rooms));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveCategory(int id, string name)
    {
        name = (name ?? "").Trim();
        var category = await db.Categories.FindAsync(id);
        if (category is null) return NotFound();
        if (name.Length is < 2 or > 80 || await db.Categories.AnyAsync(x => x.Name.ToUpper() == name.ToUpper() && x.Id != id))
            TempData["Error"] = "Enter a unique category name (2–80 characters).";
        else { category.Name = name; await db.SaveChangesAsync(); TempData["Success"] = "Category updated."; }
        return RedirectToAction(nameof(Rooms));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveCategory(int id)
    {
        var category = await db.Categories.Include(x => x.Rooms).FirstOrDefaultAsync(x => x.Id == id);
        if (category is null) return NotFound();
        if (category.Rooms.Count > 0) TempData["Error"] = "Move rooms to another category before removing this one.";
        else { db.Categories.Remove(category); await db.SaveChangesAsync(); TempData["Success"] = "Category removed."; }
        return RedirectToAction(nameof(Rooms));
    }

    public async Task<IActionResult> Users() => View(await db.Users.OrderBy(x => x.FullName).ToListAsync());

    [HttpGet]
    public async Task<IActionResult> CreateReservation()
    {
        await LoadReservationLists();
        return View(new AdminReservationForm { Date = CampusTime.Today.AddDays(1) });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateReservation(AdminReservationForm model)
    {
        var room = await db.Rooms.FirstOrDefaultAsync(x => x.Id == model.RoomId && x.IsActive);
        var user = model.UserId.HasValue ? await db.Users.FindAsync(model.UserId.Value) : null;
        if (room is null) ModelState.AddModelError(nameof(model.RoomId), "Choose an active room.");
        if (model.UserId.HasValue && (user is null || user.UserType == "Admin")) ModelState.AddModelError(nameof(model.UserId), "Choose a registered student or faculty member.");
        if (!model.UserId.HasValue && string.IsNullOrWhiteSpace(model.WalkInName)) ModelState.AddModelError(nameof(model.WalkInName), "Enter the walk-in person's name.");
        if (model.UserId.HasValue && !string.IsNullOrWhiteSpace(model.WalkInName)) ModelState.AddModelError(nameof(model.WalkInName), "Choose either a registered user or a walk-in requester, not both.");
        if (!ModelState.IsValid) { await LoadReservationLists(); return View(model); }
        var start = model.Date.Date.Add(model.StartTime); var end = model.Date.Date.Add(model.EndTime);
        if (model.Date.Date < CampusTime.Today) ModelState.AddModelError(nameof(model.Date), "Date cannot be in the past.");
        if (end <= start) ModelState.AddModelError(nameof(model.EndTime), "End time must follow start time.");
        if (model.Purpose.Trim().Length < 3 || model.Purpose.Trim().Length > 500) ModelState.AddModelError(nameof(model.Purpose), "Enter a purpose with 3–500 non-space characters.");
        if (model.UserId is null && (model.WalkInName?.Trim().Length ?? 0) is < 2 or > 140) ModelState.AddModelError(nameof(model.WalkInName), "Walk-in name must be 2–140 characters.");
        if (model.Participants < 1) ModelState.AddModelError(nameof(model.Participants), "Participants must be at least one.");
        if (room is not null && model.Participants > room.Capacity) ModelState.AddModelError(nameof(model.Participants), $"This room holds up to {room.Capacity} people.");
        if (TimeSpan.TryParse(config["OperatingHoursStart"], out var opens) && model.StartTime < opens) ModelState.AddModelError(nameof(model.StartTime), $"Room reservations open at {opens.ToString(@"hh\:mm")}.");
        if (TimeSpan.TryParse(config["OperatingHoursEnd"], out var closes) && model.EndTime > closes) ModelState.AddModelError(nameof(model.EndTime), $"Room reservations end by {closes.ToString(@"hh\:mm")}.");
        if (room is not null && await BookingRules.HasConflict(db, room.Id, start, end)) ModelState.AddModelError("", "This room is already reserved for the selected time.");
        if (!ModelState.IsValid) { await LoadReservationLists(); return View(model); }
        await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        if (await BookingRules.HasConflict(db, room!.Id, start, end))
        {
            await transaction.RollbackAsync();
            ModelState.AddModelError("", "This room became unavailable. Nothing was saved.");
            await LoadReservationLists();
            return View(model);
        }
        db.Reservations.Add(new Reservation { UserId = user?.Id, ApprovedByUserId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!),
            RequesterName = user?.FullName ?? model.WalkInName?.Trim() ?? "", RoomId = room!.Id, StartAt = start, EndAt = end,
            Purpose = model.Purpose.Trim(), Participants = model.Participants, Status = ReservationStatus.Approved });
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        TempData["Success"] = "Reservation created and approved.";
        return RedirectToAction(nameof(AllReservations));
    }

    private async Task LoadReservationLists()
    {
        ViewBag.Rooms = await db.Rooms.Where(x => x.IsActive).OrderBy(x => x.Name).ToListAsync();
        ViewBag.Users = await db.Users.Where(x => x.UserType != "Admin").OrderBy(x => x.FullName).ToListAsync();
    }
}
