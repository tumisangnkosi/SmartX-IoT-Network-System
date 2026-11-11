using Microsoft.EntityFrameworkCore;
using SmartX.Shared.Models;

namespace SmartX.Api.Data;

public class SmartXDbContext : DbContext
{
    public SmartXDbContext(DbContextOptions<SmartXDbContext> options) : base(options) { }

    public DbSet<SensorDevice> SensorDevices => Set<SensorDevice>();
    public DbSet<DeploymentNode> DeploymentNodes => Set<DeploymentNode>();
    public DbSet<MediaAttachment> MediaAttachments => Set<MediaAttachment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // A sensor's MAC address must be unique across the mesh.
        modelBuilder.Entity<SensorDevice>()
            .HasIndex(s => s.MacAddress)
            .IsUnique();

        // DeploymentNode is self-referencing (ParentId -> Id) to model
        // the facility hierarchy tree walked by the recursive validator.
        modelBuilder.Entity<DeploymentNode>()
            .HasMany(n => n.Children)
            .WithOne()
            .HasForeignKey(n => n.ParentId)
            .OnDelete(DeleteBehavior.Restrict); // prevent cascading deletes wiping the tree

        modelBuilder.Entity<SensorDevice>()
            .HasMany(s => s.Attachments)
            .WithOne(a => a.SensorDevice)
            .HasForeignKey(a => a.SensorDeviceId)
            .OnDelete(DeleteBehavior.Cascade); // deleting a sensor removes its files' metadata too
    }
}