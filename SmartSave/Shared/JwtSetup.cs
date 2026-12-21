namespace Shared;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

public static class JwtSetup
{
    public static IServiceCollection AddSmartSaveJwt(this IServiceCollection services, IConfiguration config)
    {
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(o =>
            {
                o.MapInboundClaims = false;              // keep short names: "sub", "name", "role"
                o.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidIssuer = config["Jwt:Issuer"],
                    ValidAudience = config["Jwt:Audience"],
                    IssuerSigningKey = Key(config),
                    NameClaimType = "name",
                    RoleClaimType = "role"               // what [Authorize(Roles = "...")] reads
                };
            });
        services.AddAuthorization();
        return services;
    }

    // The secret key that signs and verifies tokens.
    public static SymmetricSecurityKey Key(IConfiguration config) =>
        new(Encoding.UTF8.GetBytes(config["Jwt:Key"]!));

    // In a controller: User.UserId() -> the logged-in user's id (the "sub" claim).
    public static int UserId(this ClaimsPrincipal user) =>
        int.Parse(user.FindFirst("sub")!.Value);
}
