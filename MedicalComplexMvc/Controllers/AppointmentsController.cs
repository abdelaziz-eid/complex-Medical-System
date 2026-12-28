using MedicalComplexMvc.Data;
using MedicalComplexMvc.Models;
using MedicalComplexMvc.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MedicalComplexMvc.Controllers;

[Authorize(Policy = "DoctorOnly")]
public class AppointmentsController(AppDbContext db, ICurrentUser me) : AppController(db, me)
{
    public async Task<IActionResult> Index(DateTime? date)
    {
        var day = (date ?? Me.Today()).Date;
        var (fromUtc, toUtc) = TimeHelper.DayRangeUtc(day, Me.TimeZoneId);
        var doctorId = Me.DoctorId;
        ViewBag.Date = day;
        return View(await AppointmentRows().Where(a => a.DoctorId == doctorId && a.Start >= fromUtc && a.Start < toUtc).OrderBy(a => a.Start).ToListAsync());
    }

    // ---- book (create) and reschedule (update the slot)
    [HttpGet]
    public async Task<IActionResult> Book(int patientId, DateTime? date, int? doctorId) =>
        await BookPage(patientId, null, date, doctorId);

    [HttpGet]
    public async Task<IActionResult> Reschedule(long id, DateTime? date, int? doctorId)
    {
        var a = await Db.Appointments.AsNoTracking().FirstOrDefaultAsync(x => x.AppointmentId == id && x.Status == "Booked");
        return a is null ? NotFound() : await BookPage(a.PatientId, id, date, doctorId);
    }

    private async Task<IActionResult> BookPage(int patientId, long? appointmentId, DateTime? date, int? doctorId)
    {
        var patient = await Db.Patients.AsNoTracking().FirstOrDefaultAsync(p => p.PatientId == patientId && p.DeletedAt == null);
        if (patient is null) return NotFound();
        var day = (date ?? Me.Today()).Date;
        var (fromUtc, toUtc) = TimeHelper.DayRangeUtc(day, Me.TimeZoneId);
        var now = DateTime.UtcNow;

        var slots = await (from s in Db.AppointmentSlots.AsNoTracking()
                           where !s.IsBlocked && s.StartDateTime > now && s.StartDateTime >= fromUtc && s.StartDateTime < toUtc
                                 && s.Shift!.Status == "Booked" && s.Shift.DeletedAt == null && s.Shift.Assignment != null
                                 && (doctorId == null || s.Shift.Assignment.DoctorId == doctorId)
                                 && !Db.Appointments.Any(a => a.SlotId == s.SlotId && (a.Status == "Booked" || a.Status == "Completed"))
                           orderby s.StartDateTime
                           select new SlotRow
                           {
                               SlotId = s.SlotId, Start = s.StartDateTime, End = s.EndDateTime,
                               DoctorId = s.Shift.Assignment!.DoctorId, DoctorName = s.Shift.Assignment.Doctor!.FullName,
                               ClinicName = s.Shift.Clinic!.Name
                           }).ToListAsync();

        return View("Book", new BookPage
        {
            PatientId = patientId, PatientName = patient.FullName, AppointmentId = appointmentId, Date = day, DoctorId = doctorId, Slots = slots,
            Doctors = await Db.Doctors.AsNoTracking().Where(d => d.DeletedAt == null && d.Status == "Active").OrderBy(d => d.FullName).ToListAsync()
        });
    }

    [HttpPost]
    public async Task<IActionResult> Book(int patientId, long slotId)
    {
        string? number = null;
        var ok = await RunOrFlashAsync(async () =>
        {
            if (!await Db.Patients.AnyAsync(p => p.PatientId == patientId && p.DeletedAt == null))
                throw new BusinessRuleException("Patient not found.");
            await using var tx = await Db.Database.BeginTransactionAsync();
            number = $"A-{await Db.NextNumberAsync("AppointmentNumber"):D8}";
            // The filtered unique index UX_Appointment_ActiveSlot decides the winner when two doctors book the same slot.
            Db.Appointments.Add(new Appointment { PatientId = patientId, SlotId = slotId, AppointmentNumber = number, Status = "Booked" });
            await Db.SaveChangesAsync();
            await tx.CommitAsync();
        });
        if (ok) Flash(T("Appointment {0} booked.", number!));
        return RedirectToAction("Details", "Patients", new { id = patientId });
    }

