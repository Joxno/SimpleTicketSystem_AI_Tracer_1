using Microsoft.EntityFrameworkCore;
using SimpleTicketSystem.Api.Models;

namespace SimpleTicketSystem.Api.Data;

public class AppDbContext : DbContext
{
    public DbSet<Ticket> Tickets => Set<Ticket>();

    public DbSet<Step> Steps => Set<Step>();

    public DbSet<TicketDependency> TicketDependencies => Set<TicketDependency>();
    public AppDbContext(DbContextOptions<AppDbContext> Options)
        : base(Options)
    {
    }

    public override int SaveChanges()
    {
        _UpdateAuditTimestamps();
        return base.SaveChanges();
    }

    public override Task<int> SaveChangesAsync(CancellationToken CancelToken = default)
    {
        _UpdateAuditTimestamps();
        return base.SaveChangesAsync(CancelToken);
    }

    protected override void OnModelCreating(ModelBuilder ModelBuilder)
    {
        ModelBuilder.Entity<Step>()
            .HasDiscriminator<string>(S => S.StepType!)
            .HasValue<ImplementationStep>("Implementation")
            .HasValue<ValidationStep>("Validation");

        ModelBuilder.Entity<Ticket>()
            .Property(T => T.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP");

        ModelBuilder.Entity<Ticket>()
            .HasMany(T => T.Steps)
            .WithOne()
            .HasForeignKey(S => S.TicketId)
            .OnDelete(DeleteBehavior.Cascade);

        ModelBuilder.Entity<TicketDependency>()
            .HasKey(D => new { D.SourceTicketId, D.TargetTicketId });

        ModelBuilder.Entity<TicketDependency>()
            .HasOne(D => D.SourceTicket)
            .WithMany(T => T.Dependencies)
            .HasForeignKey(D => D.SourceTicketId);

        ModelBuilder.Entity<TicketDependency>()
            .HasOne(D => D.TargetTicket)
            .WithMany()
            .HasForeignKey(D => D.TargetTicketId);

        ModelBuilder.Entity<Step>()
            .HasIndex(S => S.TicketId)
            .HasDatabaseName("IX_Steps_TicketId");

        ModelBuilder.Entity<Ticket>()
            .HasIndex(T => T.Status)
            .HasDatabaseName("IX_Tickets_Status");

        ModelBuilder.Entity<TicketDependency>()
            .HasIndex(D => D.TargetTicketId)
            .HasDatabaseName("IX_TicketDependencies_Target");
    }

    private void _UpdateAuditTimestamps()
    {
        var t_Now = DateTimeOffset.UtcNow;
        var t_Entries = ChangeTracker.Entries<Ticket>()
            .Where(E => E.State == EntityState.Added || E.State == EntityState.Modified);

        foreach (var t_Entry in t_Entries)
        {
            t_Entry.Entity.UpdatedAt = t_Now;

            if (t_Entry.State == EntityState.Added)
            {
                t_Entry.Entity.CreatedAt = t_Now;
            }
        }
    }
}
