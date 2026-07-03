using Microsoft.EntityFrameworkCore;

namespace Buttons.Relay.Data;

public sealed class RelayDbContext : DbContext
{
    public RelayDbContext(DbContextOptions<RelayDbContext> options) : base(options)
    {
    }

    public DbSet<PairRecord> Pairs => Set<PairRecord>();
    public DbSet<MessageRecord> Messages => Set<MessageRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<PairRecord>(e =>
        {
            e.HasIndex(p => p.PairingCode);
            e.HasIndex(p => p.DeviceAToken).IsUnique();
            e.HasIndex(p => p.DeviceBToken).IsUnique();
        });

        modelBuilder.Entity<MessageRecord>(e =>
        {
            e.HasIndex(m => m.PairId);
        });
    }
}
