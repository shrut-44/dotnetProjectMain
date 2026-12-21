// FILE: Controllers/TransactionsController.cs
// WHAT: Customer: deposit, withdraw, transfer, my history.   Admin: all transactions.
//       Service: POST /api/transactions/system (used by SavingsGoals.Api and Loans.Api).
// WHY: All money moves use ONE method, Move(): change balance -> save row -> send alert.
// LINKS: Clients/AccountsClient.cs (balance), Clients/NotificationsClient.cs (alerts).

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Shared;
using SmartSave.Shared;
using Transactions.Api.Clients;
using Transactions.Api.Data;
using Transactions.Api.Models;

namespace Transactions.Api.Controllers;

[ApiController]
[Route("api/transactions")]
[Authorize]
public class TransactionsController(TransactionsDb db, AccountsClient accounts, NotificationsClient alerts) : ControllerBase
{
    // GET /api/transactions/my -> my passbook, newest first.
    [HttpGet("my")]
    [Authorize(Roles = "Customer")]
    public async Task<IActionResult> My() =>
        Ok(await db.Transactions.Where(t => t.UserId == User.UserId())   // SQL: WHERE UserId = @me
            .OrderByDescending(t => t.Id).ToListAsync());

    // GET /api/transactions -> Admin: the last 100 transactions of the bank.
    [HttpGet]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> All() =>
        Ok(await db.Transactions.OrderByDescending(t => t.Id).Take(100).ToListAsync());

    // POST /api/transactions/deposit { amount, note }
    [HttpPost("deposit")]
    [Authorize(Roles = "Customer")]
    public Task<IActionResult> Deposit(MoneyRequest req) =>
        Result(Move(User.UserId(), "credit", req.Amount, "Deposit", req.Note ?? "Cash deposit"));

    // POST /api/transactions/withdraw { amount, note }
    [HttpPost("withdraw")]
    [Authorize(Roles = "Customer")]
    public Task<IActionResult> Withdraw(MoneyRequest req) =>
        Result(Move(User.UserId(), "debit", req.Amount, "Withdraw", req.Note ?? "Cash withdraw"));

    // POST /api/transactions/transfer { toAccountNumber, amount, note }
    // Two steps: 1) money OUT of my account 2) money IN to the other account.
    // If step 2 fails, we give the money back (a "compensation" step, like a mini saga).
    [HttpPost("transfer")]
    [Authorize(Roles = "Customer")]
    public async Task<IActionResult> Transfer(TransferRequest req)
    {
        var me = User.UserId();
        var to = await accounts.GetByNumberAsync(req.ToAccountNumber.Trim().ToUpper());
        if (to is null) return NotFound("No account with this number.");
        if (to.UserId == me) return BadRequest("You cannot send money to your own account.");

        var note = string.IsNullOrWhiteSpace(req.Note) ? "Transfer" : req.Note;

        // 1) money OUT
        var (outTxn, error) = await Move(me, "debit", req.Amount, "TransferOut", $"{note} -> {to.HolderName} ({to.AccountNumber})");
        if (error is not null) return BadRequest(error);

        // 2) money IN
        var (_, error2) = await Move(to.UserId, "credit", req.Amount, "TransferIn", $"{note} <- {User.Identity!.Name} ({outTxn!.AccountNumber})");
        if (error2 is not null)
        {
            await Move(me, "credit", req.Amount, "Refund", "Transfer failed, money returned");      // undo step 1
            return StatusCode(503, "Transfer failed. Your money was returned.");
        }
        return Ok(outTxn);
    }

    // POST /api/transactions/system -> only for other services (role "Service").
    [HttpPost("system")]
    [Authorize(Roles = "Service")]
    public Task<IActionResult> SystemMove(SystemMoveRequest req) =>
        Result(Move(req.UserId, req.Direction, req.Amount, req.Type, req.Note));

    // ---------- the ONE money-move method ----------
    // 1) find the account 2) Accounts.Api changes the balance 3) save the row 4) send an alert
    private async Task<(Transaction? txn, string? error)> Move(int userId, string direction, decimal amount, string type, string note)
    {
        if (amount <= 0) return (null, "Amount must be more than 0.");
        if (direction != "credit" && direction != "debit") return (null, "Direction must be credit or debit.");

        var account = await accounts.GetByUserAsync(userId);
        if (account is null) return (null, "Open an account first.");

        var (after, error) = await accounts.MoveAsync(account.AccountNumber, direction, amount);
        if (error is not null) return (null, error);

        var txn = new Transaction
        {
            UserId = userId,
            AccountNumber = account.AccountNumber,
            Type = type,
            Amount = direction == "credit" ? amount : -amount,
            BalanceAfter = after!.Balance,
            Note = note
        };
        db.Transactions.Add(txn);
        await db.SaveChangesAsync();                     // SQL: INSERT INTO Transactions ...

        var word = direction == "credit" ? "credited to" : "debited from";
        await alerts.SendAsync(userId, $"₹{amount:N2} {word} {account.AccountNumber} ({type}). Balance: ₹{after.Balance:N2}");
        return (txn, null);
    }

    // Turns (txn, error) into 200 OK or 400 Bad Request.
    private async Task<IActionResult> Result(Task<(Transaction? txn, string? error)> work)
    {
        var (txn, error) = await work;
        return error is null ? Ok(txn) : BadRequest(error);
    }
}
