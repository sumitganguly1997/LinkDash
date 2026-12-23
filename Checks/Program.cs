using System.Net.Http.Json;
using System.Text.Json;

// Do not follow redirects. We want to inspect the 302 without visiting another site.
using var client = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false });
client.BaseAddress = new Uri("http://127.0.0.1:5118");
var code = Guid.NewGuid().ToString("N")[..10];
var link = new { url = "https://example.com/", alias = code };

void Expect(HttpResponseMessage response, int expected)
{
    if ((int)response.StatusCode != expected)
        throw new Exception($"Expected {expected}, received {response.StatusCode}.");
    Console.WriteLine($"PASS {response.RequestMessage.Method} {response.RequestMessage.RequestUri.AbsolutePath} -> {expected}");
}

Expect(await client.GetAsync("/api/links"), 401);
var password = Environment.GetEnvironmentVariable("LINKDASH_PASSWORD");
if (password == null)
{
    Console.Write("Enter the temporary local password (visible while typing): ");
    password = Console.ReadLine();
}
var login = await client.PostAsJsonAsync("/login", new { password });
Expect(login, 200);
var session = await login.Content.ReadFromJsonAsync<JsonElement>();
client.DefaultRequestHeaders.Authorization = new("Bearer", session.GetProperty("token").GetString());

Expect(await client.PostAsJsonAsync("/api/links", new { url = "invalid" }), 400);
Expect(await client.PostAsJsonAsync("/api/links", link), 201);
Expect(await client.PostAsJsonAsync("/api/links", link), 409);
var redirect = await client.GetAsync("/r/" + code);
Expect(redirect, 302);
if (redirect.Headers.Location?.AbsoluteUri != link.url) throw new Exception("Wrong destination");

// Confirm the redirect changed the data used by the dashboard.
var data = await client.GetFromJsonAsync<JsonElement>("/api/links");
var row = data.GetProperty("links").EnumerateArray().Single(x => x.GetProperty("code").GetString() == code);
if (row.GetProperty("clicks").GetInt32() != 1 || data.GetProperty("days").GetArrayLength() != 7)
    throw new Exception("Unexpected analytics");

var temporary = new { link.url, expires = DateTime.UtcNow.AddSeconds(2) };
var created = await client.PostAsJsonAsync("/api/links", temporary);
Expect(created, 201);
await Task.Delay(2300);
Expect(await client.GetAsync(created.Headers.Location), 410);
Expect(await client.GetAsync("/r/missing-" + code), 404);
Console.WriteLine("All checks passed.");
