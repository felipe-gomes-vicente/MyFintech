namespace MyFintech.Api.Domain.Entities;

public class PixRiskAnalysis
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid SourceAccountId { get; set; }
    public Guid DestinationAccountId { get; set; }
    public decimal Amount { get; set; }
    public string RiskLevel { get; set; } = string.Empty; // low, medium, high, unavailable
    public int RiskScore { get; set; } // 0 a 100
    public string Reason { get; set; } = string.Empty;
    public string ModelUsed { get; set; } = string.Empty;
    public bool UsedFallback { get; set; }
    public DateTime AnalyzedAt { get; set; } = DateTime.UtcNow;
}
