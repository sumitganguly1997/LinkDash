using Microsoft.EntityFrameworkCore;
using Microsoft.Data.Sqlite;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

// Both the Razor dashboard and REST API use these same rules.
public static class LinkService
{
    public static async Task<IResult> CreateLink(NewLink request, LinkDb db)
    {
        var url = request.Url?.Trim();
        if (url is null || url.Length > 2048 || !Uri.TryCreate(url, UriKind.Absolute, out var target)
            || target.Scheme is not ("http" or "https") || target.UserInfo != "")
            return Results.BadRequest("Enter a full http or https URL without credentials.");

        // A blank alias gets a random 8-character code. Store all codes in lowercase.
        var code = request.Alias?.Trim().ToLowerInvariant();
        if (string.IsNullOrEmpty(code)) code = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(4));
        if (!Regex.IsMatch(code, "^[a-z0-9-]{3,32}$"))
            return Results.BadRequest("Use 3–32 letters, numbers or hyphens.");

        var now = DateTime.UtcNow;
        if (request.Expires is DateTimeOffset expiry && expiry.UtcDateTime <= now)
            return Results.BadRequest("Pick a future expiry time.");

        if (await db.Links.AnyAsync(x => x.Code == code))
            return Results.Conflict("That code is taken. Try another.");
        var link = new ShortLink { Code = code, Url = target.AbsoluteUri,
            Created = now, Expires = request.Expires?.UtcDateTime };
        db.Links.Add(link);
        try { await db.SaveChangesAsync(); }
        // A unique database index prevents duplicates even when two requests arrive together.
        catch (DbUpdateException ex) when (ex.InnerException is SqliteException { SqliteExtendedErrorCode: 2067 })
        {
            return Results.Conflict("That code is taken. Try another.");
        }
        return Results.Created("/r/" + code, new { code });
    }

    public static async Task<Summary> Dashboard(LinkDb db)
    {
        var today = DateTime.UtcNow.Date;
        var start = today.AddDays(-6);
        // EF translates these LINQ expressions into SQL. Only the totals go to React.
        var links = await db.Links.OrderByDescending(x => x.Id)
            .Select(x => new Row(x.Code, x.Url, x.Expires, x.Clicks.Count))
            .ToListAsync();
        var totals = await db.Clicks.Where(c => c.At >= start).GroupBy(c => c.At.Date)
            .Select(g => new { Day = g.Key, Count = g.Count() }).ToDictionaryAsync(x => x.Day, x => x.Count);
        // Include quiet days so the chart always has seven columns.
        var days = Enumerable.Range(0,7).Select(i => start.AddDays(i))
            .Select(day => new DayTotal(day.ToString("yyyy-MM-dd"), totals.GetValueOrDefault(day))).ToList();
        return new Summary(links, days);
    }

}

public record NewLink(string? Url, string? Alias, DateTimeOffset? Expires);

public record Summary(List<Row> Links, List<DayTotal> Days);
public record Row(string Code,string Url,DateTime? Expires,int Clicks);
public record DayTotal(string Date,int Count);
