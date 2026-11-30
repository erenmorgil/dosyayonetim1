using DosyaYonetimPortali.Data;
using DosyaYonetimPortali.Models;

namespace DosyaYonetimPortali.Repositories;

/// <summary>
/// Repository'leri tek bir DbContext altında toplar. Birden çok tabloda yapılan değişiklikler
/// SaveChangesAsync() ile tek seferde, tek işlem (transaction) olarak kaydedilir.
/// </summary>
public interface IUnitOfWork
{
    IRepository<Role> Roles { get; }
    IUserRepository Users { get; }
    IRepository<Folder> Folders { get; }
    IFileRepository Files { get; }
    IRepository<FileCategory> Categories { get; }
    IRepository<FilePermission> Permissions { get; }
    IRepository<ActivityLog> Logs { get; }

    Task<int> SaveChangesAsync();
}

public class UnitOfWork : IUnitOfWork
{
    private readonly AppDbContext _context;

    public UnitOfWork(AppDbContext context)
    {
        _context = context;

        Roles = new Repository<Role>(context);
        Users = new UserRepository(context);
        Folders = new Repository<Folder>(context);
        Files = new FileRepository(context);
        Categories = new Repository<FileCategory>(context);
        Permissions = new Repository<FilePermission>(context);
        Logs = new Repository<ActivityLog>(context);
    }

    public IRepository<Role> Roles { get; }
    public IUserRepository Users { get; }
    public IRepository<Folder> Folders { get; }
    public IFileRepository Files { get; }
    public IRepository<FileCategory> Categories { get; }
    public IRepository<FilePermission> Permissions { get; }
    public IRepository<ActivityLog> Logs { get; }

    public Task<int> SaveChangesAsync() => _context.SaveChangesAsync();
}
