using LibraryApi.DTOs;
using LibraryApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace LibraryApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class MembersController : ControllerBase
{
    private readonly IMemberService _memberService;
    private readonly ILoanService _loanService;

    public MembersController(IMemberService memberService, ILoanService loanService)
    {
        _memberService = memberService;
        _loanService = loanService;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<MemberResponseDto>>> GetAll()
    {
        var members = await _memberService.GetAllAsync();
        return Ok(members);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<MemberResponseDto>> GetById(int id)
    {
        var member = await _memberService.GetByIdAsync(id);
        if (member is null)
            return NotFound(new { message = $"Member with ID {id} was not found." });

        return Ok(member);
    }

    [HttpGet("{id:int}/loans")]
    public async Task<ActionResult<IEnumerable<LoanResponseDto>>> GetMemberLoans(int id)
    {
        var (memberFound, loans) = await _loanService.GetLoansByMemberAsync(id);
        if (!memberFound)
            return NotFound(new { message = $"Member with ID {id} was not found." });

        return Ok(loans);
    }

    [HttpPost]
    public async Task<ActionResult<MemberResponseDto>> Create([FromBody] CreateMemberDto dto)
    {
        var (success, error, data) = await _memberService.CreateAsync(dto);
        if (!success)
            return BadRequest(new { message = error });

        return CreatedAtAction(nameof(GetById), new { id = data!.Id }, data);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateMemberDto dto)
    {
        var (success, notFound, error) = await _memberService.UpdateAsync(id, dto);
        if (notFound)
            return NotFound(new { message = $"Member with ID {id} was not found." });

        if (!success)
            return BadRequest(new { message = error });

        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var deleted = await _memberService.DeleteAsync(id);
        if (!deleted)
            return NotFound(new { message = $"Member with ID {id} was not found." });

        return NoContent();
    }
}