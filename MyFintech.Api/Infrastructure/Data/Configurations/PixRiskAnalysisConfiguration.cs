using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MyFintech.Api.Domain.Entities;

namespace MyFintech.Api.Infrastructure.Data.Configurations;

public class PixRiskAnalysisConfiguration : IEntityTypeConfiguration<PixRiskAnalysis>
{
    public void Configure(EntityTypeBuilder<PixRiskAnalysis> builder)
    {
        builder.ToTable("PixRiskAnalyses");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Amount).HasPrecision(18, 2).IsRequired();
        builder.Property(x => x.RiskLevel).HasMaxLength(20).IsRequired();
        builder.Property(x => x.Reason).HasMaxLength(500).IsRequired();
        builder.Property(x => x.ModelUsed).HasMaxLength(100).IsRequired();
        builder.Property(x => x.AnalyzedAt).IsRequired();

        builder.HasIndex(x => x.SourceAccountId);
    }
}
