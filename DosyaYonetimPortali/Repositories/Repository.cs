using System.Linq.Expressions;
using DosyaYonetimPortali.Data;
using DosyaYonetimPortali.Models;
using Microsoft.EntityFrameworkCore;

namespace DosyaYonetimPortali.Repositories;

/// <summary>Her tablo için ortak veri erişim işlemleri (generic repository).</summary>
public interface IRepository<T> where T : BaseEntity
{
    /// <summary>Özel sorgular (Include, OrderBy, sayfalama...) için başlangıç noktası.</summary>
    IQueryable<T> Query();

    Task<T?> GetByIdAsync(int id);
    Task<List<T>> GetAllAsync();
    Task<List<T>> FindAsync(Expression<Func<T, bool>> predicate);
    Task<T?> FirstOrDefaultAsync(Expression<Func<T, bool>> predicate);
    Task<bool> AnyAsync(Expression<Func<T, bool>> predicate);
    Task<int> CountAsync(Expression<Func<T, bool>>? predicate = null);

    Task AddAsync(T entity);
    void Update(T entity);
    void Remove(T entity);
}

public class Repository<T> : IRepository<T> where T : BaseEntity
{
    protected readonly AppDbContext _context;
    protected readonly DbSet<T> _dbSet;

    public Repository(AppDbContext context)
    {
        _context = context;
        _dbSet = context.Set<T>();
    }

    public IQueryable<T> Query() => _dbSet.AsQueryable();

    public Task<T?> GetByIdAsync(int id) => _dbSet.FirstOrDefaultAsync(e => e.Id == id);

    public Task<List<T>> GetAllAsync() => _dbSet.AsNoTracking().ToListAsync();

    public Task<List<T>> FindAsync(Expression<Func<T, bool>> predicate) => _dbSet.Where(predicate).ToListAsync();

    public Task<T?> FirstOrDefaultAsync(Expression<Func<T, bool>> predicate) => _dbSet.FirstOrDefaultAsync(predicate);

    public Task<bool> AnyAsync(Expression<Func<T, bool>> predicate) => _dbSet.AnyAsync(predicate);

    public Task<int> CountAsync(Expression<Func<T, bool>>? predicate = null)
        => predicate is null ? _dbSet.CountAsync() : _dbSet.CountAsync(predicate);

    public async Task AddAsync(T entity) => await _dbSet.AddAsync(entity);

    public void Update(T entity) => _dbSet.Update(entity);

    public void Remove(T entity) => _dbSet.Remove(entity);
}
