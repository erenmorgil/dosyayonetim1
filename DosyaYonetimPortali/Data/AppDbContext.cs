using DosyaYonetimPortali.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace DosyaYonetimPortali.Data;

/// <summary>
/// ASP.NET Core Identity (AspNetUsers, AspNetRoles, AspNetUserRoles...) ve
/// uygulama tablolarını (Folders, Files, Categories, FilePermissions, ActivityLogs) yöneten DbContext.
/// </summary>
public class AppDbContext : IdentityDbContext<AppUser, AppRole, int>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Folder> Folders => Set<Folder>();
    public DbSet<StoredFile> Files => Set<StoredFile>();
    public DbSet<FileCategory> Categories => Set<FileCategory>();
    public DbSet<FilePermission> FilePermissions => Set<FilePermission>();
    public DbSet<ActivityLog> ActivityLogs => Set<ActivityLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Identity tabloları ve anahtarları için base.OnModelCreating mutlaka önce çağrılır.
        base.OnModelCreating(modelBuilder);

        // SQL Server "birden çok cascade yolu" hatası vermesin diye ilişkilerin çoğu Restrict:
        // bağlı kaydı olan kullanıcı/klasör/kategori silinemez. Silme yerine pasife alma / çöp kutusu kullanılır.

        modelBuilder.Entity<AppUser>(entity =>
        {
            entity.Property(u => u.FullName).HasMaxLength(100).IsRequired();
            entity.HasIndex(u => u.Email).IsUnique();
        });

        modelBuilder.Entity<AppRole>(entity =>
        {
            entity.Property(r => r.Description).HasMaxLength(200);
        });

        modelBuilder.Entity<Folder>(entity =>
        {
            entity.HasOne(f => f.Owner)
                  .WithMany(u => u.Folders)
                  .HasForeignKey(f => f.OwnerId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(f => f.ParentFolder)
                  .WithMany(f => f.SubFolders)
                  .HasForeignKey(f => f.ParentFolderId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasQueryFilter(f => !f.IsDeleted);   // çöp kutusundakiler normal sorgularda görünmez
        });

        modelBuilder.Entity<StoredFile>(entity =>
        {
            entity.HasOne(f => f.Owner)
                  .WithMany(u => u.Files)
                  .HasForeignKey(f => f.OwnerId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(f => f.Folder)
                  .WithMany(f => f.Files)
                  .HasForeignKey(f => f.FolderId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(f => f.Category)
                  .WithMany(c => c.Files)
                  .HasForeignKey(f => f.CategoryId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(f => f.StoredName).IsUnique();
            entity.HasQueryFilter(f => !f.IsDeleted);
        });

        modelBuilder.Entity<FilePermission>(entity =>
        {
            entity.HasOne(p => p.StoredFile)
                  .WithMany(f => f.Permissions)
                  .HasForeignKey(p => p.StoredFileId)
                  .OnDelete(DeleteBehavior.Cascade);    // dosya kalıcı silinirse paylaşımları da gider

            entity.HasOne(p => p.SharedWithUser)
                  .WithMany()
                  .HasForeignKey(p => p.SharedWithUserId)
                  .OnDelete(DeleteBehavior.Restrict);

            // Aynı dosya aynı kişiyle iki kez paylaşılamaz
            entity.HasIndex(p => new { p.StoredFileId, p.SharedWithUserId }).IsUnique();

            // StoredFile'daki filtreyle uyumlu olsun (EF uyarısı çıkmasın)
            entity.HasQueryFilter(p => !p.StoredFile.IsDeleted);
        });

        modelBuilder.Entity<ActivityLog>(entity =>
        {
            entity.HasOne(l => l.User)
                  .WithMany(u => u.ActivityLogs)
                  .HasForeignKey(l => l.UserId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(l => l.CreatedAt);
        });
    }
}
