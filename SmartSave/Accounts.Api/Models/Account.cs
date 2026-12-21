using Microsoft.EntityFrameworkCore;
namespace Accounts.Api.Models;

    public class Account
{
    public int Id { get; set; }
    public int UserId { get; set; }                     // "sub" from the token
    public string AccountNumber { get; set; } = "";     // e.g. SS48213907
    public string HolderName { get; set; } = "";
    [Precision(18, 2)] public decimal Balance { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public record AmountRequest(decimal Amount);
