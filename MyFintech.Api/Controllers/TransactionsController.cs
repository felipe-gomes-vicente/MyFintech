using Microsoft.AspNetCore.Mvc;
using MyFintech.Api.Application.DTOs;
using MyFintech.Api.Application.Interfaces;

namespace MyFintech.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TransactionsController : ControllerBase
{
    private readonly ITransactionService _transactionService;

    public TransactionsController(ITransactionService transactionService)
    {
        _transactionService = transactionService;
    }

    [HttpPost("transfer")]
    public async Task<IActionResult> Transfer([FromBody] TransferRequest request)
    {
        try
        {
            await _transactionService.ExecuteTransferAsync(request);
            return Ok(new { Message = "Transfer completed successfully." });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { Error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { Error = ex.Message });
        }
        catch (Exception ex)
        {
            // Log the exception
            return StatusCode(500, new { Error = "An internal error occurred during the transfer.", Details = ex.Message });
        }
    }
}
