// FILE: Controllers/LoansController.cs
// WHAT: Customer: apply for a loan, see my loans.   Admin: see all, approve, reject.
// WHY: Approve = 1) credit the money (Transactions.Api) 2) THEN set status "Approved".
//       If step 1 fails, the loan stays Pending, so the Admin can try again.

using Loans.Api.Clients;
using Loans.Api.Data;
using Loans.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Shared;
using SmartSave.Shared;

namespace Loans.Api.Controllers;

[ApiController]
[Route("api/loans")]
[Authorize]
public class LoansController(LoansDb db, TransactionsClient transactions, NotificationsClient alerts) : ControllerBase
{
    // ---------- Customer ----------

    // POST /api/loans { amount, months, purpose }
    [HttpPost]
    [Authorize(Roles = "Customer")]
    public async Task<IActionResult> Apply(ApplyLoanRequest req)
    {
        if (req.Amount < 1000 || req.Amount > 500000) return BadRequest("Amount must be ₹1,000 to ₹5,00,000.");
        if (req.Months < 3 || req.Months > 60) return BadRequest("Months must be 3 to 60.");

        var loan = new Loan
        {
            UserId = User.UserId(),
            CustomerName = User.Identity!.Name!,
            Amount = req.Amount,
            Months = req.Months,
            Purpose = req.Purpose,
            Emi = Loan.CalcEmi(req.Amount, req.Months)          // worked out on the SERVER, not trusted from the browser
        };
        db.Loans.Add(loan);
        await db.SaveChangesAsync();
        return Ok(loan);
    }

    // GET /api/loans/my
    [HttpGet("my")]
    [Authorize(Roles = "Customer")]
    public async Task<IActionResult> My() =>
        Ok(await db.Loans.Where(l => l.UserId == User.UserId()).OrderByDescending(l => l.Id).ToListAsync());

    // ---------- Admin ----------

    // GET /api/loans?status=Pending
    [HttpGet]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> All(string? status)
    {
        var query = db.Loans.AsQueryable();
        if (!string.IsNullOrEmpty(status)) query = query.Where(l => l.Status == status);   // SQL: WHERE Status = @status
        return Ok(await query.OrderByDescending(l => l.Id).ToListAsync());
    }

    // POST /api/loans/4/approve
    [HttpPost("{id:int}/approve")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Approve(int id)
    {
        var loan = await db.Loans.FindAsync(id);
        if (loan is null) return NotFound("Loan not found.");

        var claimed = await db.Loans
            .Where(l => l.Id == id && l.Status == "Pending")
            .ExecuteUpdateAsync(s => s.SetProperty(l => l.Status, "Approving"));
        if (claimed == 0) return BadRequest("Only a Pending loan can be approved.");

        var error = await transactions.MoveAsync(loan.UserId, "credit", loan.Amount, "LoanCredit", $"Loan #{loan.Id} ({loan.Purpose})");
        if (error is not null)
        {
            await db.Loans.Where(l => l.Id == id)
                .ExecuteUpdateAsync(s => s.SetProperty(l => l.Status, "Pending"));
            return BadRequest(error);
        }

        loan.Status = "Approved";
        loan.ApprovedAt = DateTime.UtcNow;
        loan.Installments = Enumerable.Range(1, loan.Months)
            .Select(n => new LoadInstallments
            {
                MonthNumber = n,
                Amount = loan.Emi,
                DueDate = DateTime.UtcNow.AddMonths(n)
            }).ToList();
        await db.SaveChangesAsync();
        await alerts.SendAsync(loan.UserId, $"🎉 Loan #{loan.Id} approved! EMI ₹{loan.Emi:N2} for {loan.Months} months.");
        return Ok(loan);
    }

    // POST /api/loans/4/reject
    [HttpPost("{id:int}/reject")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Reject(int id)
    {
        var loan = await db.Loans.FindAsync(id);
        if (loan is null) return NotFound("Loan not found.");
        if (loan.Status != "Pending") return BadRequest("Only a Pending loan can be rejected.");

        loan.Status = "Rejected";
        await db.SaveChangesAsync();
        await alerts.SendAsync(loan.UserId, $"Loan #{loan.Id} for ₹{loan.Amount:N2} was rejected.");
        return Ok(loan);
    }

    [HttpPost("{id:int}/payoff")]
    [Authorize(Roles = "Customer")]

    public async Task<IActionResult> PayOff(int id)
    {
        var userId = User.UserId();
        var loan = await db.Loans.Include(l => l.Installments)
            .FirstOrDefaultAsync(l => l.Id == id && l.UserId == userId);
        if (loan is null) return NotFound("Loan not found.");

        var unpaid = loan.Installments.Where(i => i.PaidAt == null).ToList();
        if (unpaid.Count == 0) return BadRequest("Nothing left to pay.");
        var now = DateTime.UtcNow;
        var principalPerMonth = loan.Amount / loan.Months;
        var due = Math.Round(
            unpaid.Sum(i => i.DueDate <= now ? i.Amount : principalPerMonth), 2);

        // Lock the loan so two requests can't both charge it
        var locked = await db.Loans
            .Where(l => l.Id == id && l.Status == "Approved")
            .ExecuteUpdateAsync(s => s.SetProperty(l => l.Status, "Closing"));
        if (locked == 0) return BadRequest("Only an Approved loan can be paid off.");

        var error = await transactions.MoveAsync(userId, "debit", due, "LoanRepayment", $"Loan #{id} payoff");
        if (error is not null)
        {
            await db.Loans.Where(l => l.Id == id)
                .ExecuteUpdateAsync(s => s.SetProperty(l => l.Status, "Approved"));
            return BadRequest(error);
        }

        foreach (var i in unpaid) i.PaidAt = DateTime.UtcNow;
        loan.Status = "Closed";
        await db.SaveChangesAsync();
        await alerts.SendAsync(userId, $"Loan #{id} is fully paid.");
        return Ok(new { loan.Id, loan.Status, paid = due });
    }
}