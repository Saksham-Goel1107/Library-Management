using LibraryApi.Data;
using LibraryApi.DTOs;
using LibraryApi.Models;
using LibraryApi.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging;
using Moq;

namespace LibraryApi.Tests;

public class LoanServiceTests
{
    private static AppDbContext CreateInMemoryDb()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        return new AppDbContext(options);
    }

    private static LoanService CreateService(AppDbContext db)
    {
        var loggerMock = new Mock<ILogger<LoanService>>();
        return new LoanService(db, loggerMock.Object);
    }

    [Fact]
    public async Task BorrowAsync_ValidRequest_CreatesLoanWith14DayDueDateAndDecrementsStock()
    {
        using var db = CreateInMemoryDb();
        db.Books.Add(new Book { Id = 1, Title = "Clean Code", Author = "Robert Martin", ISBN = "111", TotalCopies = 3, AvailableCopies = 3 });
        db.Members.Add(new Member { Id = 1, FullName = "Saksham", Email = "saksham@test.com", IsActive = true });
        await db.SaveChangesAsync();

        var service = CreateService(db);

        var (success, notFound, error, data) = await service.BorrowAsync(new CreateLoanDto { BookId = 1, MemberId = 1 });

        Assert.True(success);
        Assert.False(notFound);
        Assert.Null(error);
        Assert.NotNull(data);
        Assert.Equal(14, (data!.DueOn.Date - data.BorrowedOn.Date).Days);

        var updatedBook = await db.Books.FindAsync(1);
        Assert.Equal(2, updatedBook!.AvailableCopies);
    }

    [Fact]
    public async Task BorrowAsync_BookNotFound_ReturnsNotFound()
    {
        using var db = CreateInMemoryDb();
        db.Members.Add(new Member { Id = 1, FullName = "Saksham", Email = "saksham@test.com", IsActive = true });
        await db.SaveChangesAsync();

        var service = CreateService(db);

        var (success, notFound, error, _) = await service.BorrowAsync(new CreateLoanDto { BookId = 99, MemberId = 1 });

        Assert.False(success);
        Assert.True(notFound);
        Assert.Contains("Book", error);
    }

    [Fact]
    public async Task BorrowAsync_MemberNotFound_ReturnsNotFound()
    {
        using var db = CreateInMemoryDb();
        db.Books.Add(new Book { Id = 1, Title = "Clean Code", Author = "Robert Martin", ISBN = "111", TotalCopies = 2, AvailableCopies = 2 });
        await db.SaveChangesAsync();

        var service = CreateService(db);

        var (success, notFound, error, _) = await service.BorrowAsync(new CreateLoanDto { BookId = 1, MemberId = 99 });

        Assert.False(success);
        Assert.True(notFound);
        Assert.Contains("Member", error);
    }

    [Fact]
    public async Task BorrowAsync_InactiveMember_ReturnsFailure()
    {
        using var db = CreateInMemoryDb();
        db.Books.Add(new Book { Id = 1, Title = "Clean Code", Author = "Robert Martin", ISBN = "111", TotalCopies = 2, AvailableCopies = 2 });
        db.Members.Add(new Member { Id = 1, FullName = "Inactive User", Email = "inactive@test.com", IsActive = false });
        await db.SaveChangesAsync();

        var service = CreateService(db);

        var (success, notFound, error, _) = await service.BorrowAsync(new CreateLoanDto { BookId = 1, MemberId = 1 });

        Assert.False(success);
        Assert.False(notFound);
        Assert.Contains("Inactive", error);
    }

    [Fact]
    public async Task BorrowAsync_NoAvailableCopies_ReturnsFailure()
    {
        using var db = CreateInMemoryDb();
        db.Books.Add(new Book { Id = 1, Title = "Clean Code", Author = "Robert Martin", ISBN = "111", TotalCopies = 1, AvailableCopies = 0 });
        db.Members.Add(new Member { Id = 1, FullName = "Saksham", Email = "saksham@test.com", IsActive = true });
        await db.SaveChangesAsync();

        var service = CreateService(db);

        var (success, notFound, error, _) = await service.BorrowAsync(new CreateLoanDto { BookId = 1, MemberId = 1 });

        Assert.False(success);
        Assert.False(notFound);
        Assert.Contains("no available copies", error);
    }

    [Fact]
    public async Task BorrowAsync_MemberHasThreeActiveLoans_ReturnsFailure()
    {
        using var db = CreateInMemoryDb();
        db.Books.Add(new Book { Id = 1, Title = "Clean Code", Author = "Robert Martin", ISBN = "111", TotalCopies = 5, AvailableCopies = 5 });
        db.Members.Add(new Member { Id = 1, FullName = "Saksham", Email = "saksham@test.com", IsActive = true });

        for (int i = 1; i <= 3; i++)
        {
            db.Loans.Add(new Loan
            {
                Id = i,
                BookId = 1,
                MemberId = 1,
                BorrowedOn = DateTime.UtcNow.AddDays(-2),
                DueOn = DateTime.UtcNow.AddDays(12),
                ReturnedOn = null
            });
        }
        await db.SaveChangesAsync();

        var service = CreateService(db);

        var (success, notFound, error, _) = await service.BorrowAsync(new CreateLoanDto { BookId = 1, MemberId = 1 });

        Assert.False(success);
        Assert.False(notFound);
        Assert.Contains("maximum of 3 active loans", error);
    }

    [Fact]
    public async Task ReturnAsync_ActiveLoan_SetsReturnedOnAndIncrementsStock()
    {
        using var db = CreateInMemoryDb();
        db.Books.Add(new Book { Id = 1, Title = "Clean Code", Author = "Robert Martin", ISBN = "111", TotalCopies = 2, AvailableCopies = 1 });
        db.Members.Add(new Member { Id = 1, FullName = "Saksham", Email = "saksham@test.com", IsActive = true });
        db.Loans.Add(new Loan { Id = 10, BookId = 1, MemberId = 1, BorrowedOn = DateTime.UtcNow.AddDays(-3), DueOn = DateTime.UtcNow.AddDays(11) });
        await db.SaveChangesAsync();

        var service = CreateService(db);

        var (success, notFound, error, data) = await service.ReturnAsync(10);

        Assert.True(success);
        Assert.False(notFound);
        Assert.Null(error);
        Assert.NotNull(data!.ReturnedOn);

        var updatedBook = await db.Books.FindAsync(1);
        Assert.Equal(2, updatedBook!.AvailableCopies);
    }

    [Fact]
    public async Task ReturnAsync_AlreadyReturnedLoan_ReturnsFailure()
    {
        using var db = CreateInMemoryDb();
        db.Books.Add(new Book { Id = 1, Title = "Clean Code", Author = "Robert Martin", ISBN = "111", TotalCopies = 2, AvailableCopies = 2 });
        db.Members.Add(new Member { Id = 1, FullName = "Saksham", Email = "saksham@test.com", IsActive = true });
        db.Loans.Add(new Loan
        {
            Id = 10,
            BookId = 1,
            MemberId = 1,
            BorrowedOn = DateTime.UtcNow.AddDays(-5),
            DueOn = DateTime.UtcNow.AddDays(9),
            ReturnedOn = DateTime.UtcNow.AddDays(-1)
        });
        await db.SaveChangesAsync();

        var service = CreateService(db);

        var (success, notFound, error, _) = await service.ReturnAsync(10);

        Assert.False(success);
        Assert.False(notFound);
        Assert.Contains("already been returned", error);
    }

    [Fact]
    public async Task GetOverdueLoansAsync_ReturnsOnlyUnreturnedPastDueLoans()
    {
        using var db = CreateInMemoryDb();
        db.Books.Add(new Book { Id = 1, Title = "Clean Code", Author = "Robert Martin", ISBN = "111", TotalCopies = 5, AvailableCopies = 3 });
        db.Members.Add(new Member { Id = 1, FullName = "Saksham", Email = "saksham@test.com", IsActive = true });

        db.Loans.AddRange(
            new Loan { Id = 1, BookId = 1, MemberId = 1, BorrowedOn = DateTime.UtcNow.AddDays(-20), DueOn = DateTime.UtcNow.AddDays(-6), ReturnedOn = null },
            new Loan { Id = 2, BookId = 1, MemberId = 1, BorrowedOn = DateTime.UtcNow.AddDays(-2), DueOn = DateTime.UtcNow.AddDays(12), ReturnedOn = null },
            new Loan { Id = 3, BookId = 1, MemberId = 1, BorrowedOn = DateTime.UtcNow.AddDays(-25), DueOn = DateTime.UtcNow.AddDays(-11), ReturnedOn = DateTime.UtcNow.AddDays(-12) }
        );
        await db.SaveChangesAsync();

        var service = CreateService(db);

        var overdue = (await service.GetOverdueLoansAsync()).ToList();

        Assert.Single(overdue);
        Assert.Equal(1, overdue[0].LoanId);
        Assert.True(overdue[0].DaysOverdue >= 6);
    }
}