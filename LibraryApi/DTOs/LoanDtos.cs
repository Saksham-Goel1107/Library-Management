using System.ComponentModel.DataAnnotations;

namespace LibraryApi.DTOs;

public class CreateLoanDto
{
    [Required]
    public int BookId { get; set; }

    [Required]
    public int MemberId { get; set; }
}

public class LoanResponseDto
{
    public int Id { get; set; }
    public int BookId { get; set; }
    public string BookTitle { get; set; } = string.Empty;
    public int MemberId { get; set; }
    public string MemberName { get; set; } = string.Empty;
    public DateTime BorrowedOn { get; set; }
    public DateTime DueOn { get; set; }
    public DateTime? ReturnedOn { get; set; }
    public bool IsReturned => ReturnedOn.HasValue;
}

public class OverdueLoanResponseDto
{
    public int LoanId { get; set; }
    public int BookId { get; set; }
    public string BookTitle { get; set; } = string.Empty;
    public int MemberId { get; set; }
    public string MemberName { get; set; } = string.Empty;
    public string MemberEmail { get; set; } = string.Empty;
    public DateTime BorrowedOn { get; set; }
    public DateTime DueOn { get; set; }
    public int DaysOverdue { get; set; }
}