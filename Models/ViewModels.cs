using System.ComponentModel.DataAnnotations;
using Campusync.Services;

namespace Campusync.Models;

public sealed class RegisterModel
{
    [Required, StringLength(140, MinimumLength = 2)] public string FullName { get; set; } = "";
    [Required, EmailAddress] public string Email { get; set; } = "";
    [Required] public string UserType { get; set; } = "Student";
    [Required, RegularExpression(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^A-Za-z0-9]).{8,}$", ErrorMessage = "Use at least 8 characters with uppercase, lowercase, a number, and a symbol."), DataType(DataType.Password)] public string Password { get; set; } = "";
    [Required, Compare(nameof(Password)), DataType(DataType.Password)] public string ConfirmPassword { get; set; } = "";
}

public sealed class LoginModel
{
    [Required, EmailAddress] public string Email { get; set; } = "";
    [Required, DataType(DataType.Password)] public string Password { get; set; } = "";
}

public sealed class ReservationForm
{
    [Range(1, int.MaxValue)] public int RoomId { get; set; }
    [Required] public DateTime Date { get; set; } = CampusTime.Today.AddDays(1);
    [Required] public TimeSpan StartTime { get; set; } = new(9, 0, 0);
    [Required] public TimeSpan EndTime { get; set; } = new(11, 0, 0);
    [Required, StringLength(500, MinimumLength = 3)] public string Purpose { get; set; } = "";
    [Range(1, 1000)] public int Participants { get; set; } = 1;
}

public sealed class RoomForm
{
    public int? Id { get; set; }
    [Required, StringLength(20)] public string Code { get; set; } = "";
    [Required, StringLength(120)] public string Name { get; set; } = "";
    [Required, StringLength(180)] public string Location { get; set; } = "";
    [Range(1, 1000)] public int Capacity { get; set; } = 30;
    [Range(1, int.MaxValue)] public int CategoryId { get; set; }
    public bool IsActive { get; set; } = true;
    public bool IsAirConditioned { get; set; }
}

public sealed class AdminReservationForm
{
    public int? UserId { get; set; }
    public string? WalkInName { get; set; }
    public int RoomId { get; set; }
    public DateTime Date { get; set; } = CampusTime.Today.AddDays(1);
    public TimeSpan StartTime { get; set; } = new(9, 0, 0);
    public TimeSpan EndTime { get; set; } = new(11, 0, 0);
    public string Purpose { get; set; } = "";
    public int Participants { get; set; } = 1;
}

public sealed class ErrorViewModel
{
    public string? RequestId { get; set; }
    public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);
}
