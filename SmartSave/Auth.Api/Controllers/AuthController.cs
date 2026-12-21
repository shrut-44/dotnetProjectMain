// FILE: Controllers/AuthController.cs
// WHAT: POST /api/auth/register, POST /api/auth/login, GET /api/auth/users (Admin).
// WHY: Register and login need NO token (you don't have one yet).
// LINKS: TokenService.cs makes the token. Angular saves it (auth.service.ts).

using Auth.Api.Data;
using Auth.Api.Models;
using Auth.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Auth.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(AuthDb db, TokenService tokens) : ControllerBase
{
    private readonly PasswordHasher<User> hasher = new();

    // POST /api/auth/register -> a new CUSTOMER, logged in at once.
    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Name) || string.IsNullOrWhiteSpace(req.Email) || req.Password.Length < 6)
            return BadRequest("Name, email and a password of 6+ characters are required.");

        var email = req.Email.Trim().ToLower();
        // SQL: SELECT ... FROM Users WHERE Email = @email
        if (await db.Users.AnyAsync(u => u.Email == email))
            return Conflict("This email is already registered.");

        var user = new User { Name = req.Name.Trim(), Email = email, Role = "Customer" };
        user.PasswordHash = hasher.HashPassword(user, req.Password);   // save the HASH, never the password
        db.Users.Add(user);
        await db.SaveChangesAsync();                                    // SQL: INSERT INTO Users ...

        return Ok(ToResponse(user));
    }

    // POST /api/auth/login -> { token, userId, name, email, role }
    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest req)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == req.Email.Trim().ToLower());
        if (user is null || hasher.VerifyHashedPassword(user, user.PasswordHash, req.Password) == PasswordVerificationResult.Failed)
            return Unauthorized("Wrong email or password.");   // same message: don't tell which one was wrong

        return Ok(ToResponse(user));
    }

    // GET /api/auth/users -> Admin only: list of all users (no password hashes!).
    [HttpGet("users")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Users() =>
        Ok(await db.Users.OrderBy(u => u.Name)
            .Select(u => new { u.Id, u.Name, u.Email, u.Role, u.CreatedAt })
            .ToListAsync());

    private LoginResponse ToResponse(User u) => new(tokens.CreateToken(u), u.Id, u.Name, u.Email, u.Role);
}