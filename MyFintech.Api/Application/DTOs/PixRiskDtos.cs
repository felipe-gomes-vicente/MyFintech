namespace MyFintech.Api.Application.DTOs;

public record PixRiskAnalysisRequest(
    Guid SourceAccountId,
    Guid DestinationAccountId,
    decimal Amount
);

public record PixRiskAnalysisResponse(
    string RiskLevel,       // "low" | "medium" | "high" | "unavailable"
    int RiskScore,          // 0 - 100
    string Reason,          // Explicação curta e objetiva
    string SuggestedAction, // "proceed" | "review" | "block_recommended"
    bool UsedFallback,
    DateTime AnalyzedAt
);

public record AccountRiskContext(
    decimal CurrentBalance,
    decimal AverageOutgoingAmount,
    decimal MaxOutgoingAmount,
    int TransactionsLast24Hours,
    bool IsKnownDestination
);
