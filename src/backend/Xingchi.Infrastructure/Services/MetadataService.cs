using System.Globalization;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Xingchi.Application.Services;
using Xingchi.Domain.Entities;
using Xingchi.Infrastructure.Persistence;

namespace Xingchi.Infrastructure.Services;

/// <summary>
/// 元数据驱动校验实现（BR-4-06 / BR-4-07 / BR-4-12）。
/// </summary>
public class MetadataService : IMetadataService
{
    private readonly XingchiDbContext _db;

    public MetadataService(XingchiDbContext db) => _db = db;

    public async Task<EntityMetadata?> GetDeclarationAsync(string entityKey, CancellationToken cancellationToken = default)
    {
        return await _db.EntityMetadata
            .Include(x => x.Fields)
            .Include(x => x.Actions)
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.EntityKey == entityKey, cancellationToken);
    }

    public async Task<IReadOnlyList<string>> ValidateAsync(
        string entityKey,
        IReadOnlyDictionary<string, object?> values,
        CancellationToken cancellationToken = default)
    {
        var declaration = await GetDeclarationAsync(entityKey, cancellationToken);
        if (declaration is null) return new[] { $"未找到实体 {entityKey} 的元数据声明。" };

        var errors = new List<string>();

        foreach (var field in declaration.Fields)
        {
            values.TryGetValue(field.Key, out var value);
            var isEmpty = value is null || (value is string s && string.IsNullOrWhiteSpace(s));

            if (field.Required && isEmpty)
            {
                errors.Add($"{field.Label} 为必填项。");
                continue;
            }

            if (isEmpty) continue;

            // 字典字段必须存编码：校验编码是否在字典中存在（BR-4-12 / BR-4-13）
            if (!string.IsNullOrWhiteSpace(field.DictCode))
            {
                var code = Convert.ToString(value, CultureInfo.InvariantCulture)!;
                var exists = await _db.DictionaryItems
                    .AsNoTracking()
                    .AnyAsync(x => x.DictCode == field.DictCode && x.ItemCode == code && x.Enabled, cancellationToken);
                if (!exists)
                    errors.Add($"{field.Label} 的编码 {code} 不在字典 {field.DictCode} 中。");
            }

            // 最小数值规则，如 ["min:0"]
            if (decimal.TryParse(Convert.ToString(value, CultureInfo.InvariantCulture), out var number))
            {
                foreach (var rule in JsonSerializer.Deserialize<string[]>(field.RulesJson) ?? Array.Empty<string>())
                {
                    if (rule.StartsWith("min:", StringComparison.OrdinalIgnoreCase) &&
                        decimal.TryParse(rule[4..], out var min) && number < min)
                        errors.Add($"{field.Label} 不得小于 {min}。");
                }
            }
        }

        return errors;
    }
}
