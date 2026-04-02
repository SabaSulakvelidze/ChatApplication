using Microsoft.EntityFrameworkCore;

namespace ChatApplication.models
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<AppUser> Users => Set<AppUser>();
        public DbSet<ChatMessage> ChatMessages => Set<ChatMessage>();

        protected override void OnModelCreating(ModelBuilder b)
        {
            b.Entity<AppUser>().HasIndex(x => x.UserName).IsUnique();
            b.Entity<ChatMessage>().HasIndex(x => new { x.SenderId, x.ReceiverId, x.SentAtUtc });
            b.Entity<ChatMessage>().Property(x => x.Content).HasMaxLength(2000);
        }
    }
}
