using Microsoft.EntityFrameworkCore;
using MyFintech.Api.Domain.Entities;
using MyFintech.Api.Domain.Interfaces;
using MyFintech.Api.Infrastructure.Data;

namespace MyFintech.Api.Infrastructure.Repositories;

public class AccountRepository : IAccountRepository
{
    private readonly AppDbContext _context;

    public AccountRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<Account?> GetByIdAsync(Guid id)
    {
        return await _context.Accounts.FindAsync(id);
    }

    public async Task<IEnumerable<Transaction>> GetRecentTransactionsAsync(Guid accountId, int count = 10)
    {
        return await _context.Transactions
            .Where(t => t.SourceAccountId == accountId || t.DestinationAccountId == accountId)
            .OrderByDescending(t => t.TransactionDate)
            .Take(count)
            .ToListAsync();
    }

    public async Task AddTransactionAsync(Transaction transaction)
    {
        await _context.Transactions.AddAsync(transaction);
    }

    public Task UpdateAccountAsync(Account account)
    {
        _context.Accounts.Update(account);
        return Task.CompletedTask;
    }
}
