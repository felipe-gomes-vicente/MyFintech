using MyFintech.Application.DTOs;

namespace MyFintech.Application.Interfaces;

public interface ITransactionService
{
    Task ExecuteTransferAsync(TransferRequest request);
}
