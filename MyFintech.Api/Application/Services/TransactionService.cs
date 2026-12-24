using MyFintech.Api.Application.DTOs;
using MyFintech.Api.Application.Interfaces;
using MyFintech.Api.Domain.Entities;
using MyFintech.Api.Domain.Interfaces;

namespace MyFintech.Api.Application.Services;

public class TransactionService : ITransactionService
{
    private readonly IAccountRepository _accountRepository;
    private readonly IUnitOfWork _unitOfWork;

    public TransactionService(IAccountRepository accountRepository, IUnitOfWork unitOfWork)
    {
        _accountRepository = accountRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task ExecuteTransferAsync(TransferRequest request)
    {
        if (request.Amount <= 0)
        {
            throw new ArgumentException("Transfer amount must be greater than zero.");
        }

        if (request.SourceAccountId == request.DestinationAccountId)
        {
            throw new ArgumentException("Source and destination accounts must be different.");
        }

        await _unitOfWork.BeginTransactionAsync();

        try
        {
            var sourceAccount = await _accountRepository.GetByIdAsync(request.SourceAccountId);
            if (sourceAccount == null)
            {
                throw new ArgumentException("Source account not found.");
            }

            var destinationAccount = await _accountRepository.GetByIdAsync(request.DestinationAccountId);
            if (destinationAccount == null)
            {
                throw new ArgumentException("Destination account not found.");
            }

            // Domain methods handle balance rules
            sourceAccount.Debit(request.Amount);
            destinationAccount.Credit(request.Amount);

            var transaction = new Transaction
            {
                SourceAccountId = request.SourceAccountId,
                DestinationAccountId = request.DestinationAccountId,
                Amount = request.Amount,
                TransactionDate = DateTime.UtcNow
            };

            await _accountRepository.UpdateAccountAsync(sourceAccount);
            await _accountRepository.UpdateAccountAsync(destinationAccount);
            await _accountRepository.AddTransactionAsync(transaction);

            await _unitOfWork.CommitAsync();
        }
        catch
        {
            await _unitOfWork.RollbackAsync();
            throw;
        }
    }
}
