using Microsoft.EntityFrameworkCore;
using MyFintech.Application.Interfaces;
using MyFintech.Application.Services;
using MyFintech.Domain.Interfaces;
using MyFintech.Infrastructure.Data;
using MyFintech.Infrastructure.Repositories;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddEndpointsApiExplorer();

// Database setup
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (connectionString != null)
{
    // Emula a injeção do .env para a connection string no formato ${VAR}
    var dbName = Environment.GetEnvironmentVariable("DB_NAME") ?? "MyFintechDb";
    var dbUser = Environment.GetEnvironmentVariable("DB_USER") ?? "sa";
    var dbPass = Environment.GetEnvironmentVariable("DB_PASSWORD");
    
    connectionString = connectionString.Replace("${DB_NAME}", dbName)
                                       .Replace("${DB_USER}", dbUser)
                                       .Replace("${DB_PASSWORD}", dbPass);
}

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(connectionString));

// Dependency Injection
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
builder.Services.AddScoped<IAccountRepository, AccountRepository>();
builder.Services.AddScoped<ITransactionService, TransactionService>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
