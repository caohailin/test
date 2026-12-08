using System.Text.Json;
using System.Text.RegularExpressions;
using Xingchi.Domain;

namespace Xingchi.Api.Services;

/// <summary>按元数据字段把 JSON 请求映射到实体；未知字段进入扩展字段槽。</summary>
public static class EntitySerializer
{
    public static void Apply(object entity, JsonElement data)
    {
        if (data.ValueKind != JsonValueKind.Object) return;

        var type = entity.GetType();
        var props = type.GetProperties().Where(p => p.CanWrite).ToList();
        var extras = entity is EntityBase eb ? eb.Extra() : new Dictionary<string, JsonElement>();

        foreach (var prop in props)
        {
            if (!TryGet(data, prop.Name, out var value)) continue;
            if (value.ValueKind == JsonValueKind.Null)
            {
                if (!prop.PropertyType.IsValueType || Nullable.GetUnderlyingType(prop.PropertyType) != null)
                    prop.SetValue(entity, null);
                continue;
            }
            try
            {
                prop.SetValue(entity, Convert(value, prop.PropertyType));
            }
            catch
            {
                // 类型不匹配时视为扩展字段，避免脏数据中断主链
                extras[prop.Name] = value;
            }
        }

        var known = props.Select(p => p.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var item in data.EnumerateObject())
        {
            if (!known.Contains(item.Name)) extras[item.Name] = item.Value.Clone();
        }

        if (entity is EntityBase baseEntity) baseEntity.SetExtra(extras);
    }

    public static Dictionary<string, object?> ToDto(object entity)
    {
        var result = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
        foreach (var prop in entity.GetType().GetProperties())
        {
            if (prop.Name == "DataJson") continue;
            result[ToSnake(prop.Name)] = prop.GetValue(entity);
        }
        if (entity is EntityBase eb)
        {
            foreach (var (key, value) in eb.Extra())
            {
                result[key] = value.ValueKind switch
                {
                    JsonValueKind.String => value.GetString(),
                    JsonValueKind.Number => value.TryGetDecimal(out var d) ? d : value.ToString(),
                    JsonValueKind.True => true,
                    JsonValueKind.False => false,
                    _ => value.ToString()
                };
            }
        }
        return result;
    }

    public static decimal GetDecimal(JsonElement data, string name, decimal fallback = 0)
        => TryGet(data, name, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetDecimal(out var d) ? d : fallback;

    private static string ToSnake(string name)
        => Regex.Replace(name, "(?<!^)([A-Z])", "_$1").ToLowerInvariant();

    private static bool TryGet(JsonElement data, string name, out JsonElement value)
    {
        foreach (var p in data.EnumerateObject())
        {
            if (string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase))
            {
                value = p.Value;
                return true;
            }
        }
        value = default;
        return false;
    }

    private static object? Convert(JsonElement value, Type target)
    {
        var underlying = Nullable.GetUnderlyingType(target) ?? target;
        if (value.ValueKind == JsonValueKind.String)
        {
            var s = value.GetString() ?? "";
            if (underlying == typeof(string)) return s;
            if (underlying == typeof(Guid)) return Guid.Parse(s);
            if (underlying == typeof(DateTime)) return DateTime.Parse(s);
            if (underlying == typeof(decimal)) return decimal.Parse(s);
            if (underlying == typeof(int)) return int.Parse(s);
            if (underlying == typeof(bool)) return bool.Parse(s);
        }
        if (value.ValueKind == JsonValueKind.Number)
        {
            if (underlying == typeof(decimal)) return value.GetDecimal();
            if (underlying == typeof(int)) return value.GetInt32();
            if (underlying == typeof(double)) return value.GetDouble();
            if (underlying == typeof(long)) return value.GetInt64();
        }
        if (value.ValueKind == JsonValueKind.True || value.ValueKind == JsonValueKind.False)
        {
            if (underlying == typeof(bool)) return value.GetBoolean();
        }
        return value.ToString();
    }
}
