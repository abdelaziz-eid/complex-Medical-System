using MedicalComplexMvc.Data;
using MedicalComplexMvc.Models;
using MedicalComplexMvc.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace MedicalComplexMvc.Controllers;

[Authorize(Policy = "OwnerOnly")]
public class ShiftTemplatesController(AppDbContext db, ICurrentUser me) : AppController(db, me)
{
    private async Task Lookups() =>
        ViewBag.Clinics = new SelectList(await Db.Clinics.AsNoTracking().Where(c => c.DeletedAt == null && c.Status == "Active")
            .OrderBy(c => c.Name).ToListAsync(), "ClinicId", "Name");

    public async Task<IActionResult> Index(int? clinicId, int page = 1)
    {
        var query = Db.ShiftTemplates.AsNoTracking().Include(t => t.Clinic).AsQueryable();
        if (clinicId is not null) query = query.Where(t => t.ClinicId == clinicId);
        ViewBag.ClinicId = clinicId;
        await Lookups();
        return View(await PagedList<ShiftTemplate>.CreateAsync(query.OrderBy(t => t.Clinic!.Name).ThenBy(t => t.DayOfWeek).ThenBy(t => t.StartTime), page));
    }

    [HttpGet]
    public async Task<IActionResult> Create() { await Lookups(); return View("Form", new ShiftTemplate()); }

    [HttpPost]
    public async Task<IActionResult> Create(string? _)
    {
        var t = new ShiftTemplate();
        if (await BindAsync(t, nameof(t.ClinicId), nameof(t.DayOfWeek), nameof(t.StartTime), nameof(t.EndTime), nameof(t.EffectiveFrom), nameof(t.EffectiveTo), nameof(t.IsActive))
            && Validate(t) && await RunAsync(async () => { Db.ShiftTemplates.Add(t); await Db.SaveChangesAsync(); }))
        {
            Flash("Shift template created.");
            return RedirectToAction(nameof(Index));
        }
        await Lookups();
        return View("Form", t);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var t = await Db.ShiftTemplates.AsNoTracking().Include(x => x.Clinic).FirstOrDefaultAsync(x => x.ShiftTemplateId == id);
        if (t is null) return NotFound();
        await Lookups();
        return View("Form", t);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, string? _)
    {
        var t = await Db.ShiftTemplates.Include(x => x.Clinic).FirstOrDefaultAsync(x => x.ShiftTemplateId == id);
        if (t is null) return NotFound();
        // Changing a template never rewrites shifts that were already generated from it.
        if (await BindAsync(t, nameof(t.DayOfWeek), nameof(t.StartTime), nameof(t.EndTime), nameof(t.EffectiveFrom), nameof(t.EffectiveTo), nameof(t.IsActive))
            && Validate(t) && await SaveAsync())
        {
            Flash("Shift template updated.");
            return RedirectToAction(nameof(Index));
        }
        await Lookups();
        return View("Form", t);
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var t = await Db.ShiftTemplates.FirstOrDefaultAsync(x => x.ShiftTemplateId == id);
        if (t is null) return NotFound();
        if (await Db.Shifts.AnyAsync(s => s.ShiftTemplateId == id))
        {
            FlashError("Shifts were generated from this template. Deactivate it instead of deleting it.");
            return RedirectToAction(nameof(Index));
        }
        Db.ShiftTemplates.Remove(t);
        if (await SaveOrFlashAsync()) Flash("Shift template deleted.");
        return RedirectToAction(nameof(Index));
    }

    private bool Validate(ShiftTemplate t)
    {
        if (t.EndTime <= t.StartTime) ModelState.AddModelError(nameof(t.EndTime), T("End time must be after the start time."));
        if (t.EffectiveTo is not null && t.EffectiveTo < t.EffectiveFrom) ModelState.AddModelError(nameof(t.EffectiveTo), T("Must not be before 'Effective from'."));
        return ModelState.IsValid;
    }
}
