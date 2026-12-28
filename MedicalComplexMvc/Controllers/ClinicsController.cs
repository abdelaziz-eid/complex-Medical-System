using MedicalComplexMvc.Data;
using MedicalComplexMvc.Models;
using MedicalComplexMvc.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MedicalComplexMvc.Controllers;

[Authorize(Policy = "OwnerOnly")]
public class ClinicsController(AppDbContext db, ICurrentUser me) : AppController(db, me)
{
    private static readonly string[] Fields =
        { nameof(Clinic.Name), nameof(Clinic.Code), nameof(Clinic.Description), nameof(Clinic.Specialty), nameof(Clinic.MaxDoctors),
          nameof(Clinic.MaxShiftsPerDay), nameof(Clinic.OpeningDate), nameof(Clinic.ClosingDate), nameof(Clinic.Status) };

    public async Task<IActionResult> Index(string? q, int page = 1)
    {
        var query = Db.Clinics.AsNoTracking().Where(c => c.DeletedAt == null);
        if (!string.IsNullOrWhiteSpace(q)) query = query.Where(c => c.Name.Contains(q) || c.Code.Contains(q) || c.Specialty.Contains(q));
        ViewBag.Q = q;
        ViewBag.DoctorCounts = await Db.DoctorClinicAssignments.AsNoTracking()
            .Where(a => a.EndDate == null && a.DeletedAt == null).GroupBy(a => a.ClinicId)
            .Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.Count);
        return View(await PagedList<Clinic>.CreateAsync(query.OrderBy(c => c.Name), page));
    }

    public async Task<IActionResult> Details(int id)
    {
        var clinic = await Db.Clinics.AsNoTracking().FirstOrDefaultAsync(c => c.ClinicId == id && c.DeletedAt == null);
        if (clinic is null) return NotFound();
        ViewBag.Doctors = await Db.DoctorClinicAssignments.AsNoTracking()
            .Where(a => a.ClinicId == id && a.EndDate == null && a.DeletedAt == null)
            .Select(a => new DoctorLine(a.Doctor!.FullName, a.Doctor.Specialty, a.ConsultationDurationMinutes)).ToListAsync();
        return View(clinic);
    }

    [HttpGet] public IActionResult Create() => View("Form", new Clinic());

    [HttpPost]
    public async Task<IActionResult> Create(string? _)
    {
        var c = new Clinic();
        if (await BindAsync(c, Fields) && await RunAsync(async () => { Db.Clinics.Add(c); await Db.SaveChangesAsync(); }))
        {
            Flash("Clinic created.");
            return RedirectToAction(nameof(Index));
        }
        return View("Form", c);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var c = await Db.Clinics.AsNoTracking().FirstOrDefaultAsync(x => x.ClinicId == id && x.DeletedAt == null);
        return c is null ? NotFound() : View("Form", c);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, string? _)
    {
        var c = await Db.Clinics.FirstOrDefaultAsync(x => x.ClinicId == id && x.DeletedAt == null);
        if (c is null) return NotFound();
        if (await BindAsync(c, Fields) && await SaveAsync()) { Flash("Clinic updated."); return RedirectToAction(nameof(Index)); }
        return View("Form", c);
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var c = await Db.Clinics.FirstOrDefaultAsync(x => x.ClinicId == id && x.DeletedAt == null);
        if (c is null) return NotFound();
        if (await Db.DoctorClinicAssignments.AnyAsync(a => a.ClinicId == id && a.EndDate == null && a.DeletedAt == null))
        {
            FlashError("This clinic still has doctors assigned. End their assignments first, or deactivate the clinic instead.");
            return RedirectToAction(nameof(Index));
        }
        Db.Clinics.Remove(c);   // becomes a soft delete
        if (await SaveOrFlashAsync()) Flash("Clinic deleted.");
        return RedirectToAction(nameof(Index));
    }
}
