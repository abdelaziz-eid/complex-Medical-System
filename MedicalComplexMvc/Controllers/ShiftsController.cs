using MedicalComplexMvc.Data;
using MedicalComplexMvc.Models;
using MedicalComplexMvc.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace MedicalComplexMvc.Controllers;

public class ShiftsController(AppDbContext db, ICurrentUser me, ShiftBookingService booking) : AppController(db, me)
{
    private async Task Lookups() =>
        ViewBag.Clinics = new SelectList(await Db.Clinics.AsNoTracking().Where(c => c.DeletedAt == null && c.Status == "Active")
            .OrderBy(c => c.Name).ToListAsync(), "ClinicId", "Name");

    // ------------------------------------------------------------------ owner
    [Authorize(Policy = "OwnerOnly")]
    public async Task<IActionResult> Index(DateTime? from, DateTime? to, int? clinicId, int page = 1)
    {
        var start = (from ?? Me.Today()).Date;
        var end = (to ?? start.AddDays(13)).Date;
        var (fromUtc, _) = TimeHelper.DayRangeUtc(start, Me.TimeZoneId);
        var (_, toUtc) = TimeHelper.DayRangeUtc(end, Me.TimeZoneId);
        var query = Db.Shifts.AsNoTracking().Include(s => s.Clinic).Include(s => s.Assignment!).ThenInclude(a => a.Doctor)
            .Where(s => s.DeletedAt == null && s.StartDateTime >= fromUtc && s.StartDateTime < toUtc);
        if (clinicId is not null) query = query.Where(s => s.ClinicId == clinicId);
        ViewBag.From = start; ViewBag.To = end; ViewBag.ClinicId = clinicId;
        await Lookups();
        return View(await PagedList<Shift>.CreateAsync(query.OrderBy(s => s.StartDateTime).ThenBy(s => s.ShiftNumber), page));
    }

    [Authorize(Policy = "OwnerOnly"), HttpGet]
    public async Task<IActionResult> Create() { await Lookups(); return View("Form", new ShiftForm { Date = Me.Today().AddDays(1) }); }

    [Authorize(Policy = "OwnerOnly"), HttpPost]
    public async Task<IActionResult> Create(ShiftForm f)
    {
        if (ModelState.IsValid && f.EndTime <= f.StartTime) ModelState.AddModelError(nameof(f.EndTime), T("End time must be after the start time."));
        if (ModelState.IsValid)
        {
            var ok = await RunAsync(async () =>
            {
                var clinic = await Db.Clinics.FirstOrDefaultAsync(c => c.ClinicId == f.ClinicId && c.DeletedAt == null)
                             ?? throw new BusinessRuleException("Clinic not found.");
                var shift = new Shift { ClinicId = f.ClinicId };
                await Fill(shift, f, clinic);
                Db.Shifts.Add(shift);
                await Db.SaveChangesAsync();
            });
            if (ok) { Flash("Shift created."); return RedirectToAction(nameof(Index), new { from = f.Date.ToString("yyyy-MM-dd") }); }
        }
        await Lookups();
        return View("Form", f);
    }

    [Authorize(Policy = "OwnerOnly"), HttpGet]
    public async Task<IActionResult> Edit(long id)
    {
        var s = await Db.Shifts.AsNoTracking().FirstOrDefaultAsync(x => x.ShiftId == id && x.DeletedAt == null);
        if (s is null) return NotFound();
        await Lookups();
        var start = TimeHelper.UtcToLocal(s.StartDateTime, Me.TimeZoneId);
        var end = TimeHelper.UtcToLocal(s.EndDateTime, Me.TimeZoneId);
        return View("Form", new ShiftForm { ShiftId = s.ShiftId, ClinicId = s.ClinicId, Date = start.Date, StartTime = start.TimeOfDay, EndTime = end.TimeOfDay });
    }

    [Authorize(Policy = "OwnerOnly"), HttpPost]
    public async Task<IActionResult> Edit(long id, ShiftForm f)
    {
        if (ModelState.IsValid && f.EndTime <= f.StartTime) ModelState.AddModelError(nameof(f.EndTime), T("End time must be after the start time."));
        if (ModelState.IsValid)
        {
            var ok = await RunAsync(async () =>
            {
                var shift = await Db.Shifts.FirstOrDefaultAsync(x => x.ShiftId == id && x.DeletedAt == null)
                            ?? throw new BusinessRuleException("Shift not found.");
                if (shift.Status != "Available" || shift.AssignmentId != null)
                    throw new BusinessRuleException("Only a shift that no doctor has booked can be edited. Cancel it and create a new one instead.");
                var clinic = await Db.Clinics.FirstAsync(c => c.ClinicId == shift.ClinicId);
                await Fill(shift, f, clinic);
                await Db.SaveChangesAsync();
            });
            if (ok) { Flash("Shift updated."); return RedirectToAction(nameof(Index), new { from = f.Date.ToString("yyyy-MM-dd") }); }
        }
        await Lookups();
        return View("Form", f);
    }

    [Authorize(Policy = "OwnerOnly"), HttpPost]
    public async Task<IActionResult> Cancel(long id)
    {
        var s = await Db.Shifts.FirstOrDefaultAsync(x => x.ShiftId == id && x.DeletedAt == null);
        if (s is null) return NotFound();
        s.Status = "Cancelled";   // trg_Shift_Integrity refuses this while the shift has active appointments
        if (await SaveOrFlashAsync()) Flash("Shift cancelled.");
        return RedirectToAction(nameof(Index), new { from = s.ShiftDate.ToString("yyyy-MM-dd") });
    }

    [Authorize(Policy = "OwnerOnly"), HttpGet]
    public async Task<IActionResult> Generate() { await Lookups(); return View(new GenerateForm { From = Me.Today(), To = Me.Today().AddDays(13) }); }

