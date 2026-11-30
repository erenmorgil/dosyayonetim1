using DosyaYonetimPortali.Data;
using DosyaYonetimPortali.Models;
using Microsoft.EntityFrameworkCore;

namespace DosyaYonetimPortali.Repositories;

public interface IFileRepository : IRepository<StoredFile>
{
    /// <summary>Tüm dosyaların toplam boyutu (çöp kutusundakiler dahil: diskte kapladıkları alan).</summary>
    Task<long> GetTotalSizeAsync();

    /// <summary>Bir üyenin kullandığı alan. Kota hesabında çöp kutusu da sayılır; kalıcı silinince yer açılır.</summary>
    Task<long> GetUsedBytesAsync(int ownerId);

    /// <summary>Birden çok üyenin kullandığı alan (yönetici listesi için tek sorguda).</summary>
    Task<Dictionary<int, long>> GetUsedBytesByOwnerAsync(IReadOnlyCollection<int> ownerIds);
}

public class FileRepository : Repository<StoredFile>, IFileRepository
{
    public FileRepository(AppDbContext context) : base(context) { }

    // IgnoreQueryFilters: soft delete filtresini kaldırır, çöp kutusundaki dosyalar da hesaba katılır.
    // (long?) dönüşümü: tablo boşsa SUM null döner.
    public async Task<long> GetTotalSizeAsync()
        => await _dbSet.IgnoreQueryFilters().SumAsync(f => (long?)f.SizeBytes) ?? 0L;

    public async Task<long> GetUsedBytesAsync(int ownerId)
        => await _dbSet.IgnoreQueryFilters()
               .Where(f => f.OwnerId == ownerId)
               .SumAsync(f => (long?)f.SizeBytes) ?? 0L;

    public async Task<Dictionary<int, long>> GetUsedBytesByOwnerAsync(IReadOnlyCollection<int> ownerIds)
        => await _dbSet.IgnoreQueryFilters()
               .Where(f => ownerIds.Contains(f.OwnerId))
               .GroupBy(f => f.OwnerId)
               .Select(g => new { OwnerId = g.Key, Total = g.Sum(f => f.SizeBytes) })
               .ToDictionaryAsync(x => x.OwnerId, x => x.Total);
}
