using Microsoft.AspNetCore.Mvc;
using MyFintech.Api.Domain.Interfaces;

namespace MyFintech.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AccountsController : ControllerBase
{
    private readonly IAccountRepository _accountRepository;

    public AccountsController(IAccountRepository accountRepository)
    {
        _accountRepository = accountRepository;
    }

    [HttpGet("{id}/balance")]
    public async Task<IActionResult> GetBalance(Guid id)
    {
        var account = await _accountRepository.GetByIdAsync(id);
        if (account == null)
        {
            return NotFound("Account not found.");
        }

        return Ok(new { account.Id, account.OwnerName, account.Balance });
    }

    [HttpGet("{id}/statement")]
    public async Task<IActionResult> GetStatement(Guid id)
    {
        var account = await _accountRepository.GetByIdAsync(id);
        if (account == null)
        {
            return NotFound("Account not found.");
        }

        var transactions = await _accountRepository.GetRecentTransactionsAsync(id);
        
        return Ok(transactions.Select(t => new 
        {
            t.Id,
            t.SourceAccountId,
            t.DestinationAccountId,
            t.Amount,
            t.TransactionDate,
            Type = t.SourceAccountId == id ? "Debit" : "Credit"
        }));
    }
}
