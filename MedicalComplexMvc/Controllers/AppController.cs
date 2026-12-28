using MedicalComplexMvc.Data;
using MedicalComplexMvc.Models;
using MedicalComplexMvc.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace MedicalComplexMvc.Controllers;

public abstract class AppController(AppDbContext db, ICurrentUser me) : Controller
{
    protected AppDbContext Db => db;
    protected ICurrentUser Me => me;

    private IStringLocalizer<SharedResource> Loc => HttpContext.RequestServices.GetRequiredService<IStringLocalizer<SharedResource>>();

    /// <summary>Translates a message key (the English text) into the current UI language; {0}-style arguments are supported.</summary>
    protected string T(string key, params object[] args) => args.Length == 0 ? Loc[key].Value : Loc[key, args].Value;

    protected void Flash(string message) => TempData["Success"] = T(message);
    protected void FlashError(string message) => TempData["Error"] = T(message);

    /// <summary>Binds only the listed properties (protects ComplexId, status, audit columns from over-posting).</summary>
    protected Task<bool> BindAsync<T>(T model, params string[] props) where T : class =>
        TryUpdateModelAsync(model, "", m => m.PropertyName != null && props.Contains(m.PropertyName));

    /// <summary>Runs a save; database and business-rule errors become model errors instead of a crash page.</summary>
    protected async Task<bool> RunAsync(Func<Task> work)
    {
        try
        {
            await work();
            return true;
        }
        catch (BusinessRuleException ex) { ModelState.AddModelError("", T(ex.Key, ex.Args)); }
        catch (DbUpdateConcurrencyException) { ModelState.AddModelError("", T("Someone else changed this record at the same time. Reload the page and try again.")); }
        catch (DbUpdateException ex) { ModelState.AddModelError("", T(SqlMessages.Friendly(ex))); }
        Db.ChangeTracker.Clear();
        return false;
    }

    protected Task<bool> SaveAsync() => RunAsync(() => Db.SaveChangesAsync());

    /// <summary>For POST actions that redirect: shows the error after the redirect.</summary>
    protected Task<bool> SaveOrFlashAsync() => RunOrFlashAsync(() => Db.SaveChangesAsync());

    protected async Task<bool> RunOrFlashAsync(Func<Task> work)
    {
        if (await RunAsync(work)) return true;
        FlashError(string.Join(" ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage)));
        ModelState.Clear();
        return false;
    }

    /// <summary>One row per appointment with patient, time, doctor and clinic (LINQ projection, no entity graph loaded).</summary>
    protected IQueryable<AppointmentRow> AppointmentRows() =>
        from a in Db.Appointments.AsNoTracking()
        select new AppointmentRow
        {
            AppointmentId = a.AppointmentId, Number = a.AppointmentNumber, Status = a.Status,
            PatientId = a.PatientId, PatientName = a.Patient!.FullName,
            Start = a.Slot!.StartDateTime, End = a.Slot.EndDateTime,
            DoctorId = a.Slot.Shift!.Assignment!.DoctorId, DoctorName = a.Slot.Shift.Assignment.Doctor!.FullName,
            ClinicName = a.Slot.Shift.Clinic!.Name
        };
}
