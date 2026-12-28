using MedicalComplexMvc.Data;
using MedicalComplexMvc.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MedicalComplexMvc.Models;

namespace MedicalComplexMvc.Controllers;

/// <summary>
/// Rule: a doctor who declares availability for a day must book at least one shift that day. The declaration and the
/// shift bookings therefore happen in one transaction; if no shift can be booked, nothing is saved.
/// </summary>
[Authorize(Policy = "DoctorOnly")]
public class AvailabilityController(AppDbContext db, ICurrentUser me, ShiftBookingService booking) : AppController(db, me)
{
    public async Task<IActionResult> Index()
    {
        var doctorId = Me.DoctorId; var today = Me.Today();
        ViewBag.BookedPerDay = await Db.Shifts.AsNoTracking()
            .Where(s => s.Assignment!.DoctorId == doctorId && s.Status == "Booked" && s.DeletedAt == null && s.ShiftDate >= today)
            .GroupBy(s => s.ShiftDate).Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.Count);
        return View(await Db.DoctorAvailabilities.AsNoTracking()
            .Where(a => a.DoctorId == doctorId && a.CancelledAt == null && a.AvailableDate >= today).OrderBy(a => a.AvailableDate).ToListAsync());
    }

    [HttpGet]
    public async Task<IActionResult> Create(DateTime? date)
    {
        var day = (date ?? Me.Today().AddDays(1)).Date;
        ViewBag.Date = day;
        ViewBag.Shifts = await ShiftsOn(day);
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> Create(DateTime date, long[]? shiftIds)
    {
        var day = date.Date;
        if (shiftIds is null || shiftIds.Length == 0)
            ModelState.AddModelError("", T("Select at least one shift: a doctor who is available on a day must book a shift that day."));
        else
        {
            var ok = await RunAsync(async () =>
            {
                await using var tx = await Db.Database.BeginTransactionAsync();
                Db.DoctorAvailabilities.Add(new DoctorAvailability { DoctorId = Me.DoctorId!.Value, AvailableDate = day });
                await Db.SaveChangesAsync();
                foreach (var shiftId in shiftIds.Distinct()) await booking.BookAsync(shiftId);
                await tx.CommitAsync();
            });
            if (ok) { Flash("Availability saved and shifts booked."); return RedirectToAction(nameof(Index)); }
        }
        ViewBag.Date = day;
        ViewBag.Shifts = await ShiftsOn(day);
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> Cancel(int id)
    {
        var doctorId = Me.DoctorId;
        var a = await Db.DoctorAvailabilities.FirstOrDefaultAsync(x => x.AvailabilityId == id && x.DoctorId == doctorId && x.CancelledAt == null);
        if (a is null) return NotFound();
        if (await Db.Shifts.AnyAsync(s => s.Assignment!.DoctorId == doctorId && s.ShiftDate == a.AvailableDate && s.Status == "Booked" && s.DeletedAt == null))
        {
            FlashError("You have booked shifts that day. Ask the owner to cancel them before withdrawing your availability.");
            return RedirectToAction(nameof(Index));
        }
        a.CancelledAt = DateTime.UtcNow;
        if (await SaveOrFlashAsync()) Flash("Availability withdrawn.");
        return RedirectToAction(nameof(Index));
    }

    private async Task<List<Shift>> ShiftsOn(DateTime day)
    {
        var doctorId = Me.DoctorId; var now = DateTime.UtcNow;
        var clinicId = await Db.DoctorClinicAssignments.AsNoTracking()
            .Where(a => a.DoctorId == doctorId && a.EndDate == null && a.DeletedAt == null).Select(a => (int?)a.ClinicId).FirstOrDefaultAsync();
        return await Db.Shifts.AsNoTracking().Include(s => s.Clinic)
            .Where(s => s.DeletedAt == null && s.Status == "Available" && s.ClinicId == clinicId && s.ShiftDate == day && s.StartDateTime > now)
            .OrderBy(s => s.StartDateTime).ToListAsync();
    }
}
