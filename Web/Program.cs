using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddDbContext<LinkDb>(options => options.UseSqlite("Data Source=links.db"));
builder.Services.AddRazorPages();
var login = new OwnerLogin();
builder.Services.AddSingleton(login);
login.Configure(builder.Services);

var app = builder.Build();
// Create the tables on first run. The SQLite file survives server restarts.
using (var scope = app.Services.CreateScope())
    scope.ServiceProvider.GetRequiredService<LinkDb>().Database.EnsureCreated();


app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();
app.MapRazorPages();
app.MapPost("/login", (Credentials input) => login.SignIn(input));

// Only the owner can create links and see traffic.
var api = app.MapGroup("/api").RequireAuthorization();
api.MapPost("/links", LinkService.CreateLink);
api.MapGet("/links", LinkService.Dashboard);

// Visitors only need the short URL. They never need the owner's password.
app.MapGet("/r/{code}", RedirectVisitor);
app.Run();

static async Task<IResult> RedirectVisitor(string code, LinkDb db, HttpResponse response)
{
    var alias = code.ToLowerInvariant();
    var link = await db.Links.SingleOrDefaultAsync(x => x.Code == alias);
    if (link == null) return Results.NotFound("Unknown link.");
    var now = DateTime.UtcNow;
    if (link.Expires <= now) return Results.Text("Link expired.", statusCode: 410);

    // Record one visit per valid request. No IP address or browser details are needed.
    db.Clicks.Add(new Click { ShortLinkId = link.Id, At = now });
    await db.SaveChangesAsync();
    // A temporary redirect lets the server check expiry again on the next request.
    response.Headers.CacheControl = "no-store";
    return Results.Redirect(link.Url);
}

