using MedicalComplexMvc.Data;
using MedicalComplexMvc.Models;
using MedicalComplexMvc.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MedicalComplexMvc.Controllers;

[Authorize(Policy = "DoctorOnly")]
public class RelatedPersonsController(AppDbContext db, ICurrentUser me) : AppController(db, me)
{
    private static readonly string[] Fields =
        { nameof(RelatedPerson.FullName), nameof(RelatedPerson.Phone), nameof(RelatedPerson.Relationship), nameof(RelatedPerson.RelationType) };

    [HttpGet]
    public async Task<IActionResult> Create(int patientId)
    {
        var patient = await Db.Patients.AsNoTracking().FirstOrDefaultAsync(p => p.PatientId == patientId && p.DeletedAt == null);
        if (patient is null) return NotFound();
        ViewBag.PatientName = patient.FullName;
        return View("Form", new RelatedPerson { PatientId = patientId });
    }

    [HttpPost]
    public async Task<IActionResult> Create(int patientId, string? _)
    {
        var patient = await Db.Patients.AsNoTracking().FirstOrDefaultAsync(p => p.PatientId == patientId && p.DeletedAt == null);
        if (patient is null) return NotFound();
        var r = new RelatedPerson { PatientId = patientId };
        if (await BindAsync(r, Fields) && await RunAsync(async () => { Db.RelatedPeople.Add(r); await Db.SaveChangesAsync(); }))
        {
            Flash("Contact person added.");
            return RedirectToAction("Details", "Patients", new { id = patientId });
        }
        ViewBag.PatientName = patient.FullName;
        return View("Form", r);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var r = await Db.RelatedPeople.AsNoTracking().FirstOrDefaultAsync(x => x.RelatedPersonId == id);
        if (r is null) return NotFound();
        ViewBag.PatientName = await Db.Patients.Where(p => p.PatientId == r.PatientId).Select(p => p.FullName).FirstOrDefaultAsync();
        return View("Form", r);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, string? _)
    {
        var r = await Db.RelatedPeople.FirstOrDefaultAsync(x => x.RelatedPersonId == id);
        if (r is null) return NotFound();
        if (await BindAsync(r, Fields) && await SaveAsync())
        {
            Flash("Contact person updated.");
            return RedirectToAction("Details", "Patients", new { id = r.PatientId });
        }
        ViewBag.PatientName = await Db.Patients.Where(p => p.PatientId == r.PatientId).Select(p => p.FullName).FirstOrDefaultAsync();
        return View("Form", r);
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var r = await Db.RelatedPeople.FirstOrDefaultAsync(x => x.RelatedPersonId == id);
        if (r is null) return NotFound();
        var patientId = r.PatientId;
        Db.RelatedPeople.Remove(r);
        if (await SaveOrFlashAsync()) Flash("Contact person removed.");
        return RedirectToAction("Details", "Patients", new { id = patientId });
    }
}
