using Accounts.Api.Data;
using Accounts.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Shared;
using System.Drawing.Printing;

namespace Accounts.Api.Controllers
{
    [ApiController]
    [Route("api/accounts")]
    [Authorize]
    public class AccountController(
        AccountsDb db,
        ILogger<AccountController> logger) : ControllerBase
    {
        [HttpPost("open")]
        [Authorize(Roles = "Customer")]
        public async Task<IActionResult> Open()
        {
            var id = User.UserId();
            if(await db.Accounts.AnyAsync(a => a.UserId == id))
            {
                return BadRequest("Account already exists");
            }
            var acc = new Account
            {
                UserId = id,
                HolderName = User.Identity!.Name!,
                AccountNumber = "SS" + Random.Shared.Next(10000000, 99999999)
            };
            db.Accounts.Add(acc);
            await db.SaveChangesAsync();
            return Ok(acc);
        }
        [HttpGet("{id:int}")]
        [Authorize(Roles = "Customer")]

        public async Task<ActionResult<Account>> Get(int id)
        {
            var userId = User.UserId();
            var acc = await db.Accounts.FirstOrDefaultAsync(a => a.Id == id && a.UserId == userId);
            return acc is null ? NotFound("No Account Found") : Ok(acc);
        }

        [HttpGet]
        [Authorize(Roles ="Admin")]

        public async Task<ActionResult<List<Account>>> GetAll(int? id, string? accountNo, int page=1, int pageSize=10)
        {
            page = Math.Max(page, 1);   
            pageSize = Math.Clamp(pageSize, 1, 100);
            var query = db.Accounts.AsNoTracking().AsQueryable();
            if(id is not null)
            {
                query = query.Where(a => a.Id == id);
            }
            if (!string.IsNullOrWhiteSpace(accountNo))
            {
                query = query.Where(a => a.AccountNumber == accountNo);
            }
            var accounts = await query.OrderByDescending(a => a.Balance).Skip((page - 1) * pageSize)
        .Take(pageSize).ToListAsync();
            return Ok(accounts);
        }
        // ---------- Service only (other microservices) ----------

        // GET /api/accounts/by-user/5
        [HttpGet("by-user/{userId:int}")]
        [Authorize(Roles = "Service")]
        public async Task<IActionResult> ByUser(int userId)
        {
            var account = await db.Accounts.FirstOrDefaultAsync(a => a.UserId == userId);
            return account is null ? NotFound("This customer has no account yet.") : Ok(account);
        }

        // GET /api/accounts/by-number/SS48213907 (transfer: "does this account exist?")
        [HttpGet("by-number/{number}")]
        [Authorize(Roles = "Service")]
        public async Task<IActionResult> ByNumber(string number)
        {
            var account = await db.Accounts.FirstOrDefaultAsync(a => a.AccountNumber == number);
            return account is null ? NotFound("No account with this number.") : Ok(account);
        }

        // POST /api/accounts/SS48213907/credit { amount } -> money IN
        [HttpPost("{number}/credit")]
        [Authorize(Roles = "Service")]
        public Task<IActionResult> Credit(string number, AmountRequest req) => Change(number, req.Amount);

        // POST /api/accounts/SS48213907/debit { amount } -> money OUT (needs enough balance)
        [HttpPost("{number}/debit")]
        [Authorize(Roles = "Service")]
        public Task<IActionResult> Debit(string number, AmountRequest req) => Change(number, -req.Amount);

        // One place that changes a balance. change > 0 = credit, change < 0 = debit.
        private async Task<IActionResult> Change(string number, decimal change)
        {
            if (change == 0) return BadRequest("Amount must be more than 0.");

            var account = await db.Accounts.FirstOrDefaultAsync(a => a.AccountNumber == number);
            if (account is null) return NotFound("No account with this number.");
            if (account.Balance + change < 0) return BadRequest("Not enough balance.");

            account.Balance += change;
            await db.SaveChangesAsync();                      // SQL: UPDATE Accounts SET Balance = @p WHERE Id = @id
            return Ok(account);
        }

                // GET /api/accounts/my
        [HttpGet("my")]
        [Authorize(Roles = "Customer")]
        public async Task<ActionResult<Account>> My()
        {
            var userId = User.UserId();
            var acc = await db.Accounts.FirstOrDefaultAsync(a => a.UserId == userId);
            return acc is null ? NotFound("No Account Found") : Ok(acc);
        }
    }
}
