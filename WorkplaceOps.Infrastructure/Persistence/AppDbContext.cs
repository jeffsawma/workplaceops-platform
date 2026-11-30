using Microsoft.EntityFrameworkCore;
using WorkplaceOps.Domain.Businesses;
using WorkplaceOps.Domain.Rules;
using WorkplaceOps.Domain.Events;

namespace WorkplaceOps.Infrastructure.Persistence;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    // DbSet for the Business, BusinessOperationalProfile and Rule entities
    public DbSet<Business> Businesses => Set<Business>(); // This property represents the collection of Business entities in the database
    public DbSet<BusinessOperationalProfile> BusinessOperationalProfiles => Set<BusinessOperationalProfile>();
    public DbSet<Rule> Rules => Set<Rule>();
    public DbSet<RuleCondition> RuleConditions => Set<RuleCondition>();
    public DbSet<BusinessEvent> BusinessEvents => Set<BusinessEvent>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Business>()
            .HasOne(business => business.OperationalProfile)
            .WithOne(profile => profile.Business)
            .HasForeignKey<BusinessOperationalProfile>(
                profile => profile.BusinessId);

        modelBuilder.Entity<Rule>()
            .HasMany(rule => rule.Conditions)
            .WithOne(condition => condition.Rule)
            .HasForeignKey(condition => condition.RuleId)
            .OnDelete(DeleteBehavior.Cascade); // Ensure that when a Rule is deleted, its associated RuleConditions are also deleted

        modelBuilder.Entity<BusinessEvent>()
            .HasOne(businessEvent => businessEvent.Business)
            .WithMany(business => business.BusinessEvents)
            .HasForeignKey(businessEvent => businessEvent.BusinessId)
            .OnDelete(DeleteBehavior.Restrict); // 	Prevents deletion of a business while associated events exist in the database.
    }
}
