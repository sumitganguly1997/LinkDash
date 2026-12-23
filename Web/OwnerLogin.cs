using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Cryptography;

public record Credentials(string Password);

public class OwnerLogin
{
    // Local demo only. Restarting the app rotates the signing key and invalidates API tokens.
    readonly SymmetricSecurityKey key = new(RandomNumberGenerator.GetBytes(32));
    readonly string password = Environment.GetEnvironmentVariable("LINKDASH_PASSWORD")
        ?? Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(8));

    public void Configure(IServiceCollection services)
    {
        if (string.IsNullOrWhiteSpace(password)) throw new Exception("Set a non-empty password.");
        if (Environment.GetEnvironmentVariable("LINKDASH_PASSWORD") == null)
            Console.WriteLine("Local dashboard password: " + password);
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidIssuer = "LinkDash", ValidAudience = "Dashboard", IssuerSigningKey = key,
                ValidateIssuerSigningKey = true, ValidateLifetime = true, ClockSkew = TimeSpan.Zero
            });
        // Browsers use an HTTP-only cookie. API clients use bearer tokens.
        services.AddAuthentication().AddCookie("Owner", options => {
            options.LoginPath = "/SignIn";
            options.ExpireTimeSpan = TimeSpan.FromHours(1);
            options.SlidingExpiration = false;
        });
        services.AddAuthorization();
    }

    public bool Matches(string candidate) => candidate == password;

    public IResult SignIn(Credentials input)
    {
        if (!Matches(input.Password)) return Results.Unauthorized();
        // The API client receives a signed one-hour token, never the signing key.
        var token = new JwtSecurityToken("LinkDash", "Dashboard", expires: DateTime.UtcNow.AddHours(1),
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));
        return Results.Ok(new { token = new JwtSecurityTokenHandler().WriteToken(token) });
    }
}
