using Microsoft.EntityFrameworkCore;
using Transactions.Api.Models;

namespace Transactions.Api.Data
{
    public class TransactionsDb(DbContextOptions<TransactionsDb> options) : DbContext(options)
    {
        public DbSet<Transaction> Transactions => Set<Transaction>();
    }
}
