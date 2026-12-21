using Microsoft.EntityFrameworkCore;
namespace SavingGoals.Api.Models;
public class SavingGoal
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string Name { get; set; } = "";              // "New Laptop"
    public string Icon { get; set; } = "🎯";
    [Precision(18, 2)] public decimal TargetAmount { get; set; }
    [Precision(18, 2)] public decimal SavedAmount { get; set; }
    [Precision(18, 2)] public decimal AutoSaveAmount { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public bool IsCompleted => SavedAmount >= TargetAmount;   // not a column
}

public record CreateGoalRequest(string Name, string? Icon, decimal TargetAmount, decimal AutoSaveAmount);
public record AddMoneyRequest(decimal Amount);
