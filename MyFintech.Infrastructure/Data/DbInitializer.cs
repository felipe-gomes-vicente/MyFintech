using Microsoft.Extensions.DependencyInjection;
using MyFintech.Domain.Entities;

namespace MyFintech.Infrastructure.Data;

public static class DbInitializer
{
    public static void Initialize(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        // Se já tiver alguma conta, o banco já foi populado.
        if (context.Accounts.Any())
        {
            return;
        }

        var accountA = new Account
        {
            Id = Guid.Parse("11111111-1111-1111-1111-111111111111"),
            OwnerName = "Conta de Teste do Felipe",
            Balance = 5000.00m,
            CreatedAt = DateTime.UtcNow
        };

        var accountB = new Account
        {
            Id = Guid.Parse("22222222-2222-2222-2222-222222222222"),
            OwnerName = "João (Destinatário)",
            Balance = 1500.00m,
            CreatedAt = DateTime.UtcNow
        };

        context.Accounts.AddRange(accountA, accountB);
        context.SaveChanges();
    }
}
