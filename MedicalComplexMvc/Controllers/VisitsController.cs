using MedicalComplexMvc.Data;
using MedicalComplexMvc.Models;
using MedicalComplexMvc.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MedicalComplexMvc.Controllers;

/// <summary>
/// Visits are created by completing an appointment and are never deleted. Any doctor of the complex can read them
/// (patient history); only the doctor who conducted a visit can amend its diagnosis and treatment.
/// </summary>
[Authorize(Policy = "DoctorOnly")]
public class VisitsController(AppDbContext db, ICurrentUser me) : AppController(db, me)
{
    public async Task<IActionResult> Index(int page = 1)
    {
        var doctorId = Me.DoctorId;
        var query = Db.MedicalVisits.AsNoTracking().Include(v => v.Patient).Where(v => v.DoctorId == doctorId);
        return View(await PagedList<MedicalVisit>.CreateAsync(query.OrderByDescending(v => v.VisitDateTime), page));
    }

    public async Task<IActionResult> Details(long id)
    {
        var v = await Db.MedicalVisits.AsNoTracking().Include(x => x.Patient).Include(x => x.Doctor).FirstOrDefaultAsync(x => x.VisitId == id);
        return v is null ? NotFound() : View(v);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(long id)
    {
        var doctorId = Me.DoctorId;
        var v = await Db.MedicalVisits.AsNoTracking().Include(x => x.Patient).FirstOrDefaultAsync(x => x.VisitId == id && x.DoctorId == doctorId);
        return v is null ? NotFound() : View(v);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(long id, string? _)
    {
        var doctorId = Me.DoctorId;
        var v = await Db.MedicalVisits.Include(x => x.Patient).FirstOrDefaultAsync(x => x.VisitId == id && x.DoctorId == doctorId);
        if (v is null) return NotFound();
        if (await BindAsync(v, nameof(v.Diagnosis), nameof(v.Treatment)) && await SaveAsync())
        {
            Flash("Visit updated.");
            return RedirectToAction(nameof(Details), new { id });
        }
        return View(v);
    }
}
