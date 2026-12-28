using MedicalComplexMvc.Data;
using MedicalComplexMvc.Models;
using MedicalComplexMvc.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace MedicalComplexMvc.Controllers;

[Authorize(Policy = "OwnerOnly")]
public class AssignmentsController(AppDbContext db, ICurrentUser me) : AppController(db, me)
{
    private async Task Lookups()
    {
        var doctors = await Db.Doctors.AsNoTracking().Where(d => d.DeletedAt == null && d.Status == "Active")
            .OrderBy(d => d.FullName).Select(d => new { d.DoctorId, Text = d.FullName + " (" + d.Specialty + ")" }).ToListAsync();
        var clinics = await Db.Clinics.AsNoTracking().Where(c => c.DeletedAt == null && c.Status == "Active")
            .OrderBy(c => c.Name).Select(c => new { c.ClinicId, Text = c.Name + " (" + c.Specialty + ")" }).ToListAsync();
        ViewBag.Doctors = new SelectList(doctors, "DoctorId", "Text");
        ViewBag.Clinics = new SelectList(clinics, "ClinicId", "Text");
    }

    public async Task<IActionResult> Index(bool onlyActive = true, int page = 1)
    {
        var query = Db.DoctorClinicAssignments.AsNoTracking().Include(a => a.Doctor).Include(a => a.Clinic).Where(a => a.DeletedAt == null);
        if (onlyActive) query = query.Where(a => a.EndDate == null);
        ViewBag.OnlyActive = onlyActive;
        return View(await PagedList<DoctorClinicAssignment>.CreateAsync(query.OrderBy(a => a.Doctor!.FullName).ThenByDescending(a => a.StartDate), page));
    }

    [HttpGet]
    public async Task<IActionResult> Create(int? doctorId)
    {
        await Lookups();
        return View("Form", new DoctorClinicAssignment { DoctorId = doctorId ?? 0 });
    }

    [HttpPost]
    public async Task<IActionResult> Create(string? _)
    {
        var a = new DoctorClinicAssignment();
        // Capacity, specialty match, overlapping dates and clinic status are enforced by trg_DoctorClinicAssignment_Integrity.
        if (await BindAsync(a, nameof(a.DoctorId), nameof(a.ClinicId), nameof(a.StartDate), nameof(a.EndDate), nameof(a.ConsultationDurationMinutes))
            && await RunAsync(async () => { Db.DoctorClinicAssignments.Add(a); await Db.SaveChangesAsync(); }))
        {
            Flash("Doctor assigned to clinic.");
            return RedirectToAction(nameof(Index));
        }
        await Lookups();
        return View("Form", a);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var a = await Db.DoctorClinicAssignments.AsNoTracking().Include(x => x.Doctor).Include(x => x.Clinic)
            .FirstOrDefaultAsync(x => x.AssignmentId == id && x.DeletedAt == null);
        if (a is null) return NotFound();
        await Lookups();
        return View("Form", a);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, string? _)
    {
        var a = await Db.DoctorClinicAssignments.Include(x => x.Doctor).Include(x => x.Clinic)
            .FirstOrDefaultAsync(x => x.AssignmentId == id && x.DeletedAt == null);
        if (a is null) return NotFound();
        // Doctor and clinic are fixed once assigned: history (shifts, visits) depends on them. Move a doctor by ending this
        // assignment and creating a new one.
        if (await BindAsync(a, nameof(a.StartDate), nameof(a.EndDate), nameof(a.ConsultationDurationMinutes)) && await SaveAsync())
        {
            Flash("Assignment updated.");
            return RedirectToAction(nameof(Index));
        }
        await Lookups();
        return View("Form", a);
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var a = await Db.DoctorClinicAssignments.FirstOrDefaultAsync(x => x.AssignmentId == id && x.DeletedAt == null);
        if (a is null) return NotFound();
        if (await Db.Shifts.AnyAsync(s => s.AssignmentId == id))
        {
            FlashError("Shifts were booked under this assignment. End it (set an end date) instead of deleting it.");
            return RedirectToAction(nameof(Index));
        }
        Db.DoctorClinicAssignments.Remove(a);
        if (await SaveOrFlashAsync()) Flash("Assignment deleted.");
        return RedirectToAction(nameof(Index));
    }
}
