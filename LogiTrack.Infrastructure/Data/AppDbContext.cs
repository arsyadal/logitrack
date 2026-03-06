using LogiTrack.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace LogiTrack.Infrastructure.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Shipment> Shipments => Set<Shipment>();
    public DbSet<ShipmentItem> ShipmentItems => Set<ShipmentItem>();
    public DbSet<ShipmentDocument> ShipmentDocuments => Set<ShipmentDocument>();
    public DbSet<ShipmentStatusLog> ShipmentStatusLogs => Set<ShipmentStatusLog>();
    public DbSet<Part> Parts => Set<Part>();
    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<Buyer> Buyers => Set<Buyer>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Shipment
        modelBuilder.Entity<Shipment>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.ShipmentNumber).IsRequired().HasMaxLength(20);
            e.Property(x => x.Currency).HasMaxLength(10).HasDefaultValue("USD");
            e.Property(x => x.TotalWeight).HasColumnType("decimal(18,3)");
            e.Property(x => x.TotalValue).HasColumnType("decimal(18,2)");
            e.HasQueryFilter(x => !x.IsDeleted);

            e.HasOne(x => x.Supplier).WithMany(s => s.Shipments)
                .HasForeignKey(x => x.SupplierId).OnDelete(DeleteBehavior.SetNull);

            e.HasOne(x => x.Buyer).WithMany(b => b.Shipments)
                .HasForeignKey(x => x.BuyerId).OnDelete(DeleteBehavior.SetNull);
        });

        // ShipmentItem
        modelBuilder.Entity<ShipmentItem>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.UnitWeight).HasColumnType("decimal(18,3)");
            e.Property(x => x.UnitPrice).HasColumnType("decimal(18,2)");
            e.Ignore(x => x.TotalWeight);
            e.Ignore(x => x.TotalPrice);
            e.HasOne(x => x.Shipment).WithMany(s => s.Items)
                .HasForeignKey(x => x.ShipmentId).OnDelete(DeleteBehavior.Cascade);
        });

        // ShipmentDocument
        modelBuilder.Entity<ShipmentDocument>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasOne(x => x.Shipment).WithMany(s => s.Documents)
                .HasForeignKey(x => x.ShipmentId).OnDelete(DeleteBehavior.Cascade);
        });

        // ShipmentStatusLog
        modelBuilder.Entity<ShipmentStatusLog>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasOne(x => x.Shipment).WithMany(s => s.StatusLogs)
                .HasForeignKey(x => x.ShipmentId).OnDelete(DeleteBehavior.Cascade);
        });

        // Part
        modelBuilder.Entity<Part>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.UnitWeight).HasColumnType("decimal(18,3)");
            e.Property(x => x.StandardPrice).HasColumnType("decimal(18,2)");
            e.HasQueryFilter(x => !x.IsDeleted);
        });

        // Supplier
        modelBuilder.Entity<Supplier>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasQueryFilter(x => !x.IsDeleted);
        });

        // Buyer
        modelBuilder.Entity<Buyer>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasQueryFilter(x => !x.IsDeleted);
        });
    }
}
