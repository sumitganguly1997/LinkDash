using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

[Authorize(AuthenticationSchemes = "Owner")]
public class DashboardPage(LinkDb db) : PageModel
{
    public Summary Data { get; set; } = new([], []);
    [BindProperty] public string Destination { get; set; } = "";
    [BindProperty] public string? Alias { get; set; }
    [BindProperty] public DateTime? Expiry { get; set; }
    [TempData] public string? Notice { get; set; }

    // GET displays fresh counts. POST handles the create form.
    public async Task OnGetAsync() => Data = await LinkService.Dashboard(db);

    public async Task<IActionResult> OnPostAsync()
    {
        if (ModelState.IsValid)
        {
            // The form explicitly asks for UTC, regardless of the server's timezone.
            DateTimeOffset? end = Expiry is DateTime value ? new DateTimeOffset(value, TimeSpan.Zero) : null;
            var result = await LinkService.CreateLink(new NewLink(Destination, Alias, end), db);
            if (result is IStatusCodeHttpResult { StatusCode: 201 })
            {
                Notice = "Link created. Open it below, then refresh to see the click.";
                return RedirectToPage();
            }
            ModelState.AddModelError("", (result as IValueHttpResult)?.Value as string ?? "Could not save link.");
        }
        await OnGetAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostLogoutAsync()
    {
        await HttpContext.SignOutAsync("Owner");
        return RedirectToPage("/SignIn");
    }
}
