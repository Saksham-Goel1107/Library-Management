using LibraryApi.Data;
using LibraryApi.DTOs;
using LibraryApi.Models;
using Microsoft.EntityFrameworkCore;

namespace LibraryApi.Services;

public class BookService : IBookService
{
    private readonly AppDbContext _db;

    public BookService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<PagedResult<BookResponseDto>> GetAllAsync(string? author, bool? available, int page, int pageSize)
    {
        page = page < 1 ? 1 : page;
        pageSize = pageSize is < 1 or > 100 ? 10 : pageSize;

        var query = _db.Books.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(author))
        {
            var term = author.Trim().ToLower();
            query = query.Where(b => b.Author.ToLower().Contains(term));
        }

        if (available.HasValue)
        {
            query = available.Value
                ? query.Where(b => b.AvailableCopies > 0)
                : query.Where(b => b.AvailableCopies == 0);
        }

        var totalCount = await query.CountAsync();

        var items = await query
            .OrderBy(b => b.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(b => MapToDto(b))
            .ToListAsync();

        return new PagedResult<BookResponseDto>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    public async Task<BookResponseDto?> GetByIdAsync(int id)
    {
        var book = await _db.Books.AsNoTracking().FirstOrDefaultAsync(b => b.Id == id);
        return book is null ? null : MapToDto(book);
    }

    public async Task<(bool Success, string? Error, BookResponseDto? Data)> CreateAsync(CreateBookDto dto)
    {
        if (dto.AvailableCopies > dto.TotalCopies)
            return (false, "AvailableCopies cannot exceed TotalCopies.", null);

        var isbnExists = await _db.Books.AnyAsync(b => b.ISBN == dto.ISBN);
        if (isbnExists)
            return (false, $"A book with ISBN '{dto.ISBN}' already exists.", null);

        var book = new Book
        {
            Title = dto.Title.Trim(),
            Author = dto.Author.Trim(),
            ISBN = dto.ISBN.Trim(),
            PublishedYear = dto.PublishedYear,
            TotalCopies = dto.TotalCopies,
            AvailableCopies = dto.AvailableCopies
        };

        _db.Books.Add(book);
        await _db.SaveChangesAsync();

        return (true, null, MapToDto(book));
    }

    public async Task<(bool Success, bool NotFound, string? Error)> UpdateAsync(int id, UpdateBookDto dto)
    {
        if (dto.AvailableCopies > dto.TotalCopies)
            return (false, false, "AvailableCopies cannot exceed TotalCopies.");

        var book = await _db.Books.FindAsync(id);
        if (book is null)
            return (false, true, null);

        var isbnTaken = await _db.Books.AnyAsync(b => b.Id != id && b.ISBN == dto.ISBN);
        if (isbnTaken)
            return (false, false, $"Another book already uses ISBN '{dto.ISBN}'.");

        book.Title = dto.Title.Trim();
        book.Author = dto.Author.Trim();
        book.ISBN = dto.ISBN.Trim();
        book.PublishedYear = dto.PublishedYear;
        book.TotalCopies = dto.TotalCopies;
        book.AvailableCopies = dto.AvailableCopies;

        await _db.SaveChangesAsync();
        return (true, false, null);
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var book = await _db.Books.FindAsync(id);
        if (book is null)
            return false;

        _db.Books.Remove(book);
        await _db.SaveChangesAsync();
        return true;
    }

    private static BookResponseDto MapToDto(Book b) => new()
    {
        Id = b.Id,
        Title = b.Title,
        Author = b.Author,
        ISBN = b.ISBN,
        PublishedYear = b.PublishedYear,
        TotalCopies = b.TotalCopies,
        AvailableCopies = b.AvailableCopies
    };
}