using MyFintech.Api.Application.DTOs;

namespace MyFintech.Api.Application.Interfaces;

public interface IPixRiskAiService
{
    Task<PixRiskAnalysisResponse> AnalyzeAsync(
        PixRiskAnalysisRequest request,
        AccountRiskContext context,
        CancellationToken cancellationToken = default);
}
