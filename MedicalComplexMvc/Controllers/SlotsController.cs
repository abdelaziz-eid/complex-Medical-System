using MedicalComplexMvc.Data;
using MedicalComplexMvc.Models;
using MedicalComplexMvc.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MedicalComplexMvc.Controllers;

[Authorize(Policy = "DoctorOnly")]
public class SlotsController(AppDbContext db, ICurrentUser me) : AppController(db, me)
{
    public async Task<IActionResult> Index(DateTime? date)
    {
        var day = (date ?? Me.Today()).Date;
        var (fromUtc, toUtc) = TimeHelper.DayRangeUtc(day, Me.TimeZoneId);
        var doctorId = Me.DoctorId;
        ViewBag.Date = day;
        return View(await (from s in Db.AppointmentSlots.AsNoTracking()
                           where s.Shift!.Assignment!.DoctorId == doctorId && s.StartDateTime >= fromUtc && s.StartDateTime < toUtc
                           orderby s.StartDateTime
                           select new SlotRow
                           {
                               SlotId = s.SlotId, Start = s.StartDateTime, End = s.EndDateTime, IsBlocked = s.IsBlocked,
                               ClinicName = s.Shift.Clinic!.Name, DoctorName = s.Shift.Assignment.Doctor!.FullName,
                               State = Db.Appointments.Any(a => a.SlotId == s.SlotId && (a.Status == "Booked" || a.Status == "Completed"))
                                   ? "Booked" : (s.IsBlocked ? "Blocked" : "Free")
                           }).ToListAsync());
    }

    [HttpPost]
    public async Task<IActionResult> SetBlocked(long id, bool blocked, DateTime? date)
    {
        var doctorId = Me.DoctorId;
        var slot = await Db.AppointmentSlots.FirstOrDefaultAsync(s => s.SlotId == id && s.Shift!.Assignment!.DoctorId == doctorId);
        if (slot is null) return NotFound();
        slot.IsBlocked = blocked;   // trg_AppointmentSlot_Integrity refuses blocking a slot with an active appointment
        if (await SaveOrFlashAsync()) Flash(blocked ? "Slot blocked." : "Slot unblocked.");
        return RedirectToAction(nameof(Index), new { date = date?.ToString("yyyy-MM-dd") });
    }
}
