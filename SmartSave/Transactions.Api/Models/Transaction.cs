using Microsoft.EntityFrameworkCore;
namespace Transactions.Api.Models;
    public class Transaction
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string AccountNumber { get; set; } = "";
    // Deposit, Withdraw, TransferIn, TransferOut, GoalSave, GoalReturn, LoanCredit, Refund
    public string Type { get; set; } = "";
    [Precision(18, 2)] public decimal Amount { get; set; }         // + money in, - money out
    [Precision(18, 2)] public decimal BalanceAfter { get; set; }
    public string Note { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public record MoneyRequest(decimal Amount, string? Note);
public record TransferRequest(string ToAccountNumber, decimal Amount, string? Note);
public record SystemMoveRequest(int UserId, string Direction, decimal Amount, string Type, string Note);