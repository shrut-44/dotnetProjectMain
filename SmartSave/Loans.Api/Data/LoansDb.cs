using Loans.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Loans.Api.Data
{
    public class LoansDb(DbContextOptions<LoansDb> options) : DbContext(options)
    {
        public DbSet<Loan> Loans => Set<Loan>();
    }
}