    [HttpPost]
    public async Task<IActionResult> Reschedule(long id, long slotId)
    {
        var a = await Db.Appointments.FirstOrDefaultAsync(x => x.AppointmentId == id && x.Status == "Booked");
        if (a is null) return NotFound();
        a.SlotId = slotId;
        if (await SaveOrFlashAsync()) Flash("Appointment rescheduled.");
        return RedirectToAction("Details", "Patients", new { id = a.PatientId });
    }

    // ---- status changes
    [HttpPost]
    public async Task<IActionResult> Cancel(long id, DateTime? date)
    {
        var a = await Db.Appointments.FirstOrDefaultAsync(x => x.AppointmentId == id);
        if (a is null) return NotFound();
        if (a.Status != "Booked") FlashError("Only a booked appointment can be cancelled.");
        else
        {
            a.Status = "Cancelled"; a.CancelledAt = DateTime.UtcNow;   // history is kept; the slot becomes free again
            if (await SaveOrFlashAsync()) Flash("Appointment cancelled.");
        }
        return RedirectToAction(nameof(Index), new { date = date?.ToString("yyyy-MM-dd") });
    }

    [HttpPost]
    public async Task<IActionResult> NoShow(long id, DateTime? date)
    {
        var a = await Db.Appointments.Include(x => x.Slot).FirstOrDefaultAsync(x => x.AppointmentId == id);
        if (a is null) return NotFound();
        if (a.Status != "Booked" || a.Slot!.StartDateTime > DateTime.UtcNow) FlashError("Only a booked appointment whose time has started can be marked as no-show.");
        else
        {
            a.Status = "NoShow";
            if (await SaveOrFlashAsync()) Flash("Appointment marked as no-show.");
        }
        return RedirectToAction(nameof(Index), new { date = date?.ToString("yyyy-MM-dd") });
    }

    // ---- complete: creates the medical visit and marks the appointment Completed in one transaction
    [HttpGet]
    public async Task<IActionResult> Complete(long id)
    {
        var row = await AppointmentRows().FirstOrDefaultAsync(a => a.AppointmentId == id);
        return row is null ? NotFound() : View(new CompleteForm { AppointmentId = id, Appointment = row });
    }

    [HttpPost]
    public async Task<IActionResult> Complete(CompleteForm f)
    {
        var row = await AppointmentRows().FirstOrDefaultAsync(a => a.AppointmentId == f.AppointmentId);
        if (row is null) return NotFound();
        f.Appointment = row;
        if (!ModelState.IsValid) return View(f);

        var ok = await RunAsync(async () =>
        {
            await using var tx = await Db.Database.BeginTransactionAsync();
            var appt = await Db.Appointments.FirstOrDefaultAsync(a => a.AppointmentId == f.AppointmentId)
                       ?? throw new BusinessRuleException("Appointment not found.");
            if (appt.Status != "Booked") throw new BusinessRuleException("Only a booked appointment can be completed.");
            var doctorId = await Db.Appointments.Where(a => a.AppointmentId == f.AppointmentId)
                .Select(a => a.Slot!.Shift!.Assignment!.DoctorId).FirstAsync();
            if (doctorId != Me.DoctorId) throw new BusinessRuleException("Only the doctor assigned to this appointment can complete it.");

            Db.MedicalVisits.Add(new MedicalVisit
            {
                AppointmentId = appt.AppointmentId, PatientId = appt.PatientId, DoctorId = doctorId,
                Diagnosis = f.Diagnosis.Trim(), Treatment = f.Treatment.Trim(), VisitDateTime = DateTime.UtcNow
            });
            await Db.SaveChangesAsync();       // visit first: trg_Appointment_Integrity requires it before 'Completed'
            appt.Status = "Completed";
            await Db.SaveChangesAsync();
            await tx.CommitAsync();
        });
        if (!ok) return View(f);
        Flash("Visit recorded and appointment completed.");
        return RedirectToAction(nameof(Index));
    }
}
