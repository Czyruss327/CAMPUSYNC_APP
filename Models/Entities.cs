using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using Campusync.Services;

namespace Campusync.Models;

public enum ReservationStatus { Pending, Approved, Rejected, Cancelled }

public sealed class AppUser
{
    public int Id { get; set; }
    [Required, MaxLength(140)] public string FullName { get; set; } = "";
    [Required, MaxLength(180)] public string Email { get; set; } = "";
    [Required, MaxLength(20)] public string UserType { get; set; } = "Student";
    [Required] public string PasswordHash { get; set; } = "";
}

public sealed class RoomCategory
{
    public int Id { get; set; }
    [Required, MaxLength(80)] public string Name { get; set; } = "";
    public ICollection<Room> Rooms { get; set; } = new List<Room>();
}

public sealed class Room
{
    public int Id { get; set; }
    [Required, MaxLength(20)] public string Code { get; set; } = "";
    [Required, MaxLength(120)] public string Name { get; set; } = "";
    [Required, MaxLength(180)] public string Location { get; set; } = "";
    [Range(1, 1000)] public int Capacity { get; set; }
    public bool IsActive { get; set; } = true;
    public bool IsAirConditioned { get; set; }
    public int CategoryId { get; set; }
    public RoomCategory? Category { get; set; }
}

public sealed class Reservation
{
    public int Id { get; set; }
    public int? UserId { get; set; }
    public AppUser? User { get; set; }
    public int? ApprovedByUserId { get; set; }
    public AppUser? ApprovedByUser { get; set; }
    [Required, MaxLength(140)] public string RequesterName { get; set; } = "";
    public int RoomId { get; set; }
    public Room? Room { get; set; }
    public DateTime StartAt { get; set; }
    public DateTime EndAt { get; set; }
    [Required, MaxLength(500)] public string Purpose { get; set; } = "";
    [Range(1, 1000)] public int Participants { get; set; }
    public ReservationStatus Status { get; set; } = ReservationStatus.Pending;
    [MaxLength(500)] public string? RejectionReason { get; set; }
    public DateTime CreatedAt { get; set; } = CampusTime.Now;
}

public sealed class CampusDbContext(DbContextOptions<CampusDbContext> options) : DbContext(options)
{
    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<RoomCategory> Categories => Set<RoomCategory>();
    public DbSet<Room> Rooms => Set<Room>();
    public DbSet<Reservation> Reservations => Set<Reservation>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<AppUser>().HasIndex(x => x.Email).IsUnique();
        model.Entity<Room>().HasIndex(x => x.Code).IsUnique();
        model.Entity<Reservation>().Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
        model.Entity<Reservation>().HasIndex(x => new { x.RoomId, x.Status, x.StartAt, x.EndAt });
        model.Entity<Reservation>().HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.SetNull);
        model.Entity<Reservation>().HasOne(x => x.ApprovedByUser).WithMany().HasForeignKey(x => x.ApprovedByUserId).OnDelete(DeleteBehavior.NoAction);
        model.Entity<Reservation>().HasOne(x => x.Room).WithMany().HasForeignKey(x => x.RoomId).OnDelete(DeleteBehavior.Restrict);
    }
}
