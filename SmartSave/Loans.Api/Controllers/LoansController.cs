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
        if (loan.Status != "Pending") return BadRequest("Only a Pending loan can be approved.");

        // 1) money first
        var error = await transactions.MoveAsync(loan.UserId, "credit", loan.Amount, "LoanCredit", $"Loan #{loan.Id} ({loan.Purpose})");
        if (error is not null) return BadRequest(error);

        // 2) then the status
        loan.Status = "Approved";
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
}