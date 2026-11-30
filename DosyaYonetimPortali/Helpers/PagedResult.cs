using Microsoft.EntityFrameworkCore;

namespace DosyaYonetimPortali.Helpers;

/// <summary>Sayfalama bilgisi. _Pager bileşeni yalnızca bu arayüze bağımlıdır.</summary>
public interface IPaged
{
    int Page { get; }
    int PageSize { get; }
    int TotalCount { get; }
    int TotalPages { get; }
}

/// <summary>Bir sorgunun tek sayfalık sonucu + toplam kayıt sayısı.</summary>
public class PagedResult<T> : IPaged
{
    public List<T> Items { get; set; } = new();
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
    public int TotalCount { get; set; }
    public int TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);

    /// <summary>Sorgu sıralı olmalıdır (OrderBy). Sayfa numarası geçerli aralığa çekilir.</summary>
    public static async Task<PagedResult<T>> CreateAsync(IQueryable<T> query, int page, int pageSize)
    {
        var total = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        page = Math.Clamp(page, 1, totalPages);

        var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

        return new PagedResult<T> { Items = items, Page = page, PageSize = pageSize, TotalCount = total };
    }
}
