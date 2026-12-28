using MedicalComplexMvc.Data;
using MedicalComplexMvc.Models;
using MedicalComplexMvc.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MedicalComplexMvc.Controllers;

/// <summary>Clinical data: doctors of the signed-in complex only. The owner has no access.</summary>
[Authorize(Policy = "DoctorOnly")]
public class PatientsController(AppDbContext db, ICurrentUser me) : AppController(db, me)
{
    private static readonly string[] Fields =
        { nameof(Patient.FullName), nameof(Patient.Phone), nameof(Patient.DateOfBirth), nameof(Patient.Gender),
          nameof(Patient.Address), nameof(Patient.Email), nameof(Patient.MedicalHistory) };

    public async Task<IActionResult> Index(string? q, int page = 1)
    {
        var query = Db.Patients.AsNoTracking().Where(p => p.DeletedAt == null);
        if (!string.IsNullOrWhiteSpace(q))
            query = query.Where(p => p.FullName.Contains(q) || p.Phone.Contains(q) || p.PatientNumber == q);
        ViewBag.Q = q;
        return View(await PagedList<Patient>.CreateAsync(query.OrderBy(p => p.FullName).ThenBy(p => p.PatientId), page));
    }

    public async Task<IActionResult> Details(int id)
    {
        var patient = await Db.Patients.AsNoTracking().FirstOrDefaultAsync(p => p.PatientId == id && p.DeletedAt == null);
        if (patient is null) return NotFound();
        return View(new PatientPage
        {
            Patient = patient,
            Related = await Db.RelatedPeople.AsNoTracking().Where(r => r.PatientId == id).OrderBy(r => r.RelationType).ToListAsync(),
            Visits = await Db.MedicalVisits.AsNoTracking().Include(v => v.Doctor).Where(v => v.PatientId == id).OrderByDescending(v => v.VisitDateTime).ToListAsync(),
            Appointments = await AppointmentRows().Where(a => a.PatientId == id).OrderByDescending(a => a.Start).ToListAsync(),
            Attachments = await Db.MedicalAttachments.AsNoTracking().Where(a => a.PatientId == id && a.DeletedAt == null).OrderByDescending(a => a.UploadedAt).ToListAsync()
        });
    }

    [HttpGet] public IActionResult Create() => View("Form", new Patient());

    [HttpPost]
    public async Task<IActionResult> Create(string? _)
    {
        var p = new Patient();
        if (!await BindAsync(p, Fields)) return View("Form", p);
        p.Phone = Normalize(p.Phone);
        var ok = await RunAsync(async () =>
        {
            await using var tx = await Db.Database.BeginTransactionAsync();
            p.PatientNumber = $"P-{await Db.NextNumberAsync("PatientNumber"):D8}";
            Db.Patients.Add(p);
            await Db.SaveChangesAsync();
            await tx.CommitAsync();
        });
        if (!ok) return View("Form", p);
        Flash(T("Patient {0} registered.", p.PatientNumber));
        return RedirectToAction(nameof(Details), new { id = p.PatientId });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var p = await Db.Patients.AsNoTracking().FirstOrDefaultAsync(x => x.PatientId == id && x.DeletedAt == null);
        return p is null ? NotFound() : View("Form", p);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, string? _)
    {
        var p = await Db.Patients.FirstOrDefaultAsync(x => x.PatientId == id && x.DeletedAt == null);
        if (p is null) return NotFound();
        if (await BindAsync(p, Fields))
        {
            p.Phone = Normalize(p.Phone);
            if (await SaveAsync()) { Flash("Patient updated."); return RedirectToAction(nameof(Details), new { id }); }
        }
        return View("Form", p);
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var p = await Db.Patients.FirstOrDefaultAsync(x => x.PatientId == id && x.DeletedAt == null);
        if (p is null) return NotFound();
        if (await Db.Appointments.AnyAsync(a => a.PatientId == id && a.Status == "Booked"))
        {
            FlashError("This patient has booked appointments. Cancel them first.");
            return RedirectToAction(nameof(Details), new { id });
        }
        Db.Patients.Remove(p);   // soft delete: the medical history is kept
        if (await SaveOrFlashAsync()) Flash("Patient removed from the active list (medical history is kept).");
        return RedirectToAction(nameof(Index));
    }

    private static string Normalize(string phone) => new(phone.Where(c => char.IsDigit(c) || c == '+').ToArray());
}
