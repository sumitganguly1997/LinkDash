using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Security.Claims;

public class LoginPage(OwnerLogin owner) : PageModel
{
    public async Task<IActionResult> OnPostAsync(string password)
    {
        if (!owner.Matches(password))
        {
            ModelState.AddModelError("", "Check your password and try again.");
            return Page();
        }
        // ASP.NET Core issues the cookie. The password is never stored in it.
        var identity = new ClaimsIdentity(new[] { new Claim(ClaimTypes.Name, "Owner") }, "Owner");
        await HttpContext.SignInAsync("Owner", new ClaimsPrincipal(identity));
        return RedirectToPage("/Index");
    }
}
