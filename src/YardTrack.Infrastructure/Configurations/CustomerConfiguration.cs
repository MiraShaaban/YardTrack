using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using YardTrack.Domain.Customers;

namespace YardTrack.Infrastructure.Configurations;

internal sealed class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        // Customer has no Domain validation yet, so the database enforces the tariff ranges.
        builder.ToTable(t =>
        {
            t.HasCheckConstraint("CK_Customers_FreeDays", "[FreeDays] >= 0");
            t.HasCheckConstraint("CK_Customers_DailyRate", "[DailyRate] >= 0");
            t.HasCheckConstraint("CK_Customers_Currency", "[Currency] COLLATE Latin1_General_BIN LIKE '[A-Z][A-Z][A-Z]'");
        });

        builder.HasKey(c => c.Id);

        builder.Property(c => c.Name)
            .IsRequired()
            .HasMaxLength(200);

        // No HasDefaultValue on the tariff: EF would then treat FreeDays 0 / DailyRate 0
        // as "not set" and let the database default replace them.
        builder.Property(c => c.DailyRate)
            .HasPrecision(18, 2);

        builder.Property(c => c.Currency)
            .IsRequired()
            .HasMaxLength(3)
            .IsFixedLength()
            .IsUnicode(false);
    }
}
