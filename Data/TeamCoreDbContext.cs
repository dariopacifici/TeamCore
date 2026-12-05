using Microsoft.EntityFrameworkCore;
using TeamCore.Models;

namespace TeamCore.Data;

public class TeamCoreDbContext : DbContext
{
    public TeamCoreDbContext(DbContextOptions<TeamCoreDbContext> options) : base(options)
    {
    }

    public DbSet<Club> Clubs => Set<Club>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Athlete> Athletes => Set<Athlete>();
    public DbSet<Season> Seasons => Set<Season>();
    public DbSet<Section> Sections => Set<Section>();
    public DbSet<Team> Teams => Set<Team>();
    public DbSet<Enrollment> Enrollments => Set<Enrollment>();
    public DbSet<Charge> Charges => Set<Charge>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductVariant> ProductVariants => Set<ProductVariant>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<Venue> Venues => Set<Venue>();
    public DbSet<Event> Events => Set<Event>();
    public DbSet<Attendance> Attendances => Set<Attendance>();
    public DbSet<Post> Posts => Set<Post>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>()
            .HasIndex(u => u.Email)
            .IsUnique();

        modelBuilder.Entity<Athlete>()
            .HasOne(a => a.Account)
            .WithMany(u => u.Athletes)
            .HasForeignKey(a => a.AccountId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Team>()
            .HasOne(t => t.Coach)
            .WithMany(u => u.CoachedTeams)
            .HasForeignKey(t => t.CoachId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<Team>()
            .HasIndex(t => new { t.Name, t.SeasonId })
            .IsUnique();

        modelBuilder.Entity<Enrollment>()
            .HasIndex(e => new { e.AthleteId, e.TeamId })
            .IsUnique();

        modelBuilder.Entity<ProductVariant>()
            .HasIndex(pv => new { pv.ProductId, pv.Size })
            .IsUnique();

        modelBuilder.Entity<Attendance>()
            .HasIndex(a => new { a.EventId, a.AthleteId })
            .IsUnique();

        modelBuilder.Entity<Charge>()
            .HasOne(c => c.Order)
            .WithOne(o => o.Charge)
            .HasForeignKey<Charge>(c => c.OrderId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<Charge>()
            .HasOne(c => c.ValidatedBy)
            .WithMany()
            .HasForeignKey(c => c.ValidatedById)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<Event>()
            .HasOne(e => e.CreatedBy)
            .WithMany()
            .HasForeignKey(e => e.CreatedById)
            .OnDelete(DeleteBehavior.SetNull);
    }
}

