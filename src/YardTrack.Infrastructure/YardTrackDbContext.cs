using Microsoft.EntityFrameworkCore;
using YardTrack.Domain.Customers;
using YardTrack.Domain.Vehicles;
using YardTrack.Domain.Voyages;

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

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(YardTrackDbContext).Assembly);
    }
}
