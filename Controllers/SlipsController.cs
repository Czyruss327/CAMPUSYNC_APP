using Campusync.Models;
using Campusync.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Campusync.Controllers;

[Authorize]
public sealed class SlipsController(CampusDbContext db) : Controller
{
    [HttpGet]
    [ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
    public async Task<IActionResult> Download(int id)
    {
        var reservation = await db.Reservations
            .Include(x => x.Room).ThenInclude(x => x!.Category)
            .Include(x => x.ApprovedByUser)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (reservation is null) return NotFound();
        if (reservation.Status != ReservationStatus.Approved) return Forbid();

        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        if (reservation.UserId != userId && !User.IsInRole("Admin")) return Forbid();

        var approverName = reservation.ApprovedByUser?.FullName ?? "Campusync Administrator";
        var fileName = $"room-occupancy-{SlipPdfGenerator.SlipNumber(reservation)}.pdf";
        return File(SlipPdfGenerator.Create(reservation, approverName), "application/pdf", fileName);
    }
}
