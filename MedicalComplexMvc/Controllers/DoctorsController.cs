using MedicalComplexMvc.Data;
using MedicalComplexMvc.Models;
using MedicalComplexMvc.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MedicalComplexMvc.Controllers;

[Authorize(Policy = "OwnerOnly")]
public class DoctorsController(AppDbContext db, ICurrentUser me, PasswordHasher<object> hasher) : AppController(db, me)
{
    private static readonly string[] Fields =
        { nameof(Doctor.FullName), nameof(Doctor.Phone), nameof(Doctor.Email), nameof(Doctor.LicenseNumber), nameof(Doctor.LicenseIssueDate),
          nameof(Doctor.LicenseExpiryDate), nameof(Doctor.YearsOfExperience), nameof(Doctor.Specialty), nameof(Doctor.SpecialtyDescription),
          nameof(Doctor.Education), nameof(Doctor.DateOfBirth), nameof(Doctor.Address), nameof(Doctor.EmploymentStartDate),
          nameof(Doctor.EmploymentEndDate), nameof(Doctor.Status) };

    public async Task<IActionResult> Index(string? q, int page = 1)
    {
        var query = Db.Doctors.AsNoTracking().Where(d => d.DeletedAt == null);
        if (!string.IsNullOrWhiteSpace(q)) query = query.Where(d => d.FullName.Contains(q) || d.Specialty.Contains(q) || d.Phone.Contains(q));
        ViewBag.Q = q;
        ViewBag.Clinics = await Db.DoctorClinicAssignments.AsNoTracking().Where(a => a.EndDate == null && a.DeletedAt == null)
            .Select(a => new { a.DoctorId, ClinicName = a.Clinic!.Name }).ToDictionaryAsync(x => x.DoctorId, x => x.ClinicName);
        return View(await PagedList<Doctor>.CreateAsync(query.OrderBy(d => d.FullName), page));
    }

    [HttpGet] public IActionResult Create() => View("Form", new Doctor());

    [HttpPost]
    public async Task<IActionResult> Create(string? _)
    {
        var d = new Doctor();
        var username = Request.Form["Username"].ToString().Trim();
        var password = Request.Form["Password"].ToString();
        if (!await BindAsync(d, Fields)) return View("Form", d);
        if (username.Length < 3) ModelState.AddModelError("Username", T("Username must be at least 3 characters."));
        if (password.Length < 10) ModelState.AddModelError("Password", T("Password must be at least 10 characters."));
        if (!ModelState.IsValid) return View("Form", d);

        var ok = await RunAsync(async () =>
        {
            await using var tx = await Db.Database.BeginTransactionAsync();
            Db.Doctors.Add(d);
            await Db.SaveChangesAsync();
            Db.DoctorAccounts.Add(new DoctorAccount { DoctorId = d.DoctorId, Username = username, PasswordHash = hasher.HashPassword(new object(), password) });
            await Db.SaveChangesAsync();
            await tx.CommitAsync();
        });
        if (!ok) return View("Form", d);
        Flash("Doctor and sign-in account created.");
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var d = await Db.Doctors.AsNoTracking().FirstOrDefaultAsync(x => x.DoctorId == id && x.DeletedAt == null);
        return d is null ? NotFound() : View("Form", d);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, string? _)
    {
        var d = await Db.Doctors.FirstOrDefaultAsync(x => x.DoctorId == id && x.DeletedAt == null);
        if (d is null) return NotFound();
        if (await BindAsync(d, Fields) && await SaveAsync()) { Flash("Doctor updated."); return RedirectToAction(nameof(Index)); }
        return View("Form", d);
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var d = await Db.Doctors.FirstOrDefaultAsync(x => x.DoctorId == id && x.DeletedAt == null);
        if (d is null) return NotFound();
        if (await Db.DoctorClinicAssignments.AnyAsync(a => a.DoctorId == id && a.EndDate == null && a.DeletedAt == null))
        {
            FlashError("End this doctor's clinic assignment before deleting the doctor.");
            return RedirectToAction(nameof(Index));
        }
        Db.Doctors.Remove(d);   // soft delete: visits keep pointing at the doctor
        if (await SaveOrFlashAsync()) Flash("Doctor deleted.");
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Account(int id)
    {
        var acct = await Db.DoctorAccounts.AsNoTracking().Include(a => a.Doctor).FirstOrDefaultAsync(a => a.DoctorId == id);
        return acct is null ? NotFound() : View(acct);
    }

    [HttpPost]
    public async Task<IActionResult> Account(int id, string status, string? newPassword)
    {
        var acct = await Db.DoctorAccounts.Include(a => a.Doctor).FirstOrDefaultAsync(a => a.DoctorId == id);
        if (acct is null) return NotFound();
        if (status is not ("Active" or "Inactive" or "Locked")) status = acct.Status;
        if (!string.IsNullOrEmpty(newPassword) && newPassword.Length < 10)
        {
            ModelState.AddModelError("", T("The new password must be at least 10 characters."));
            return View(acct);
        }
        acct.Status = status;
        if (status == "Active") { acct.FailedLoginCount = 0; acct.LockoutEnd = null; }
        if (!string.IsNullOrEmpty(newPassword)) acct.PasswordHash = hasher.HashPassword(new object(), newPassword);
        if (!await SaveAsync()) return View(acct);
        Flash("Account updated.");
        return RedirectToAction(nameof(Index));
    }
}
