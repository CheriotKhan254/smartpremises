using Microsoft.EntityFrameworkCore;
using SmartPremises.API.Models;

namespace SmartPremises.API.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options)
            : base(options)
        {
        }

        // Main detected devices table
        public DbSet<Device> Devices { get; set; }
        public DbSet<PresenceEvent> PresenceEvents { get; set; }

        // Movement / scan history table
        public DbSet<PremisesLog> PremisesLogs { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Device → PremisesLogs (1 to many relationship)
            modelBuilder.Entity<Device>()
                .HasMany(d => d.PremisesLogs)
                .WithOne(p => p.Device)
                .HasForeignKey(p => p.DeviceId)
                .OnDelete(DeleteBehavior.Cascade);

            // Index for fast lookup by DeviceHash (VERY important for scanning systems)
            modelBuilder.Entity<Device>()
                .HasIndex(d => d.DeviceHash)
                .IsUnique();
        }
    }
}