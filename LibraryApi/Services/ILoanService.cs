using LibraryApi.DTOs;

namespace LibraryApi.Services;

public interface ILoanService
{
    Task<(bool Success, bool NotFound, string? Error, LoanResponseDto? Data)> BorrowAsync(CreateLoanDto dto);
    Task<(bool Success, bool NotFound, string? Error, LoanResponseDto? Data)> ReturnAsync(int loanId);
    Task<(bool MemberFound, IEnumerable<LoanResponseDto> Loans)> GetLoansByMemberAsync(int memberId);
    Task<IEnumerable<OverdueLoanResponseDto>> GetOverdueLoansAsync();
}