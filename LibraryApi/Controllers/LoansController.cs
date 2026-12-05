using LibraryApi.DTOs;
using LibraryApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace LibraryApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class LoansController : ControllerBase
{
    private readonly ILoanService _loanService;

    public LoansController(ILoanService loanService)
    {
        _loanService = loanService;
    }

    [HttpPost]
    public async Task<ActionResult<LoanResponseDto>> Borrow([FromBody] CreateLoanDto dto)
    {
        var (success, notFound, error, data) = await _loanService.BorrowAsync(dto);
        if (notFound)
            return NotFound(new { message = error });

        if (!success)
            return BadRequest(new { message = error });

        return StatusCode(StatusCodes.Status201Created, data);
    }

    [HttpPost("{id:int}/return")]
    public async Task<ActionResult<LoanResponseDto>> ReturnBook(int id)
    {
        var (success, notFound, error, data) = await _loanService.ReturnAsync(id);
        if (notFound)
            return NotFound(new { message = error });

        if (!success)
            return BadRequest(new { message = error });

        return Ok(data);
    }

    [HttpGet("overdue")]
    public async Task<ActionResult<IEnumerable<OverdueLoanResponseDto>>> GetOverdueLoans()
    {
        var overdue = await _loanService.GetOverdueLoansAsync();
        return Ok(overdue);
    }
}