using MedicalComplexMvc.Data;
using MedicalComplexMvc.Models;
using MedicalComplexMvc.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MedicalComplexMvc.Controllers;

public class HomeController(AppDbContext db, ICurrentUser me) : AppController(db, me)
{
    /// <summary>Everything shown is computed from the database. The owner only gets aggregates (no patient names).</summary>
    public async Task<IActionResult> Index()
    {
        var tz = Me.TimeZoneId;
        var today = Me.Today();
        var isDoctor = Me.Role == Roles.Doctor;
        var doctorId = Me.DoctorId;
        var now = DateTime.UtcNow;
        var weekFrom = TimeHelper.LocalToUtc(today.AddDays(-6), tz);
        var tomorrowUtc = TimeHelper.LocalToUtc(today.AddDays(1), tz);
        var monthStart = new DateTime(today.Year, today.Month, 1);
        var monthFrom = TimeHelper.LocalToUtc(monthStart, tz);
        var monthTo = TimeHelper.LocalToUtc(monthStart.AddMonths(1), tz);

        var appointments = Db.Appointments.AsNoTracking().AsQueryable();
        if (isDoctor) appointments = appointments.Where(a => a.Slot!.Shift!.Assignment!.DoctorId == doctorId);

        var weekRows = await appointments
            .Where(a => a.Slot!.StartDateTime >= weekFrom && a.Slot.StartDateTime < tomorrowUtc)
            .Select(a => new { a.Status, Start = a.Slot!.StartDateTime }).ToListAsync();
        var local = weekRows.Select(w => (Day: TimeHelper.UtcToLocal(w.Start, tz).Date, w.Status)).ToList();

        var vm = new DashboardVm
        {
            Patients = await Db.Patients.CountAsync(p => p.DeletedAt == null),
            Doctors = await Db.Doctors.CountAsync(d => d.DeletedAt == null && d.Status == "Active"),
            TodayScheduled = local.Count(x => x.Day == today && x.Status != "Cancelled"),
            TodayBooked = local.Count(x => x.Day == today && x.Status == "Booked"),
            TodayCompleted = local.Count(x => x.Day == today && x.Status == "Completed"),
            TodayCancelled = local.Count(x => x.Day == today && x.Status == "Cancelled"),
            Week = Enumerable.Range(0, 7).Select(i => today.AddDays(i - 6)).Select(d => new DayBar
            {
                Label = d.ToString("ddd"),
                Scheduled = local.Count(x => x.Day == d && x.Status != "Cancelled"),
                Completed = local.Count(x => x.Day == d && x.Status == "Completed")
            }).ToList()
        };

        if (isDoctor)
        {
            vm.Upcoming = await AppointmentRows()
                .Where(a => a.DoctorId == doctorId && a.Status == "Booked" && a.Start > now)
                .OrderBy(a => a.Start).Take(5)
                .Select(a => new UpcomingRow { PatientId = a.PatientId, Start = a.Start, PatientName = a.PatientName, DoctorName = a.DoctorName, ClinicName = a.ClinicName })
                .ToListAsync();
            vm.RecentVisits = await Db.MedicalVisits.AsNoTracking().Where(v => v.DoctorId == doctorId)
                .OrderByDescending(v => v.VisitDateTime).Take(4)
                .Select(v => new RecentVisit { PatientId = v.PatientId, PatientName = v.Patient!.FullName, When = v.VisitDateTime }).ToListAsync();
        }
        else
        {
            vm.Upcoming = await appointments.Where(a => a.Status == "Booked" && a.Slot!.StartDateTime > now)
                .OrderBy(a => a.Slot!.StartDateTime).Take(5)
                .Select(a => new UpcomingRow
                {
                    Start = a.Slot!.StartDateTime, PatientName = "",
                    DoctorName = a.Slot.Shift!.Assignment!.Doctor!.FullName, ClinicName = a.Slot.Shift.Clinic!.Name
                }).ToListAsync();
        }

        vm.ClinicPerformance = (await appointments
                .Where(a => a.Slot!.StartDateTime >= monthFrom && a.Slot.StartDateTime < monthTo && a.Status != "Cancelled")
                .GroupBy(a => new { a.Slot!.Shift!.ClinicId, Name = a.Slot.Shift.Clinic!.Name })
                .Select(g => new ClinicPerf { Name = g.Key.Name, Total = g.Count(), Done = g.Count(x => x.Status == "Completed") })
                .ToListAsync())
            .OrderByDescending(c => c.Total).Take(4).ToList();

        return View(vm);
    }

    [AllowAnonymous]
    public IActionResult Error() => View();

    [AllowAnonymous]
    public IActionResult Status(int code = 500)
    {
        ViewBag.Code = code;
        return View();
    }
}
