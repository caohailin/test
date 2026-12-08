using Microsoft.EntityFrameworkCore;
using Xingchi.Domain;

namespace Xingchi.Infrastructure;

/// <summary>独立编号服务：按 单据类型 + 日期 + 序列 生成，创建时一次性分配，不回收不复用。</summary>
public sealed class NumberService
{
    private static readonly object Gate = new();
    private readonly AppDbContext _db;

    public NumberService(AppDbContext db) => _db = db;

    public string Next(string entityKey)
    {
        var prefix = MetaCatalog.Get(entityKey)?.NumberPrefix ?? "DOC";
        var dateKey = DateTime.UtcNow.ToString("yyyyMMdd");

        lock (Gate)
        {
            var seq = _db.NumberSequences.FirstOrDefault(s => s.DocType == prefix && s.DateKey == dateKey);
            if (seq is null)
            {
                seq = new NumberSequence { DocType = prefix, DateKey = dateKey, Current = 0 };
                _db.NumberSequences.Add(seq);
            }
            seq.Current++;
            _db.SaveChanges();
            return $"{prefix}-{dateKey}-{seq.Current:0000}";
        }
    }
}
