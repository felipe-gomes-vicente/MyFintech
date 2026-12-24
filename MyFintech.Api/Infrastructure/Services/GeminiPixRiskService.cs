using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using MyFintech.Api.Application.DTOs;
using MyFintech.Api.Application.Interfaces;

namespace MyFintech.Api.Infrastructure.Services;

public class GeminiPixRiskService : IPixRiskAiService
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;
    private readonly ILogger<GeminiPixRiskService> _logger;

    public GeminiPixRiskService(
        HttpClient httpClient,
        IConfiguration configuration,
        ILogger<GeminiPixRiskService> logger)
    {
        _httpClient = httpClient;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<PixRiskAnalysisResponse> AnalyzeAsync(
        PixRiskAnalysisRequest request,
        AccountRiskContext context,
        CancellationToken cancellationToken = default)
    {
        var apiKey = _configuration["GEMINI_API_KEY"];
        var model = _configuration["GEMINI_MODEL"] ?? "gemini-2.5-flash";

        if (string.IsNullOrWhiteSpace(apiKey))
        {
            _logger.LogWarning("GEMINI_API_KEY não configurada. Acionando fallback na análise de risco.");
            return BuildFallback("Análise inteligente indisponível no momento (configuração pendente).");
        }

        var prompt = $$"""
            Você é um motor de análise de risco antifraude para transferências Pix de um banco digital.
            Analise apenas os dados numéricos abaixo e responda ESTRITAMENTE em JSON válido.

            <dados_transferencia>
            - Valor solicitado: {{request.Amount}}
            - Saldo atual da conta origem: {{context.CurrentBalance}}
            - Média histórica de saídas: {{context.AverageOutgoingAmount}}
            - Maior saída histórica: {{context.MaxOutgoingAmount}}
            - Quantidade de transações nas últimas 24h: {{context.TransactionsLast24Hours}}
            - Conta destino já recebeu transferência antes: {{context.IsKnownDestination}}
            </dados_transferencia>

            Critérios de avaliação:
            - "low" (score 0-30): valor compatível com o histórico e destino conhecido.
            - "medium" (score 31-69): valor acima da média, destino inédito ou frequência elevada.
            - "high" (score 70-100): valor muito acima do padrão/saldo, múltiplas transações em 24h ou forte indício atípico.

            Formato obrigatório de resposta JSON:
            {
              "riskLevel": "low" | "medium" | "high",
              "riskScore": 0,
              "reason": "Frase curta em português explicando o motivo",
              "suggestedAction": "proceed" | "review" | "block_recommended"
            }
            """;

        var payload = new
        {
            contents = new[]
            {
                new
                {
                    parts = new[] { new { text = prompt } }
                }
            },
            generationConfig = new
            {
                temperature = 0.1,
                responseMimeType = "application/json"
            }
        };

        try
        {
            var url = $"https://generativelanguage.googleapis.com/v1beta/models/{model}:generateContent?key={apiKey}";
            using var response = await _httpClient.PostAsJsonAsync(url, payload, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Gemini retornou status {StatusCode}. Acionando fallback.", response.StatusCode);
                return BuildFallback("Não foi possível concluir a análise automática agora.");
            }

            using var doc = await JsonDocument.ParseAsync(
                await response.Content.ReadAsStreamAsync(cancellationToken),
                cancellationToken: cancellationToken);

            var rawText = doc.RootElement
                .GetProperty("candidates")[0]
                .GetProperty("content")
                .GetProperty("parts")[0]
                .GetProperty("text")
                .GetString();

            if (string.IsNullOrWhiteSpace(rawText))
                return BuildFallback("Resposta vazia do motor de análise.");

            var parsed = JsonSerializer.Deserialize<GeminiRiskOutput>(
                rawText,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            if (parsed is null)
                return BuildFallback("Não foi possível interpretar o resultado da análise.");

            return new PixRiskAnalysisResponse(
                RiskLevel: NormalizeRiskLevel(parsed.RiskLevel),
                RiskScore: Math.Clamp(parsed.RiskScore, 0, 100),
                Reason: string.IsNullOrWhiteSpace(parsed.Reason) ? "Análise concluída." : parsed.Reason,
                SuggestedAction: string.IsNullOrWhiteSpace(parsed.SuggestedAction) ? "review" : parsed.SuggestedAction,
                UsedFallback: false,
                AnalyzedAt: DateTime.UtcNow
            );
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException or KeyNotFoundException)
        {
            _logger.LogError(ex, "Falha ao executar análise de risco Pix com Gemini. Acionando fallback.");
            return BuildFallback("Serviço de análise de risco temporariamente indisponível.");
        }
    }

    private static string NormalizeRiskLevel(string? level) => level?.ToLowerInvariant() switch
    {
        "low" => "low",
        "medium" => "medium",
        "high" => "high",
        _ => "medium"
    };

    private static PixRiskAnalysisResponse BuildFallback(string reason) =>
        new("unavailable", 0, reason, "review", true, DateTime.UtcNow);

    private record GeminiRiskOutput(string RiskLevel, int RiskScore, string Reason, string SuggestedAction);
}
