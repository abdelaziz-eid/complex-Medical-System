using System.Security.Claims;

namespace MedicalComplexMvc.Services;

public static class Roles
{
    public const string Owner = "Owner";
    public const string Doctor = "Doctor";
}

/// <summary>A violated business rule whose message is safe to show to the user.</summary>
public sealed class BusinessRuleException(string key, params object[] args)
    : Exception(args.Length == 0 ? key : string.Format(key, args))
{
    /// <summary>English message text that doubles as the resource key ({0}-style placeholders).</summary>
    public string Key { get; } = key;
    public object[] Args { get; } = args;
}

/// <summary>ComplexId always comes from the signed auth cookie, never from request input.</summary>
public interface ICurrentUser
{
    bool IsAuthenticated { get; }
    int ComplexId { get; }
    string Role { get; }
    int? DoctorId { get; }
    string TimeZoneId { get; }
    string DisplayName { get; }
    string ComplexName { get; }
}

public sealed class HttpContextCurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    private ClaimsPrincipal? Principal => accessor.HttpContext?.User;

    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated == true;

    public int ComplexId => IsAuthenticated && int.TryParse(Principal!.FindFirstValue("complex_id"), out var id)
        ? id
        : throw new BusinessRuleException("You are not signed in.");

    public string Role => Principal?.FindFirstValue(ClaimTypes.Role) ?? "";
    public int? DoctorId => int.TryParse(Principal?.FindFirstValue("doctor_id"), out var id) ? id : null;
    public string TimeZoneId => Principal?.FindFirstValue("tz") ?? "UTC";
    public string DisplayName => Principal?.FindFirstValue(ClaimTypes.Name) ?? "";
    public string ComplexName => Principal?.FindFirstValue("complex_name") ?? "";
}

public static class TimeHelper
{
    public static TimeZoneInfo Zone(string id)
    {
        try { return TimeZoneInfo.FindSystemTimeZoneById(id); }
        catch (Exception ex) when (ex is TimeZoneNotFoundException or InvalidTimeZoneException)
        {
            throw new BusinessRuleException("Unknown time zone '{0}'.", id);
        }
    }

    public static DateTime LocalToUtc(DateTime local, string tz)
    {
        try { return TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(local, DateTimeKind.Unspecified), Zone(tz)); }
        catch (ArgumentException) { throw new BusinessRuleException("That local time does not exist (daylight-saving gap)."); }
    }

    public static DateTime UtcToLocal(DateTime utc, string tz) =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), Zone(tz));

    public static (DateTime FromUtc, DateTime ToUtc) DayRangeUtc(DateTime localDate, string tz) =>
        (LocalToUtc(localDate.Date, tz), LocalToUtc(localDate.Date.AddDays(1), tz));

    public static string Local(this ICurrentUser me, DateTime utc, string format = "yyyy-MM-dd HH:mm") =>
        UtcToLocal(utc, me.TimeZoneId).ToString(format);

    public static DateTime Today(this ICurrentUser me) => UtcToLocal(DateTime.UtcNow, me.TimeZoneId).Date;
}

public interface IPaged
{
    int Page { get; }
    int TotalPages { get; }
    int Total { get; }
}

public sealed class PagedList<T> : IPaged
{
    public const int PageSize = 20;
    public IReadOnlyList<T> Items { get; private init; } = Array.Empty<T>();
    public int Page { get; private init; }
    public int Total { get; private init; }
    public int TotalPages => (int)Math.Ceiling(Total / (double)PageSize);

    public static async Task<PagedList<T>> CreateAsync(IQueryable<T> query, int page)
    {
        page = Math.Max(1, page);
        var total = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.CountAsync(query);
        var items = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.ToListAsync(
            query.Skip((page - 1) * PageSize).Take(PageSize));
        return new PagedList<T> { Items = items, Page = page, Total = total };
    }
}
