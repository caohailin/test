using Microsoft.EntityFrameworkCore;
using Xingchi.Domain.Entities;
using Xingchi.Domain.Services;
using Xingchi.Infrastructure.Persistence;

namespace Xingchi.Infrastructure.Services;

/// <summary>
/// 编号服务实现：基于数据库序列 + 乐观并发，纯 ORM 访问，无手写 SQL（BR-4-16 / BR-9-14）。
/// </summary>
public class NumberService : INumberService
{
    private readonly XingchiDbContext _db;
    private const int MaxRetries = 5;

    public NumberService(XingchiDbContext db) => _db = db;

    public async Task<string> NextAsync(string documentType, CancellationToken cancellationToken = default)
    {
        var prefix = documentType.ToUpperInvariant() switch
        {
            "CONTRACT" => "HT",
            "QUOTATION" => "BJ",
            "INVOICE" => "FP",
            "RECEIPT" => "SK",
            "PROJECT" => "XM",
            _ => documentType.ToUpperInvariant()
        };

        var datePart = DateTime.UtcNow.ToString("yyyyMMdd");

        for (var attempt = 0; attempt < MaxRetries; attempt++)
        {
            var seq = await _db.NumberSequences
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.DocumentType == documentType && x.DatePart == datePart, cancellationToken);

            if (seq is null)
            {
                seq = new NumberSequence
                {
                    DocumentType = documentType,
                    DatePart = datePart,
                    NextValue = 1,
                    CreatedBy = "system"
                };
                _db.NumberSequences.Add(seq);
                try
                {
                    await _db.SaveChangesAsync(cancellationToken);
                    return Format(prefix, datePart, seq.NextValue);
                }
                catch (DbUpdateException)
                {
                    _db.Entry(seq).State = EntityState.Detached;
                    continue; // 并发创建，下一轮重试读取
                }
            }

            var current = seq.NextValue;
            seq.NextValue = current + 1;
            seq.UpdatedAt = DateTime.UtcNow;
            _db.NumberSequences.Update(seq);
            try
            {
                await _db.SaveChangesAsync(cancellationToken);
                return Format(prefix, datePart, current);
            }
            catch (DbUpdateConcurrencyException)
            {
                _db.Entry(seq).State = EntityState.Detached;
                await Task.Delay(20 * (attempt + 1), cancellationToken);
            }
        }

        throw new InvalidOperationException($"编号生成失败：{documentType}，已重试 {MaxRetries} 次。");
    }

    private static string Format(string prefix, string datePart, long value) =>
        $"{prefix}-{datePart}-{value:0000}";
}
