# CAMPUSYNC

CAMPUSYNC is a room reservation and management app for the PUP Santa Rosa campus. It follows the supplied project summary and the four reference screens.

## Included

- Student/faculty account registration and sign-in; new registrations can only get the User role.
- Password hashing with ASP.NET Core Identity's `PasswordHasher`, signed role claims, a 30-minute idle session, and role-protected controller actions.
- Room browsing, name/code/location search, category filters, capacity and room details.
- Per-date availability view; only Approved reservations block a time.
- Pending reservation requests, validation for dates, times, participants, capacity, and operating hours.
- User dashboard and reservation history, including editing and cancelling Pending requests and seeing rejection reasons.
- Downloadable, one-page PDF occupancy slips for Approved reservations, with the reservation owner, room, activity, participants, approver, and a reference number.
- Admin queue with required rejection reasons and an Approved-reservation conflict recheck during approval.
- Admin room and category management, user list, all-reservations filters, and approved admin-created reservations for registered users or walk-ins.
- SQL Server EF Core code-first migrations and seeded categories, rooms, a sample user, and a demo admin.
- Philippine Standard Time handling for app dates and times.

## Run locally

Prerequisites: .NET 10 SDK and SQL Server LocalDB (or another SQL Server instance).

1. Open `Campusync.csproj` in Visual Studio or a terminal.
2. Set `ConnectionStrings:Campusync` in `appsettings.json` to your SQL Server instance. The default uses `(localdb)\MSSQLLocalDB`.
3. Confirm `InstitutionalEmailDomain`, `OperatingHoursStart`, and `OperatingHoursEnd` in `appsettings.json`. The email domain and 7:00 AM–9:00 PM hours are configurable project assumptions from an incomplete brief; confirm them with the campus before launch.
4. Run `dotnet restore`, then `dotnet run`.
5. On first start, EF Core applies the migrations and adds the sample data.

The current development seed accounts are:

| Role | Email | Password |
| --- | --- | --- |
| Admin | `admin@pup.edu.ph` | `Campusync#2026` |
| Student | `juan@pup.edu.ph` | `Campusync#2026` |

Change the seed password and domain before using the app outside a local demo. Admin access is never available through public registration.

## Database changes

Create a migration after changing the EF models with:

```powershell
dotnet ef migrations add DescribeYourChange
dotnet ef database update
```

The application applies pending migrations during startup for local development.

## Notes

- Email notifications, recurring reservations, calendar integration, exports, and a facility-coordinator role are outside this first build.
- Rejection reasons and status updates are shown in the app; the app does not send email.
- Reference UI PNGs remain in `Sample UI/`.
