using MedicalComplexMvc.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace MedicalComplexMvc;

/// <summary>Safety net: a BusinessRuleException that escapes an action becomes a friendly message.</summary>
public sealed class BusinessExceptionFilter : IExceptionFilter
{
    public void OnException(ExceptionContext context)
    {
        if (context.Exception is not BusinessRuleException ex) return;
        var http = context.HttpContext;
        var loc = http.RequestServices.GetRequiredService<Microsoft.Extensions.Localization.IStringLocalizer<SharedResource>>();
        var message = ex.Args.Length == 0 ? loc[ex.Key].Value : loc[ex.Key, ex.Args].Value;

        if (HttpMethods.IsPost(http.Request.Method))
        {
            http.RequestServices.GetRequiredService<ITempDataDictionaryFactory>().GetTempData(http)["Error"] = message;
            var referer = http.Request.Headers.Referer.ToString();
            var target = Uri.TryCreate(referer, UriKind.Absolute, out var uri)
                         && string.Equals(uri.Host, http.Request.Host.Host, StringComparison.OrdinalIgnoreCase)
                ? uri.PathAndQuery : "/";
            context.Result = new RedirectResult(target);
        }
        else
        {
            context.Result = new ContentResult { StatusCode = StatusCodes.Status400BadRequest, ContentType = "text/plain; charset=utf-8", Content = message };
        }
        context.ExceptionHandled = true;
    }
}
