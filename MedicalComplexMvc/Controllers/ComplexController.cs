using MedicalComplexMvc.Data;
using MedicalComplexMvc.Models;
using MedicalComplexMvc.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MedicalComplexMvc.Controllers;

[Authorize(Policy = "OwnerOnly")]
public class ComplexController(AppDbContext db, ICurrentUser me) : AppController(db, me)
{
    private Task<MedicalComplex> Load() => Db.MedicalComplexes.FirstAsync(c => c.ComplexId == Me.ComplexId);

    public async Task<IActionResult> Index()
    {
        ViewBag.Contacts = await Db.ComplexContacts.AsNoTracking().OrderBy(c => c.ContactType).ThenBy(c => c.ContactValue).ToListAsync();
        return View(await Db.MedicalComplexes.AsNoTracking().FirstAsync(c => c.ComplexId == Me.ComplexId));
    }

    [HttpGet] public async Task<IActionResult> Edit() => View(await Load());

    [HttpPost]
    public async Task<IActionResult> Edit(string? _)
    {
        var c = await Load();
        if (await BindAsync(c, nameof(c.Name), nameof(c.Address), nameof(c.Description), nameof(c.Website),
                nameof(c.MedicalLicenseNumber), nameof(c.OpeningDate), nameof(c.TimeZoneId)))
        {
            try { TimeHelper.Zone(c.TimeZoneId); }
            catch (BusinessRuleException ex) { ModelState.AddModelError(nameof(c.TimeZoneId), T(ex.Key, ex.Args)); return View(c); }
            if (await SaveAsync()) { Flash("Settings saved. Sign in again for a changed time zone to apply."); return RedirectToAction(nameof(Index)); }
        }
        return View(c);
    }

    [HttpPost]
    public async Task<IActionResult> AddContact(string contactType, string contactValue)
    {
        if (contactType is not ("Phone" or "Email") || string.IsNullOrWhiteSpace(contactValue)
            || (contactType == "Email" && !contactValue.Contains('@')))
        {
            FlashError("Enter a valid phone number or email.");
            return RedirectToAction(nameof(Index));
        }
        Db.ComplexContacts.Add(new ComplexContact { ContactType = contactType, ContactValue = contactValue.Trim() });
        if (await SaveOrFlashAsync()) Flash("Contact added.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> DeleteContact(int id)
    {
        var contact = await Db.ComplexContacts.FirstOrDefaultAsync(c => c.ContactId == id);
        if (contact is null) return NotFound();
        Db.ComplexContacts.Remove(contact);
        if (await SaveOrFlashAsync()) Flash("Contact removed.");
        return RedirectToAction(nameof(Index));
    }
}
