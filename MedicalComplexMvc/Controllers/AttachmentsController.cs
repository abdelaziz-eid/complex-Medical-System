using MedicalComplexMvc.Data;
using MedicalComplexMvc.Models;
using MedicalComplexMvc.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace MedicalComplexMvc.Controllers;

/// <summary>Files live outside wwwroot and are only reachable through Download, which checks the tenant and the role.</summary>
[Authorize(Policy = "DoctorOnly")]
public class AttachmentsController(AppDbContext db, ICurrentUser me, IConfiguration config, IWebHostEnvironment env) : AppController(db, me)
{
    private const long MaxBytes = 10 * 1024 * 1024;
    private static readonly string[] Categories = { "MedicalReport", "LabTest", "Radiology", "Other" };

    // extension -> (content type, signature check)
    private static readonly Dictionary<string, (string ContentType, Func<byte[], bool> Check)> Allowed = new()
    {
        [".pdf"] = ("application/pdf", h => h.Length >= 4 && h[0] == 0x25 && h[1] == 0x50 && h[2] == 0x44 && h[3] == 0x46),
        [".png"] = ("image/png", h => h.Length >= 4 && h[0] == 0x89 && h[1] == 0x50 && h[2] == 0x4E && h[3] == 0x47),
        [".jpg"] = ("image/jpeg", h => h.Length >= 3 && h[0] == 0xFF && h[1] == 0xD8 && h[2] == 0xFF),
        [".jpeg"] = ("image/jpeg", h => h.Length >= 3 && h[0] == 0xFF && h[1] == 0xD8 && h[2] == 0xFF),
        [".dcm"] = ("application/dicom", h => h.Length >= 132 && h[128] == 0x44 && h[129] == 0x49 && h[130] == 0x43 && h[131] == 0x4D)
    };

    private string Root => Path.GetFullPath(Path.Combine(env.ContentRootPath, config["Storage:Root"] ?? "App_Data/uploads"));

    public async Task<IActionResult> Index(int patientId)
    {
        var patient = await Db.Patients.AsNoTracking().FirstOrDefaultAsync(p => p.PatientId == patientId && p.DeletedAt == null);
        if (patient is null) return NotFound();
        ViewBag.Patient = patient;
        return View(await Db.MedicalAttachments.AsNoTracking().Where(a => a.PatientId == patientId && a.DeletedAt == null).OrderByDescending(a => a.UploadedAt).ToListAsync());
    }

    [HttpGet]
    public async Task<IActionResult> Upload(int patientId)
    {
        var patient = await Db.Patients.AsNoTracking().FirstOrDefaultAsync(p => p.PatientId == patientId && p.DeletedAt == null);
        if (patient is null) return NotFound();
        await Lookups(patient);
        return View();
    }

    [HttpPost, RequestSizeLimit(MaxBytes + 1024 * 1024)]
    public async Task<IActionResult> Upload(int patientId, long? visitId, string fileType, IFormFile? file)
    {
        var patient = await Db.Patients.AsNoTracking().FirstOrDefaultAsync(p => p.PatientId == patientId && p.DeletedAt == null);
        if (patient is null) return NotFound();

        var ext = file is null ? "" : Path.GetExtension(file.FileName).ToLowerInvariant();
        if (file is null || file.Length == 0) ModelState.AddModelError("", T("Choose a file."));
        else if (file.Length > MaxBytes) ModelState.AddModelError("", T("The file is larger than 10 MB."));
        else if (!Allowed.ContainsKey(ext)) ModelState.AddModelError("", T("Allowed file types: PDF, PNG, JPG, DICOM."));
        else if (!Categories.Contains(fileType)) ModelState.AddModelError("", T("Choose a category."));

        if (ModelState.IsValid)
        {
            var header = new byte[132];
            await using (var s = file!.OpenReadStream()) { _ = await s.ReadAsync(header.AsMemory(0, 132)); }
            if (!Allowed[ext].Check(header)) ModelState.AddModelError("", T("The file content does not match its extension."));
        }

        if (ModelState.IsValid)
        {
            var relative = Path.Combine(Me.ComplexId.ToString(), patientId.ToString(), Guid.NewGuid().ToString("N") + ext);
            var full = Path.GetFullPath(Path.Combine(Root, relative));
            Directory.CreateDirectory(Path.GetDirectoryName(full)!);
            await using (var target = System.IO.File.Create(full)) await file!.CopyToAsync(target);

            var ok = await RunAsync(async () =>
            {
                Db.MedicalAttachments.Add(new MedicalAttachment
                {
                    PatientId = patientId, VisitId = visitId,
                    FileName = Path.GetFileName(file.FileName), FilePath = relative.Replace('\\', '/'), FileType = fileType,
                    ContentType = Allowed[ext].ContentType, SizeBytes = file.Length, UploadedAt = DateTime.UtcNow
                });
                await Db.SaveChangesAsync();
            });
            if (ok) { Flash("File uploaded."); return RedirectToAction(nameof(Index), new { patientId }); }
            System.IO.File.Delete(full);   // keep storage and database consistent
        }
        await Lookups(patient);
        return View();
    }

    public async Task<IActionResult> Download(long id)
    {
        var a = await Db.MedicalAttachments.AsNoTracking().FirstOrDefaultAsync(x => x.AttachmentId == id && x.DeletedAt == null);
        if (a is null) return NotFound();
        var full = Path.GetFullPath(Path.Combine(Root, a.FilePath));
        if (!full.StartsWith(Root, StringComparison.Ordinal) || !System.IO.File.Exists(full)) return NotFound();
        return PhysicalFile(full, a.ContentType, a.FileName);
    }

    [HttpPost]
    public async Task<IActionResult> Delete(long id)
    {
        var a = await Db.MedicalAttachments.FirstOrDefaultAsync(x => x.AttachmentId == id && x.DeletedAt == null);
        if (a is null) return NotFound();
        var patientId = a.PatientId;
        Db.MedicalAttachments.Remove(a);   // soft delete; the stored file is kept for retention
        if (await SaveOrFlashAsync()) Flash("Attachment removed.");
        return RedirectToAction(nameof(Index), new { patientId });
    }

    private async Task Lookups(Patient patient)
    {
        ViewBag.Patient = patient;
        var visits = await Db.MedicalVisits.AsNoTracking().Where(v => v.PatientId == patient.PatientId).OrderByDescending(v => v.VisitDateTime)
            .Select(v => new { v.VisitId, v.VisitDateTime }).ToListAsync();
        ViewBag.Visits = new SelectList(visits.Select(v => new { v.VisitId, Text = v.VisitDateTime.ToString("yyyy-MM-dd HH:mm") + " UTC" }), "VisitId", "Text");
        ViewBag.Categories = new SelectList(Categories.Select(c => new { Value = c, Text = T(c) }), "Value", "Text");
    }
}
