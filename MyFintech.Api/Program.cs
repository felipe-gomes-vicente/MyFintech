using Microsoft.EntityFrameworkCore;
using MyFintech.Api.Application.Interfaces;
using MyFintech.Api.Application.Services;
using MyFintech.Api.Domain.Interfaces;
using MyFintech.Api.Infrastructure.Data;
using MyFintech.Api.Infrastructure.Repositories;
using MyFintech.Api.Infrastructure.Services;

// Carrega as variáveis de ambiente do arquivo .env
DotNetEnv.Env.Load(Path.Combine(Directory.GetCurrentDirectory(), "MyFintech.Api", ".env"));
// Tenta carregar localmente caso a execução já seja dentro da pasta Api
DotNetEnv.Env.Load(".env");

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddEndpointsApiExplorer();

// Configura CORS para o Frontend em React
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

// Database setup
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (connectionString != null)
{
    // Emula a injeção do .env para a connection string no formato ${VAR}
    // Fail-Fast: Aplicação morre se as configurações estiverem faltando
    var dbHost = Environment.GetEnvironmentVariable("DB_HOST") ?? throw new InvalidOperationException("Falha de Segurança/Configuração: DB_HOST não encontrado no .env");
    var dbPort = Environment.GetEnvironmentVariable("DB_PORT") ?? throw new InvalidOperationException("Falha de Segurança/Configuração: DB_PORT não encontrado no .env");
    var dbName = Environment.GetEnvironmentVariable("DB_NAME") ?? throw new InvalidOperationException("Falha de Segurança/Configuração: DB_NAME não encontrado no .env");
    var dbUser = Environment.GetEnvironmentVariable("DB_USER") ?? throw new InvalidOperationException("Falha de Segurança/Configuração: DB_USER não encontrado no .env");
    var dbPass = Environment.GetEnvironmentVariable("DB_PASSWORD") ?? throw new InvalidOperationException("Falha de Segurança/Configuração: DB_PASSWORD não encontrado no .env");
    
    connectionString = connectionString.Replace("${DB_HOST}", dbHost)
                                       .Replace("${DB_PORT}", dbPort)
                                       .Replace("${DB_NAME}", dbName)
                                       .Replace("${DB_USER}", dbUser)
                                       .Replace("${DB_PASSWORD}", dbPass);
}

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(connectionString));

// Dependency Injection
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
builder.Services.AddScoped<IAccountRepository, AccountRepository>();
builder.Services.AddScoped<ITransactionService, TransactionService>();
builder.Services.AddHttpClient<IPixRiskAiService, GeminiPixRiskService>(client =>
{
    var timeoutSeconds = int.TryParse(builder.Configuration["GEMINI_TIMEOUT_SECONDS"], out var s) && s > 0 ? s : 8;
    client.Timeout = TimeSpan.FromSeconds(timeoutSeconds);
});

var app = builder.Build();

// Inicializa o banco de dados com os dados de semente (Seed)
MyFintech.Api.Infrastructure.Data.DbInitializer.Initialize(app.Services);

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseCors("AllowAll");

app.UseAuthorization();

app.MapControllers();

app.Run();
