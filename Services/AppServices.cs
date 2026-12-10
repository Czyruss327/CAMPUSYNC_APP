using Campusync.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Campusync.Services;

public static class CampusTime
{
    private static readonly TimeZoneInfo Zone = TimeZoneInfo.FindSystemTimeZoneById(
        OperatingSystem.IsWindows() ? "Singapore Standard Time" : "Asia/Manila");
    public static DateTime Now => TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, Zone);
    public static DateTime Today => Now.Date;
}

public static class BookingRules
{
    public static async Task<bool> HasConflict(CampusDbContext db, int roomId, DateTime start, DateTime end, int? ignoreId = null)
    {
        return await db.Reservations.AnyAsync(r => r.RoomId == roomId && r.Status == ReservationStatus.Approved
            && (ignoreId == null || r.Id != ignoreId)
            && r.StartAt < end && start < r.EndAt);
    }
}

public static class AppSeeder
{
    public static async Task SeedAsync(CampusDbContext db, PasswordHasher<AppUser> hasher)
    {
        await db.Database.MigrateAsync();
        if (!await db.Categories.AnyAsync())
        {
            var classroom = new RoomCategory { Name = "Classroom" };
            var lab = new RoomCategory { Name = "Computer Lab" };
            var hall = new RoomCategory { Name = "Function Hall" };
            db.Categories.AddRange(classroom, lab, hall);
            await db.SaveChangesAsync();
            db.Rooms.AddRange(
                new Room { Code = "201", Name = "Room 201", Location = "Main Building · 2nd floor", Capacity = 40, IsAirConditioned = true, CategoryId = classroom.Id },
                new Room { Code = "204", Name = "Room 204", Location = "Main Building · 2nd floor", Capacity = 38, CategoryId = classroom.Id },
                new Room { Code = "CL-1", Name = "Computer Lab 1", Location = "Technology Building · 2nd floor", Capacity = 40, IsAirConditioned = true, CategoryId = lab.Id },
                new Room { Code = "FH-1", Name = "Function Hall", Location = "Student Center · ground floor", Capacity = 120, IsAirConditioned = true, CategoryId = hall.Id },
                new Room { Code = "101", Name = "Room 101", Location = "Main Building · 1st floor", Capacity = 32, CategoryId = classroom.Id },
                new Room { Code = "302", Name = "Room 302", Location = "Main Building · 3rd floor", Capacity = 35, IsAirConditioned = true, CategoryId = classroom.Id }
            );
            await db.SaveChangesAsync();
        }
        var admin = await db.Users.FirstOrDefaultAsync(x => x.Email == "admin@pup.edu.ph" && x.UserType == "Admin")
            ?? await db.Users.FirstOrDefaultAsync(x => x.Email == "admin@test.com" && x.UserType == "Admin");
        if (admin is null)
        {
            admin = new AppUser { FullName = "Campusync Administrator", UserType = "Admin" };
            db.Users.Add(admin);
        }
        admin.FullName = "Campusync Administrator";
        admin.Email = "admin@test.com";
        admin.UserType = "Admin";
        admin.PasswordHash = hasher.HashPassword(admin, "admin123");
        await db.SaveChangesAsync();
        if (!await db.Users.AnyAsync(x => x.Email == "juan@pup.edu.ph"))
        {
            var user = new AppUser { FullName = "Juan Dela Cruz", Email = "juan@pup.edu.ph", UserType = "Student" };
            user.PasswordHash = hasher.HashPassword(user, "Campusync#2026");
            db.Users.Add(user);
            await db.SaveChangesAsync();
            var room = await db.Rooms.FirstAsync(x => x.Code == "CL-1");
            var adminId = await db.Users.Where(x => x.UserType == "Admin").Select(x => x.Id).FirstAsync();
            var day = CampusTime.Today.AddDays(4);
            db.Reservations.AddRange(
                new Reservation { UserId = user.Id, RequesterName = user.FullName, RoomId = room.Id, StartAt = day.AddHours(13), EndAt = day.AddHours(15), Purpose = "Group project work", Participants = 25 },
                new Reservation { UserId = user.Id, ApprovedByUserId = adminId, RequesterName = user.FullName, RoomId = (await db.Rooms.FirstAsync(x => x.Code == "204")).Id, StartAt = day.AddDays(1).AddHours(9), EndAt = day.AddDays(1).AddHours(11), Purpose = "Study group", Participants = 6, Status = ReservationStatus.Approved },
                new Reservation { UserId = user.Id, RequesterName = user.FullName, RoomId = (await db.Rooms.FirstAsync(x => x.Code == "FH-1")).Id, StartAt = day.AddDays(4).AddHours(8), EndAt = day.AddDays(4).AddHours(12), Purpose = "Organization meeting", Participants = 80, Status = ReservationStatus.Rejected, RejectionReason = "The hall is reserved for a campus event." }
            );
            await db.SaveChangesAsync();
        }
    }
}

public static class UserClaims
{
    public static ClaimsPrincipal Principal(AppUser user)
    {
        var identity = new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.FullName),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Role, user.UserType == "Admin" ? "Admin" : "User"),
            new Claim("UserType", user.UserType)
        }, "CampusyncCookie");
        return new ClaimsPrincipal(identity);
    }
}
