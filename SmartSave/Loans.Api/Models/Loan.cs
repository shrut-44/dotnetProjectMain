using Microsoft.EntityFrameworkCore;
namespace Loans.Api.Models;
public class Loan
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string CustomerName { get; set; } = "";
    [Precision(18, 2)] public decimal Amount { get; set; }
    public int Months { get; set; }
    public string Purpose { get; set; } = "";
    [Precision(18, 2)] public decimal Emi { get; set; }       // monthly payment
    public string Status { get; set; } = "Pending";// Pending, Approved, Rejected
    public DateTime? ApprovedAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public List<LoadInstallments> Installments { get; set; } = new();

    public const decimal YearlyRate = 0.10m;
 
    public static decimal CalcEmi(decimal amount, int months) =>
        Math.Round((amount + amount * YearlyRate * months / 12) / months, 2);
}

public record ApplyLoanRequest(decimal Amount, int Months, string Purpose);