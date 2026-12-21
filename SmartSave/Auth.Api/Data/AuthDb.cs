using Auth.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Auth.Api.Data
{
    public class AuthDb(DbContextOptions<AuthDb> options) : DbContext(options)
    {
        public DbSet<User> Users => Set<User>();
    }
}
