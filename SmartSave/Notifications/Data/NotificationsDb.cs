using Microsoft.EntityFrameworkCore;
using Notifications.Models;

namespace Notifications.Data
{
    public class NotificationsDb(DbContextOptions<NotificationsDb> options) : DbContext(options)
    {
        public DbSet<Notification> Notifications => Set<Notification>();
    }
}
