using LibraryApi.DTOs;

namespace LibraryApi.Services;

public interface IBookService
{
    Task<IEnumerable<BookResponseDto>> GetAllAsync();
    Task<BookResponseDto?> GetByIdAsync(int id);
    Task<(bool Success, string? Error, BookResponseDto? Data)> CreateAsync(CreateBookDto dto);
    Task<(bool Success, bool NotFound, string? Error)> UpdateAsync(int id, UpdateBookDto dto);
    Task<bool> DeleteAsync(int id);
}