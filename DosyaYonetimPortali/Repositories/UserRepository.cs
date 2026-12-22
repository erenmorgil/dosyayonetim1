using System.Linq.Expressions;
using DosyaYonetimPortali.Data;
using DosyaYonetimPortali.Models;
using Microsoft.EntityFrameworkCore;

namespace DosyaYonetimPortali.Repositories;

/// <summary>
/// ASP.NET Core Identity kullanıcıları için okuma sorguları.
/// Ekleme, şifre ve rol işlemleri için UserManager&lt;AppUser&gt; kullanılır.
/// </summary>
public interface IUserRepository
{
    IQueryable<AppUser> Query();
    Task<AppUser?> GetByIdAsync(int id);
    Task<AppUser?> GetByEmailAsync(string email);
    Task<bool> EmailExistsAsync(string email);
    Task<bool> AnyAsync(Expression<Func<AppUser, bool>> predicate);
    Task<int> CountAsync(Expression<Func<AppUser, bool>>? predicate = null);
}

public class UserRepository : IUserRepository
{
    private readonly AppDbContext _context;

    public UserRepository(AppDbContext context) => _context = context;

    public IQueryable<AppUser> Query() => _context.Users.AsQueryable();

    public Task<AppUser?> GetByIdAsync(int id)
        => _context.Users.FirstOrDefaultAsync(u => u.Id == id);

    public Task<AppUser?> GetByEmailAsync(string email)
    {
        var normalized = email.Trim().ToUpperInvariant();
        return _context.Users.FirstOrDefaultAsync(u => u.NormalizedEmail == normalized);
    }

    public Task<bool> EmailExistsAsync(string email)
    {
        var normalized = email.Trim().ToUpperInvariant();
        return _context.Users.AnyAsync(u => u.NormalizedEmail == normalized);
    }

    public Task<bool> AnyAsync(Expression<Func<AppUser, bool>> predicate)
        => _context.Users.AnyAsync(predicate);

    public Task<int> CountAsync(Expression<Func<AppUser, bool>>? predicate = null)
        => predicate is null ? _context.Users.CountAsync() : _context.Users.CountAsync(predicate);
}