    /// <summary>Creates shifts from the active weekly templates for a date range. Existing shifts are never duplicated.</summary>
    [Authorize(Policy = "OwnerOnly"), HttpPost]
    public async Task<IActionResult> Generate(GenerateForm f)
    {
        if (ModelState.IsValid && (f.To < f.From || (f.To - f.From).TotalDays > 62))
            ModelState.AddModelError("", T("Choose a range of at most 62 days."));
        if (!ModelState.IsValid) { await Lookups(); return View(f); }

        var created = 0; var skipped = 0;
        var ok = await RunAsync(async () =>
        {
            var from = f.From.Date; var to = f.To.Date;
            var templates = await Db.ShiftTemplates.Include(t => t.Clinic)
                .Where(t => t.IsActive && (f.ClinicId == null || t.ClinicId == f.ClinicId) && t.Clinic!.Status == "Active" && t.Clinic.DeletedAt == null)
                .ToListAsync();
            var existing = await Db.Shifts.Where(s => s.DeletedAt == null && s.Status != "Cancelled" && s.ShiftDate >= from && s.ShiftDate <= to)
                .Select(s => new { s.ClinicId, s.ShiftDate, Number = (int)s.ShiftNumber, s.ShiftTemplateId }).ToListAsync();
            var used = existing.Select(e => (e.ClinicId, e.ShiftDate, e.Number)).ToHashSet();
            var made = existing.Where(e => e.ShiftTemplateId != null).Select(e => (e.ShiftTemplateId!.Value, e.ShiftDate)).ToHashSet();

            for (var day = from; day <= to; day = day.AddDays(1))
            {
                foreach (var t in templates.Where(t => t.DayOfWeek == (byte)day.DayOfWeek && t.EffectiveFrom <= day && (t.EffectiveTo == null || t.EffectiveTo >= day)))
                {
                    if (made.Contains((t.ShiftTemplateId, day))) continue;
                    var number = Enumerable.Range(1, t.Clinic!.MaxShiftsPerDay).FirstOrDefault(n => !used.Contains((t.ClinicId, day, n)));
                    if (number == 0) { skipped++; continue; }
                    Db.Shifts.Add(new Shift
                    {
                        ClinicId = t.ClinicId, ShiftTemplateId = t.ShiftTemplateId, ShiftDate = day, ShiftNumber = (byte)number,
                        StartDateTime = TimeHelper.LocalToUtc(day + t.StartTime, Me.TimeZoneId),
                        EndDateTime = TimeHelper.LocalToUtc(day + t.EndTime, Me.TimeZoneId)
                    });
                    used.Add((t.ClinicId, day, number)); made.Add((t.ShiftTemplateId, day)); created++;
                }
            }
            await Db.SaveChangesAsync();
        });
        if (!ok) { await Lookups(); return View(f); }
        Flash(skipped > 0 ? T("{0} shift(s) generated, {1} skipped because the clinic already has its maximum shifts that day.", created, skipped) : T("{0} shift(s) generated.", created));
        return RedirectToAction(nameof(Index), new { from = f.From.ToString("yyyy-MM-dd"), to = f.To.ToString("yyyy-MM-dd") });
    }

    // ----------------------------------------------------------------- doctor
    [Authorize(Policy = "DoctorOnly")]
    public async Task<IActionResult> Available()
    {
        var doctorId = Me.DoctorId;
        var clinicId = await Db.DoctorClinicAssignments.AsNoTracking()
            .Where(a => a.DoctorId == doctorId && a.EndDate == null && a.DeletedAt == null).Select(a => (int?)a.ClinicId).FirstOrDefaultAsync();
        var now = DateTime.UtcNow;
        ViewBag.Available = await Db.Shifts.AsNoTracking().Include(s => s.Clinic)
            .Where(s => s.DeletedAt == null && s.Status == "Available" && s.ClinicId == clinicId && s.StartDateTime > now)
            .OrderBy(s => s.StartDateTime).ToListAsync();
        return View(await Db.Shifts.AsNoTracking().Include(s => s.Clinic)
            .Where(s => s.DeletedAt == null && s.Status == "Booked" && s.Assignment!.DoctorId == doctorId && s.EndDateTime > now)
            .OrderBy(s => s.StartDateTime).ToListAsync());
    }

    [Authorize(Policy = "DoctorOnly"), HttpPost]
    public async Task<IActionResult> Book(long id)
    {
        if (await RunOrFlashAsync(() => booking.BookAsync(id))) Flash("Shift booked. Appointment slots were generated.");
        return RedirectToAction(nameof(Available));
    }

    // ----------------------------------------------------------------- helpers
    private async Task Fill(Shift shift, ShiftForm f, Clinic clinic)
    {
        var date = f.Date.Date;
        var changedDay = shift.ShiftId == 0 || shift.ShiftDate != date;
        if (changedDay)
        {
            var used = await Db.Shifts.Where(s => s.ClinicId == shift.ClinicId && s.ShiftDate == date && s.ShiftId != shift.ShiftId && s.Status != "Cancelled" && s.DeletedAt == null)
                .Select(s => (int)s.ShiftNumber).ToListAsync();
            var number = Enumerable.Range(1, clinic.MaxShiftsPerDay).FirstOrDefault(n => !used.Contains(n));
            if (number == 0) throw new BusinessRuleException("The clinic already has the maximum number of shifts for that day.");
            shift.ShiftNumber = (byte)number;
            shift.ShiftDate = date;
        }
        shift.StartDateTime = TimeHelper.LocalToUtc(date + f.StartTime, Me.TimeZoneId);
        shift.EndDateTime = TimeHelper.LocalToUtc(date + f.EndTime, Me.TimeZoneId);
    }
}
