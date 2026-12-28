using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.DataAnnotations;
using Microsoft.Extensions.Localization;

namespace MedicalComplexMvc.Helpers;

/// <summary>
/// The framework's default validation messages are English-only. This gives the common validation attributes an
/// explicit message key, so the localizer (SharedResource.*.resx) can translate them, including to Arabic.
/// </summary>
public sealed class LocalizedValidationAttributeAdapterProvider : IValidationAttributeAdapterProvider
{
    private readonly ValidationAttributeAdapterProvider _inner = new();

    public IAttributeAdapter? GetAttributeAdapter(ValidationAttribute attribute, IStringLocalizer? stringLocalizer)
    {
        if (attribute.ErrorMessage is null && attribute.ErrorMessageResourceName is null)
        {
            attribute.ErrorMessage = attribute switch
            {
                RequiredAttribute => "The {0} field is required.",
                StringLengthAttribute => "The field {0} must be between {2} and {1} characters.",
                MinLengthAttribute => "The field {0} must be a string with a minimum length of {1}.",
                RangeAttribute => "The field {0} must be between {1} and {2}.",
                EmailAddressAttribute => "The {0} field is not a valid e-mail address.",
                RegularExpressionAttribute => "The field {0} is invalid.",
                CompareAttribute => "'{0}' and '{1}' do not match.",
                _ => null
            };
        }
        return _inner.GetAttributeAdapter(attribute, stringLocalizer);
    }
}
