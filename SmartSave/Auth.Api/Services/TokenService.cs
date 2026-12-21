// FILE: Services/TokenService.cs
// WHAT: Makes the JWT token after a good login.
// WHY: The token says WHO you are (sub, name, email) and your ROLE.
//      Every other service checks it with the same secret key (Shared/JwtSetup.cs).

using Auth.Api.Models;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Shared;
using SmartSave.Shared;
using System.Security.Claims;

namespace Auth.Api.Services;

public class TokenService(IConfiguration config)
{
    public string CreateToken(User user)
    {
        var descriptor = new SecurityTokenDescriptor
        {
            // "Claims" = facts about the user, written inside the token.
            Subject = new ClaimsIdentity(
            [
                new Claim("sub", user.Id.ToString()),
                new Claim("name", user.Name),
                new Claim("email", user.Email),
                new Claim("role", user.Role)
            ]),
            Issuer = config["Jwt:Issuer"],              // who made it: "SmartSave.Auth"
            Audience = config["Jwt:Audience"],          // who it is for: "SmartSave"
            Expires = DateTime.UtcNow.AddHours(2),      // then the user must log in again
            // Signed with the secret key: change one letter and every service rejects it.
            SigningCredentials = new SigningCredentials(JwtSetup.Key(config), SecurityAlgorithms.HmacSha256)
        };
        return new JsonWebTokenHandler().CreateToken(descriptor);
    }
}