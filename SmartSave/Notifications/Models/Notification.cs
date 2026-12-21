namespace Notifications.Models;
public class Notification
{
    public int Id { get; set; }
    public int UserId { get; set; }                 // who gets it
    public string Message { get; set; } = "";
    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public record SendRequest(int UserId, string Message);