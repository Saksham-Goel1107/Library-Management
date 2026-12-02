using LibraryApi.Data;
using LibraryApi.DTOs;
using LibraryApi.Models;
using Microsoft.EntityFrameworkCore;

namespace LibraryApi.Services;

public class MemberService : IMemberService
{
    private readonly AppDbContext _db;

    public MemberService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IEnumerable<MemberResponseDto>> GetAllAsync()
    {
        return await _db.Members
            .AsNoTracking()
            .Select(m => MapToDto(m))
            .ToListAsync();
    }

    public async Task<MemberResponseDto?> GetByIdAsync(int id)
    {
        var member = await _db.Members.AsNoTracking().FirstOrDefaultAsync(m => m.Id == id);
        return member is null ? null : MapToDto(member);
    }

    public async Task<(bool Success, string? Error, MemberResponseDto? Data)> CreateAsync(CreateMemberDto dto)
    {
        var normalizedEmail = dto.Email.Trim().ToLowerInvariant();
        var emailExists = await _db.Members.AnyAsync(m => m.Email == normalizedEmail);
        if (emailExists)
            return (false, $"A member with email '{normalizedEmail}' already exists.", null);

        var member = new Member
        {
            FullName = dto.FullName.Trim(),
            Email = normalizedEmail,
            JoinedOn = DateTime.UtcNow,
            IsActive = true
        };

        _db.Members.Add(member);
        await _db.SaveChangesAsync();

        return (true, null, MapToDto(member));
    }

    public async Task<(bool Success, bool NotFound, string? Error)> UpdateAsync(int id, UpdateMemberDto dto)
    {
        var member = await _db.Members.FindAsync(id);
        if (member is null)
            return (false, true, null);

        var normalizedEmail = dto.Email.Trim().ToLowerInvariant();
        var emailTaken = await _db.Members.AnyAsync(m => m.Id != id && m.Email == normalizedEmail);
        if (emailTaken)
            return (false, false, $"Another member already uses email '{normalizedEmail}'.");

        member.FullName = dto.FullName.Trim();
        member.Email = normalizedEmail;
        member.IsActive = dto.IsActive;

        await _db.SaveChangesAsync();
        return (true, false, null);
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var member = await _db.Members.FindAsync(id);
        if (member is null)
            return false;

        _db.Members.Remove(member);
        await _db.SaveChangesAsync();
        return true;
    }

    private static MemberResponseDto MapToDto(Member m) => new()
    {
        Id = m.Id,
        FullName = m.FullName,
        Email = m.Email,
        JoinedOn = m.JoinedOn,
        IsActive = m.IsActive
    };
}