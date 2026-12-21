using Accounts.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Accounts.Api.Data
{
    public class AccountsDb(DbContextOptions<AccountsDb> options) : DbContext(options)
    {
        public DbSet<Account> Accounts => Set<Account>();
    }
}
