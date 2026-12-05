using LibraryApi.Data;
using LibraryApi.DTOs;
using LibraryApi.Models;
using Microsoft.EntityFrameworkCore;

namespace LibraryApi.Services;

public class LoanService : ILoanService
{
    private const int MaxActiveLoans = 3;
    private const int LoanDurationDays = 14;

    private readonly AppDbContext _db;
    private readonly ILogger<LoanService> _logger;

    public LoanService(AppDbContext db, ILogger<LoanService> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<(bool Success, bool NotFound, string? Error, LoanResponseDto? Data)> BorrowAsync(CreateLoanDto dto)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync();

        var book = await _db.Books.FirstOrDefaultAsync(b => b.Id == dto.BookId);
        if (book is null)
            return (false, true, $"Book with ID {dto.BookId} was not found.", null);

        var member = await _db.Members.FirstOrDefaultAsync(m => m.Id == dto.MemberId);
        if (member is null)
            return (false, true, $"Member with ID {dto.MemberId} was not found.", null);

        if (!member.IsActive)
        {
            _logger.LogWarning("Borrow rejected: Inactive MemberId={MemberId} attempted to borrow BookId={BookId}", member.Id, book.Id);
            return (false, false, "Inactive members cannot borrow books.", null);
        }

        if (book.AvailableCopies <= 0)
        {
            _logger.LogWarning("Borrow rejected: BookId={BookId} has 0 available copies", book.Id);
            return (false, false, $"Book '{book.Title}' has no available copies.", null);
        }

        var activeLoanCount = await _db.Loans
            .CountAsync(l => l.MemberId == member.Id && l.ReturnedOn == null);

        if (activeLoanCount >= MaxActiveLoans)
        {
            _logger.LogWarning("Borrow rejected: MemberId={MemberId} already holds {Count} active loans", member.Id, activeLoanCount);
            return (false, false, $"Member already holds the maximum of {MaxActiveLoans} active loans.", null);
        }

        var now = DateTime.UtcNow;
        var loan = new Loan
        {
            BookId = book.Id,
            MemberId = member.Id,
            BorrowedOn = now,
            DueOn = now.AddDays(LoanDurationDays)
        };

        book.AvailableCopies -= 1;
        _db.Loans.Add(loan);

        await _db.SaveChangesAsync();
        await transaction.CommitAsync();

        _logger.LogInformation("Loan created: LoanId={LoanId}, BookId={BookId}, MemberId={MemberId}, DueOn={DueOn}",
            loan.Id, book.Id, member.Id, loan.DueOn);

        return (true, false, null, new LoanResponseDto
        {
            Id = loan.Id,
            BookId = book.Id,
            BookTitle = book.Title,
            MemberId = member.Id,
            MemberName = member.FullName,
            BorrowedOn = loan.BorrowedOn,
            DueOn = loan.DueOn,
            ReturnedOn = loan.ReturnedOn
        });
    }

    public async Task<(bool Success, bool NotFound, string? Error, LoanResponseDto? Data)> ReturnAsync(int loanId)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync();

        var loan = await _db.Loans
            .Include(l => l.Book)
            .Include(l => l.Member)
            .FirstOrDefaultAsync(l => l.Id == loanId);

        if (loan is null)
            return (false, true, $"Loan with ID {loanId} was not found.", null);

        if (loan.ReturnedOn.HasValue)
        {
            _logger.LogWarning("Duplicate return rejected for LoanId={LoanId}", loanId);
            return (false, false, "This loan has already been returned.", null);
        }

        loan.ReturnedOn = DateTime.UtcNow;
        loan.Book.AvailableCopies += 1;

        await _db.SaveChangesAsync();
        await transaction.CommitAsync();

        _logger.LogInformation("Loan returned: LoanId={LoanId}, BookId={BookId}, MemberId={MemberId}",
            loan.Id, loan.BookId, loan.MemberId);

        return (true, false, null, new LoanResponseDto
        {
            Id = loan.Id,
            BookId = loan.BookId,
            BookTitle = loan.Book.Title,
            MemberId = loan.MemberId,
            MemberName = loan.Member.FullName,
            BorrowedOn = loan.BorrowedOn,
            DueOn = loan.DueOn,
            ReturnedOn = loan.ReturnedOn
        });
    }

    public async Task<(bool MemberFound, IEnumerable<LoanResponseDto> Loans)> GetLoansByMemberAsync(int memberId)
    {
        var memberExists = await _db.Members.AnyAsync(m => m.Id == memberId);
        if (!memberExists)
            return (false, Enumerable.Empty<LoanResponseDto>());

        var loans = await _db.Loans
            .AsNoTracking()
            .Where(l => l.MemberId == memberId)
            .OrderByDescending(l => l.BorrowedOn)
            .Select(l => new LoanResponseDto
            {
                Id = l.Id,
                BookId = l.BookId,
                BookTitle = l.Book.Title,
                MemberId = l.MemberId,
                MemberName = l.Member.FullName,
                BorrowedOn = l.BorrowedOn,
                DueOn = l.DueOn,
                ReturnedOn = l.ReturnedOn
            })
            .ToListAsync();

        return (true, loans);
    }

    public async Task<IEnumerable<OverdueLoanResponseDto>> GetOverdueLoansAsync()
    {
        var now = DateTime.UtcNow;

        var overdueLoans = await _db.Loans
            .AsNoTracking()
            .Where(l => l.ReturnedOn == null && l.DueOn < now)
            .OrderBy(l => l.DueOn)
            .Select(l => new
            {
                l.Id,
                l.BookId,
                BookTitle = l.Book.Title,
                l.MemberId,
                MemberName = l.Member.FullName,
                MemberEmail = l.Member.Email,
                l.BorrowedOn,
                l.DueOn
            })
            .ToListAsync();

        return overdueLoans.Select(l => new OverdueLoanResponseDto
        {
            LoanId = l.Id,
            BookId = l.BookId,
            BookTitle = l.BookTitle,
            MemberId = l.MemberId,
            MemberName = l.MemberName,
            MemberEmail = l.MemberEmail,
            BorrowedOn = l.BorrowedOn,
            DueOn = l.DueOn,
            DaysOverdue = Math.Max(1, (int)Math.Ceiling((now - l.DueOn).TotalDays))
        });
    }
}