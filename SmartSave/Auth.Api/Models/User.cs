namespace Auth.Api.Models
{
    public class User
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public string Email { get; set; } = "";
        public string PasswordHash { get; set; } = "";
        public string Role { get; set; } = "Customer";      // "Customer" or "Admin"
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }

    public record RegisterRequest(string Name, string Email, string Password);
    public record LoginRequest(string Email, string Password);
    public record LoginResponse(string Token, int UserId, string Name, string Email, string Role);
}