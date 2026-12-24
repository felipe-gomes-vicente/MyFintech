namespace MyFintech.Api.Application.DTOs;

public class TransferRequest
{
    public Guid SourceAccountId { get; set; }
    public Guid DestinationAccountId { get; set; }
    public decimal Amount { get; set; }
}
