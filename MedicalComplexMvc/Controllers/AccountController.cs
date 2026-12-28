using System.Security.Claims;
using MedicalComplexMvc.Data;
using MedicalComplexMvc.Models;
using MedicalComplexMvc.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace MedicalComplexMvc.Controllers;

[AllowAnonymous]
public class AccountController(AppDbContext db, ICurrentUser me, PasswordHasher<object> hasher, IConfiguration config, IStringLocalizer<SharedResource> loc)
    : AppController(db, me)
{
    private const int MaxFailed = 5;
    private const string Generic = "Invalid credentials, or the account is locked or inactive.";
    private bool RegistrationEnabled => config.GetValue("Features:AllowComplexRegistration", false);

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        ViewBag.RegistrationEnabled = RegistrationEnabled;
        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost, EnableRateLimiting("login")]
    public async Task<IActionResult> Login(LoginViewModel m)
    {
        ViewBag.RegistrationEnabled = RegistrationEnabled;
        IActionResult Fail() { ModelState.AddModelError("", loc[Generic].Value); m.Password = ""; return View(m); }
        if (!ModelState.IsValid) return View(m);

        var code = m.ComplexCode.Trim().ToLowerInvariant();
        var username = m.Username.Trim();
        var complex = await Db.MedicalComplexes.AsNoTracking()
            .FirstOrDefaultAsync(c => c.Code == code && c.Status == "Active" && c.DeletedAt == null);
        if (complex is null) return Fail();

        int? doctorId = null;
        string display;
        var now = DateTime.UtcNow;

        if (m.Role == Roles.Owner)
        {
            var admin = await Db.LocalAdmins.FirstOrDefaultAsync(a => a.ComplexId == complex.ComplexId && a.Username == username);
            if (admin is null || admin.Status != "Active" || admin.LockoutEnd > now) return Fail();
            if (hasher.VerifyHashedPassword(new object(), admin.PasswordHash, m.Password) == PasswordVerificationResult.Failed)
            {
                admin.FailedLoginCount++;
                if (admin.FailedLoginCount >= MaxFailed) admin.LockoutEnd = now.AddMinutes(15);
                await Db.SaveChangesAsync();
                return Fail();
            }
            admin.FailedLoginCount = 0; admin.LockoutEnd = null; admin.LastLoginAt = now;
            await Db.SaveChangesAsync();
            display = complex.Name;
        }
        else
        {
            var acct = await Db.DoctorAccounts.IgnoreQueryFilters().Include(a => a.Doctor)
                .FirstOrDefaultAsync(a => a.ComplexId == complex.ComplexId && a.Username == username);
            if (acct is null || acct.Status != "Active" || acct.LockoutEnd > now
                || acct.Doctor is null || acct.Doctor.Status != "Active" || acct.Doctor.DeletedAt != null) return Fail();
            if (hasher.VerifyHashedPassword(new object(), acct.PasswordHash, m.Password) == PasswordVerificationResult.Failed)
            {
                acct.FailedLoginCount++;
                if (acct.FailedLoginCount >= MaxFailed) acct.LockoutEnd = now.AddMinutes(15);
                await Db.SaveChangesAsync();
                return Fail();
            }
            acct.FailedLoginCount = 0; acct.LockoutEnd = null; acct.LastLoginAt = now;
            await Db.SaveChangesAsync();
            doctorId = acct.DoctorId;
            display = acct.Doctor.FullName;
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.Name, display), new(ClaimTypes.Role, m.Role),
            new("complex_id", complex.ComplexId.ToString()), new("tz", complex.TimeZoneId), new("complex_name", complex.Name)
        };
        if (doctorId is int id) claims.Add(new Claim("doctor_id", id.ToString()));
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme)));

        return Url.IsLocalUrl(m.ReturnUrl) ? LocalRedirect(m.ReturnUrl!) : RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult Register() => RegistrationEnabled ? View(new RegisterViewModel()) : NotFound();

    [HttpPost]
    public async Task<IActionResult> Register(RegisterViewModel m)
    {
        if (!RegistrationEnabled) return NotFound();
        if (!ModelState.IsValid) return View(m);
        try { TimeHelper.Zone(m.TimeZoneId); }
        catch (BusinessRuleException ex) { ModelState.AddModelError(nameof(m.TimeZoneId), T(ex.Key, ex.Args)); return View(m); }

        var ok = await RunAsync(async () =>
        {
            await using var tx = await Db.Database.BeginTransactionAsync();
            var complex = new MedicalComplex { Code = m.ComplexCode.Trim().ToLowerInvariant(), Name = m.ComplexName.Trim(), Address = m.Address.Trim(), TimeZoneId = m.TimeZoneId };
            Db.MedicalComplexes.Add(complex);
            await Db.SaveChangesAsync();
            Db.LocalAdmins.Add(new LocalAdmin { ComplexId = complex.ComplexId, Username = m.OwnerUsername.Trim(), PasswordHash = hasher.HashPassword(new object(), m.OwnerPassword) });
            Db.ComplexSequences.Add(new ComplexSequence { ComplexId = complex.ComplexId, SequenceName = "PatientNumber" });
            Db.ComplexSequences.Add(new ComplexSequence { ComplexId = complex.ComplexId, SequenceName = "AppointmentNumber" });
            await Db.SaveChangesAsync();
            await tx.CommitAsync();
        });
        if (!ok) return View(m);

        Flash(loc["Medical complex created. Sign in as Owner with your complex code."].Value);
        return RedirectToAction(nameof(Login));
    }

    [HttpPost, Authorize]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    public IActionResult Denied() => RedirectToAction("Status", "Home", new { code = 403 });
}
