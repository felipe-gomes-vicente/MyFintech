using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyFintech.Api.Application.DTOs;
using MyFintech.Api.Application.Interfaces;
using MyFintech.Api.Domain.Entities;
using MyFintech.Api.Infrastructure.Data;

namespace MyFintech.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AiController : ControllerBase
{
    private readonly AppDbContext _dbContext;
    private readonly IPixRiskAiService _riskAiService;
    private readonly IConfiguration _configuration;

    public AiController(
        AppDbContext dbContext,
        IPixRiskAiService riskAiService,
        IConfiguration configuration)
    {
        _dbContext = dbContext;
        _riskAiService = riskAiService;
        _configuration = configuration;
    }

    [HttpPost("analyze-pix")]
    public async Task<ActionResult<PixRiskAnalysisResponse>> AnalyzePix(
        [FromBody] PixRiskAnalysisRequest request,
        CancellationToken cancellationToken)
    {
        if (request.Amount <= 0)
            return BadRequest(new { error = "O valor do Pix deve ser maior que zero." });

        var sourceAccount = await _dbContext.Accounts
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == request.SourceAccountId, cancellationToken);

        if (sourceAccount is null)
            return NotFound(new { error = "Conta de origem não encontrada." });

        var outgoing = await _dbContext.Transactions
            .AsNoTracking()
            .Where(t => t.SourceAccountId == request.SourceAccountId)
            .OrderByDescending(t => t.TransactionDate)
            .Take(50)
            .ToListAsync(cancellationToken);

        var last24h = DateTime.UtcNow.AddHours(-24);
        var context = new AccountRiskContext(
            CurrentBalance: sourceAccount.Balance,
            AverageOutgoingAmount: outgoing.Count > 0 ? Math.Round(outgoing.Average(t => t.Amount), 2) : 0m,
            MaxOutgoingAmount: outgoing.Count > 0 ? outgoing.Max(t => t.Amount) : 0m,
            TransactionsLast24Hours: outgoing.Count(t => t.TransactionDate >= last24h),
            IsKnownDestination: outgoing.Any(t => t.DestinationAccountId == request.DestinationAccountId)
        );

        var result = await _riskAiService.AnalyzeAsync(request, context, cancellationToken);

        _dbContext.PixRiskAnalyses.Add(new PixRiskAnalysis
        {
            SourceAccountId = request.SourceAccountId,
            DestinationAccountId = request.DestinationAccountId,
            Amount = request.Amount,
            RiskLevel = result.RiskLevel,
            RiskScore = result.RiskScore,
            Reason = result.Reason,
            ModelUsed = _configuration["GEMINI_MODEL"] ?? "gemini-2.5-flash",
            UsedFallback = result.UsedFallback,
            AnalyzedAt = result.AnalyzedAt
        });

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(result);
    }
}
