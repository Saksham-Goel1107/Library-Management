using LibraryApi.DTOs;

namespace LibraryApi.Services;

public interface IMemberService
{
    Task<IEnumerable<MemberResponseDto>> GetAllAsync();
    Task<MemberResponseDto?> GetByIdAsync(int id);
    Task<(bool Success, string? Error, MemberResponseDto? Data)> CreateAsync(CreateMemberDto dto);
    Task<(bool Success, bool NotFound, string? Error)> UpdateAsync(int id, UpdateMemberDto dto);
    Task<bool> DeleteAsync(int id);
}