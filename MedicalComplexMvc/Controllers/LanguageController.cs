using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;

namespace MedicalComplexMvc.Controllers;

[AllowAnonymous]
public class LanguageController : Controller
{
    /// <summary>Saves the chosen language in a cookie (Arabic is the default when nothing is saved or sent by the browser).</summary>
    [HttpPost]
    public IActionResult Set(string culture, string? returnUrl)
    {
        if (culture is not ("ar" or "en")) culture = "ar";
        Response.Cookies.Append(
            CookieRequestCultureProvider.DefaultCookieName,
            CookieRequestCultureProvider.MakeCookieValue(new RequestCulture(culture)),
            new CookieOptions { Expires = DateTimeOffset.UtcNow.AddYears(1), IsEssential = true, HttpOnly = true, Secure = true, SameSite = SameSiteMode.Lax });
        return Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl!) : RedirectToAction("Index", "Home");
    }
}
