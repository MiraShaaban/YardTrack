using Microsoft.EntityFrameworkCore;
using YardTrack.Domain.Customers;
using YardTrack.Domain.Inspections;
using YardTrack.Domain.Vehicles;
using YardTrack.Domain.Voyages;
using YardTrack.Domain.Yard;

namespace YardTrack.Infrastructure;

public class YardTrackDbContext : DbContext
{
    public YardTrackDbContext(DbContextOptions<YardTrackDbContext> options)
        : base(options)
    {
    }

    public DbSet<Customer> Customers => Set<Customer>();

    public DbSet<Voyage> Voyages => Set<Voyage>();

    public DbSet<Vehicle> Vehicles => Set<Vehicle>();

    public DbSet<YardSlot> YardSlots => Set<YardSlot>();

    public DbSet<SlotAssignment> SlotAssignments => Set<SlotAssignment>();

    public DbSet<Inspection> Inspections => Set<Inspection>();

    public DbSet<DamageLine> DamageLines => Set<DamageLine>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(YardTrackDbContext).Assembly);
    }
}
