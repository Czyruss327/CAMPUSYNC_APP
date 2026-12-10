using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Campusync.Services;

namespace Campusync.Models;

public sealed class RegisterModel
{
    [Required, StringLength(140, MinimumLength = 2)] public string FullName { get; set; } = "";
    [Required, EmailAddress, StringLength(180)] public string Email { get; set; } = "";
    [BindRequired, Required, RegularExpression("^(Student|Faculty)$", ErrorMessage = "Choose Student or Faculty.")] public string UserType { get; set; } = "Student";
    [Required, StringLength(128, MinimumLength = 8), RegularExpression(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^A-Za-z0-9]).{8,}$", ErrorMessage = "Use 8–128 characters with uppercase, lowercase, a number, and a symbol."), DataType(DataType.Password)] public string Password { get; set; } = "";
    [Required, Compare(nameof(Password)), DataType(DataType.Password)] public string ConfirmPassword { get; set; } = "";
}

public sealed class LoginModel
{
    [Required, EmailAddress, StringLength(180)] public string Email { get; set; } = "";
    [Required, StringLength(128), DataType(DataType.Password)] public string Password { get; set; } = "";
    [BindRequired, Required, RegularExpression("^(Admin|User)$", ErrorMessage = "Choose Admin or User.")] public string LoginAs { get; set; } = "User";
}

public sealed class ReservationForm
{
    [BindRequired, Range(1, int.MaxValue)] public int RoomId { get; set; }
    [BindRequired, Range(typeof(DateTime), "2000-01-01", "9999-12-31")] public DateTime Date { get; set; } = CampusTime.Today.AddDays(1);
    [BindRequired, Range(typeof(TimeSpan), "00:00:00", "23:59:59", ErrorMessage = "Enter a valid start time.")] public TimeSpan StartTime { get; set; } = new(9, 0, 0);
    [BindRequired, Range(typeof(TimeSpan), "00:00:00", "23:59:59", ErrorMessage = "Enter a valid end time.")] public TimeSpan EndTime { get; set; } = new(11, 0, 0);
    [Required, StringLength(500, MinimumLength = 3)] public string Purpose { get; set; } = "";
    [BindRequired, Range(1, 1000)] public int Participants { get; set; } = 1;
}

public sealed class RoomForm
{
    public int? Id { get; set; }
    [Required, StringLength(20, MinimumLength = 1)] public string Code { get; set; } = "";
    [Required, StringLength(120, MinimumLength = 2)] public string Name { get; set; } = "";
    [Required, StringLength(180, MinimumLength = 2)] public string Location { get; set; } = "";
    [BindRequired, Range(1, 1000)] public int Capacity { get; set; } = 30;
    [BindRequired, Range(1, int.MaxValue)] public int CategoryId { get; set; }
    public bool IsActive { get; set; } = true;
    public bool IsAirConditioned { get; set; }
}

public sealed class AdminReservationForm
{
    public int? UserId { get; set; }
    [StringLength(140, MinimumLength = 2)] public string? WalkInName { get; set; }
    [BindRequired, Range(1, int.MaxValue)] public int RoomId { get; set; }
    [BindRequired, Range(typeof(DateTime), "2000-01-01", "9999-12-31")] public DateTime Date { get; set; } = CampusTime.Today.AddDays(1);
    [BindRequired, Range(typeof(TimeSpan), "00:00:00", "23:59:59", ErrorMessage = "Enter a valid start time.")] public TimeSpan StartTime { get; set; } = new(9, 0, 0);
    [BindRequired, Range(typeof(TimeSpan), "00:00:00", "23:59:59", ErrorMessage = "Enter a valid end time.")] public TimeSpan EndTime { get; set; } = new(11, 0, 0);
    [Required, StringLength(500, MinimumLength = 3)] public string Purpose { get; set; } = "";
    [BindRequired, Range(1, 1000)] public int Participants { get; set; } = 1;
}

public sealed class ErrorViewModel
{
    public string? RequestId { get; set; }
    public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);
}
