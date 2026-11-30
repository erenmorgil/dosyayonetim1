using DosyaYonetimPortali.Data;
using DosyaYonetimPortali.Models;
using Microsoft.EntityFrameworkCore;

namespace DosyaYonetimPortali.Repositories;

/// <summary>Kullanıcıya özel sorgular (generic repository'nin yetmediği yerler).</summary>
public interface IUserRepository : IRepository<AppUser>
{
    Task<AppUser?> GetByEmailAsync(string email);
    Task<AppUser?> GetByIdWithRoleAsync(int id);
    Task<bool> EmailExistsAsync(string email);
}

public class UserRepository : Repository<AppUser>, IUserRepository
{
    public UserRepository(AppDbContext context) : base(context) { }

    public Task<AppUser?> GetByEmailAsync(string email)
        => _dbSet.Include(u => u.Role).FirstOrDefaultAsync(u => u.Email == email);

    public Task<AppUser?> GetByIdWithRoleAsync(int id)
        => _dbSet.Include(u => u.Role).FirstOrDefaultAsync(u => u.Id == id);

    public Task<bool> EmailExistsAsync(string email)
        => _dbSet.AnyAsync(u => u.Email == email);
}
