using MyFintech.Api.Domain.Entities;

namespace MyFintech.Api.Domain.Interfaces;

public interface IAccountRepository
{
    Task<Account?> GetByIdAsync(Guid id);
    Task<IEnumerable<Transaction>> GetRecentTransactionsAsync(Guid accountId, int count = 10);
    Task AddTransactionAsync(Transaction transaction);
    Task UpdateAccountAsync(Account account);
}
