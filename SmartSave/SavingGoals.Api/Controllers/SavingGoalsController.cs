// FILE: Controllers/GoalsController.cs
// WHAT: GET my goals, create a goal, add money, run auto-save, close a goal.
// WHY: Money first, then the goal: we only change SavedAmount AFTER
//       Transactions.Api says the money really left the account.
// LINKS: Clients/TransactionsClient.cs

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SavingGoals.Api.Models;
using SavingGoals.Api.Clients;
using SavingGoals.Api.Data;
using Shared;

namespace SavingsGoals.Api.Controllers;

[ApiController]
[Route("api/goals")]
[Authorize(Roles = "Customer")]                  // goals are only for customers
public class SavingGoalsController(SavingGoalsDb db, TransactionsClient transactions) : ControllerBase
{
    // GET /api/goals/my
    [HttpGet("my")]
    public async Task<IActionResult> My() =>
        Ok(await db.SavingGoals.Where(g => g.UserId == User.UserId())
            .OrderBy(g => g.Id).ToListAsync());

    // POST /api/goals { name, icon, targetAmount, autoSaveAmount }
    [HttpPost]
    public async Task<IActionResult> Create(CreateGoalRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Name) || req.TargetAmount <= 0 || req.AutoSaveAmount < 0)
            return BadRequest("Name and a target above 0 are required.");

        var goal = new SavingGoal
        {
            UserId = User.UserId(),
            Name = req.Name.Trim(),
            Icon = string.IsNullOrWhiteSpace(req.Icon) ? "🎯" : req.Icon,
            TargetAmount = req.TargetAmount,
            AutoSaveAmount = req.AutoSaveAmount
        };
        db.SavingGoals.Add(goal);
        await db.SaveChangesAsync();
        return Ok(goal);
    }

    // POST /api/goals/3/add { amount } -> move money from my account into the goal.
    [HttpPost("{id:int}/add")]
    public async Task<IActionResult> Add(int id, AddMoneyRequest req)
    {
        var goal = await FindMine(id);
        if (goal is null) return NotFound("Goal not found.");

        var error = await Save(goal, req.Amount);
        return error is null ? Ok(goal) : BadRequest(error);
    }

    // POST /api/goals/auto-save -> every open goal gets its AutoSaveAmount (like salary day).
    [HttpPost("auto-save")]
    public async Task<IActionResult> AutoSave()
    {
        var goals = await db.SavingGoals.Where(g => g.UserId == User.UserId() && g.AutoSaveAmount > 0).ToListAsync();
        var results = new List<string>();

        foreach (var goal in goals.Where(g => !g.IsCompleted))
        {
            var error = await Save(goal, goal.AutoSaveAmount);
            results.Add(error is null ? $"{goal.Name}: saved ✔" : $"{goal.Name}: {error}");
        }
        return Ok(results.Count == 0 ? ["No goal needs auto-save."] : results);
    }

    // DELETE /api/goals/3 -> close the goal: saved money goes BACK to my account.
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Close(int id)
    {
        var goal = await FindMine(id);
        if (goal is null) return NotFound("Goal not found.");

        if (goal.SavedAmount > 0)
        {
            var error = await transactions.MoveAsync(goal.UserId, "credit", goal.SavedAmount, "GoalReturn", $"Goal closed: {goal.Name}");
            if (error is not null) return BadRequest(error);
        }
        db.SavingGoals.Remove(goal);
        await db.SaveChangesAsync();                    // SQL: DELETE FROM SavingsGoals WHERE Id = @id
        return NoContent();
    }

    // ---------- helpers ----------

    private Task<SavingGoal?> FindMine(int id) =>
        db.SavingGoals.FirstOrDefaultAsync(g => g.Id == id && g.UserId == User.UserId());        // only MY goal

    // Money first (Transactions.Api), then the goal. Never save more than the target.
    private async Task<string?> Save(SavingGoal goal, decimal amount)
    {
        if (amount <= 0) return "Amount must be more than 0.";
        if (goal.IsCompleted) return "Goal already completed.";

        amount = Math.Min(amount, goal.TargetAmount - goal.SavedAmount);
        var error = await transactions.MoveAsync(goal.UserId, "debit", amount, "GoalSave", $"Saved for {goal.Name}");
        if (error is not null) return error;

        goal.SavedAmount += amount;
        await db.SaveChangesAsync();                          // SQL: UPDATE SavingsGoals SET SavedAmount = ...
        return null;
    }
}
