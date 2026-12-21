using Microsoft.EntityFrameworkCore;
using SavingGoals.Api.Models;

namespace SavingGoals.Api.Data
{
    public class SavingGoalsDb(DbContextOptions<SavingGoalsDb> options) : DbContext(options)
    {
        public DbSet<SavingGoal> SavingGoals => Set<SavingGoal>();
    }
}
