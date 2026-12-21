using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Shared;
using System.Security.Claims;

namespace SmartSave.Shared;

public static class ServiceToken
{
    public static string Create(IConfiguration config, string serviceName)
    {
        var descriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(
            [
                new Claim("sub", "0"),                 // 0 = not a person
                new Claim("name", serviceName),        // e.g. "Transactions.Api"
                new Claim("role", "Service")
            ]),
            Issuer = config["Jwt:Issuer"],
            Audience = config["Jwt:Audience"],
            Expires = DateTime.UtcNow.AddMinutes(1),   // short life: one call only
            SigningCredentials = new SigningCredentials(JwtSetup.Key(config), SecurityAlgorithms.HmacSha256)
        };
        return new JsonWebTokenHandler().CreateToken(descriptor);
    }
}
