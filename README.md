# LinkDash | A full-stack C# URL shortener

Turn a long web address into a short link, then see how often people open it.

[Try the interactive preview](https://sumitganguly1997.github.io/LinkDash/) · Sample data and simulated clicks. Run the .NET app locally for real redirects and persistent analytics.

![Dashboard after a test click](Dashboard.png)

## Run in three steps

1. Install the .NET 10 SDK. Open a terminal in the extracted LinkDash folder containing LinkDash.slnx. Run `dotnet --version` to check the SDK.
2. Run `dotnet run --project Web -- --urls http://127.0.0.1:5118`. The first run needs internet to download NuGet packages. The app creates Web/links.db. No separate database server or Node installation is needed.
3. Open http://127.0.0.1:5118 and enter the temporary password printed in the terminal. Keep that terminal open. Ctrl+C stops the server.

Optional IDE route — open LinkDash.slnx in an IDE with .NET 10 support. Select Web/LinkDash as the startup project. Use the terminal command above for the fixed test port.

## Your first 60-second demo

- Enter https://example.com and use portfolio as the alias. Leave expiry empty. Click Shorten.
- Open /r/portfolio. The destination opens in a new tab. Return to the dashboard and click Refresh. Show the count and today's chart bar.
- Submit the same alias again. The existing link stays intact. Explain that the database also has a unique index as a safety net.
- For an expiry demo, use a new alias and enter a future UTC time. India is 5 hours 30 minutes ahead of UTC. After expiry, opening the link returns HTTP 410 without counting a click.

Local links only work on the machine running the app. A click means a valid redirect request, including repeat visits and bots. It does not prove that the destination finished loading.

## How to explain the project

“LinkDash is a full-stack C# app. Razor Pages renders the form and chart. When I submit a URL, the C# handler validates it and saves the short code and destination through Entity Framework Core. When a visitor opens the code, the server looks up the destination, checks expiry, records a click and returns an HTTP 302 redirect. The dashboard groups clicks by date. The REST API uses the same C# logic as the page.”

### Follow one request through the code

| Open this file inside Web | What to look for |
|---|---|
| Pages/Index.cshtml | HTML plus Razor expressions. The form posts to the same page. Each chart column is a styled HTML element. |
| Pages/Index.cshtml.cs | OnGetAsync loads data. OnPostAsync receives form values and redirects after success to prevent repeat submissions on refresh. |
| LinkService.cs | CreateLink validates the address and generates an alias when blank. Dashboard uses LINQ, C# query expressions that EF turns into SQL. |
| LinkDb.cs | Links stores one row per address and code. Clicks stores one row per visit. ShortLinkId connects each visit to its link. |
| Program.cs | Registers dependencies, routes and authentication. RedirectVisitor checks the code, writes a click and returns a temporary redirect. |
| OwnerLogin.cs and Pages/SignIn.cshtml.cs | A browser signs in with a cookie. An API client sends a signed JWT bearer token. Both authenticate the same single owner. |

The page calls LinkService directly. It does not make a network call to its own API. Only the Copy button uses JavaScript.

### Why these choices?

- A temporary 302 plus no-store keeps the app involved in later requests so it can check expiry and record clicks.
- A unique index protects against simultaneous attempts to create the same code. A collision returns 409. Try another alias or resubmit to generate a fresh random one.
- SQLite keeps setup simple. A shared deployment with many writers would need a fresh database and load review.
- Dependency injection means ASP.NET Core supplies LinkDb to handlers for each request, so handlers do not manage connections themselves.

## Easy changes to practise

1. Change the dashboard heading in Web/Pages/Index.cshtml. Restart and refresh.
2. Change the bar colour in the i rule in Web/wwwroot/site.css.
3. For a 14-day chart, change AddDays(-6) to AddDays(-13) and Range(0, 7) to Range(0, 14) in LinkService.cs. Update the page caption and the expected length in Checks/Program.cs. Check the width on phones.
4. To generate ten hexadecimal characters, change GetBytes(4) to GetBytes(5) in LinkService.cs. Each byte contributes two characters. Update the comment too. Existing links keep their codes.

## Test the REST API

Keep the server running on port 5118. In a second terminal in the same folder, run `dotnet run --project Checks`. Enter the local password when prompted. Input is visible. Two test links and a click are added to the local database. Each run uses fresh aliases.

| Request | Purpose |
|---|---|
| POST /login | Send {"password":"your temporary password"} to get a one-hour token. |
| POST /api/links | Send {"url":"https://example.com","alias":"demo"} with Authorization header Bearer followed by a space and the token. Optional expires accepts an ISO timestamp with offset. |
| GET /api/links | Use the same header to fetch links, counts and seven UTC days. |
| GET /r/demo | Public redirect. Unknown codes return 404 and expired ones return 410. |

Checks/Program.cs shows real C# HTTP requests. Read Expect first. It compares the actual response status with what the endpoint should return.

## Local demo limits

This is a single-owner portfolio app. Keep it on localhost. No public hosting, registration, abuse filtering or rate limiting is configured. The generated password and JWT signing key change at restart. Browser cookies can remain valid for up to one hour. Sign out on shared devices. An optional LINKDASH_PASSWORD environment variable sets a fixed local password. Never commit secrets or database files.

EnsureCreated makes new tables on the first run only. If you change the schema, stop the app and back up the database before starting with a new file, or introduce EF migrations to preserve data.

## Résumé wording

LinkDash — Full-stack C# URL shortener using ASP.NET Core Razor Pages, REST APIs, Entity Framework Core and SQLite. Features include custom aliases, expiry, cookie and JWT authentication, click analytics and automated C# integration checks.
