using CargoFlow.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CargoFlow.Configs.Entities;

public class CompanyConfiguration : IEntityTypeConfiguration<Company>
{
    public void Configure(EntityTypeBuilder<Company> builder)
    {
        builder.Property(c => c.Name).HasMaxLength(40).IsRequired();
        builder.HasIndex(c => c.Name).IsUnique().HasFilter("[Company_Name] IS NOT NULL");
        builder.HasIndex(c => c.TaxID).IsUnique();
        builder.HasIndex(c => c.UserId).IsUnique();
    }
}
