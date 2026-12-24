using MyFintech.Api.Application.DTOs;

namespace MyFintech.Api.Application.Interfaces;

public interface ITransactionService
{
    Task ExecuteTransferAsync(TransferRequest request);
}
