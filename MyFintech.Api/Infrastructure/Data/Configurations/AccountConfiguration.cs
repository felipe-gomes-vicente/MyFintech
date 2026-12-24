using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MyFintech.Api.Domain.Entities;

namespace MyFintech.Api.Infrastructure.Data.Configurations;

public class AccountConfiguration : IEntityTypeConfiguration<Account>
{
    public void Configure(EntityTypeBuilder<Account> builder)
    {
        builder.HasKey(a => a.Id);
        
        builder.Property(a => a.OwnerName)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(a => a.Balance)
            .HasPrecision(18, 2)
            .IsRequired();
            
        builder.Property(a => a.CreatedAt)
            .IsRequired();
    }
}
