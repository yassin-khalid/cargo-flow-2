using CargoFlow.Domain.Entities;
using CargoFlow.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CargoFlow.Configs.Entities;

public class ShipmentAssignmentConfiguration : IEntityTypeConfiguration<ShipmentAssignment>
{
    public void Configure(EntityTypeBuilder<ShipmentAssignment> builder)
    {
        builder.Property(a => a.CreatedAtUtc).IsRequired();

        builder
            .HasOne(a => a.Company)
            .WithMany(c => c.Assignments)
            .HasForeignKey(a => a.CompanyId)
            .OnDelete(DeleteBehavior.Cascade);

        builder
            .HasOne(a => a.Shipment)
            .WithMany(s => s.Assignments)
            .HasForeignKey(a => a.ShipmentId)
            .OnDelete(DeleteBehavior.NoAction);

        builder
            .HasOne(a => a.Offer)
            .WithMany(o => o.Assignments)
            .HasForeignKey(a => new
            {
                a.OfferId,
                a.ShipmentId,
                a.CompanyId,
            })
            .HasPrincipalKey(o => new
            {
                o.Id,
                o.ShipmentId,
                o.CompanyId,
            })
            .IsRequired()
            .OnDelete(DeleteBehavior.NoAction);

        builder
            .HasOne(a => a.AssignedByCustomer)
            .WithMany(c => c.Assignments)
            .HasForeignKey(a => a.AssignedByCustomerId)
            .IsRequired()
            .OnDelete(DeleteBehavior.NoAction);

        builder
            .HasIndex(a => a.ShipmentId)
            .IsUnique()
            .HasFilter(
                $"[Status] IN (N'{nameof(ShipmentAssignmentStatus.Accepted)}', "
                    + $"N'{nameof(ShipmentAssignmentStatus.Assigned)}', "
                    + $"N'{nameof(ShipmentAssignmentStatus.InProgress)}')"
            );

        builder.Property(a => a.Status).HasConversion<string>().HasMaxLength(25).IsRequired();
    }
}
