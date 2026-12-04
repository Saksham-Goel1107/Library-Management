using LibraryApi.DTOs;

namespace LibraryApi.Services;

public interface IBookService
{
    Task<PagedResult<BookResponseDto>> GetAllAsync(string? author, bool? available, int page, int pageSize);
    Task<BookResponseDto?> GetByIdAsync(int id);
    Task<(bool Success, string? Error, BookResponseDto? Data)> CreateAsync(CreateBookDto dto);
    Task<(bool Success, bool NotFound, string? Error)> UpdateAsync(int id, UpdateBookDto dto);
    Task<bool> DeleteAsync(int id);
}