using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Xingchi.Api.Services;
using Xingchi.Domain;

namespace Xingchi.Api.Pages.Data;

[Authorize]
public sealed class IndexModel : AppPageModel
{
    private readonly DataService _data;

    public string EntityKey { get; set; } = "Project";
    public EntityDef? Definition { get; set; }
    public List<MetaFieldDef> Fields { get; set; } = new();
    public List<MetaActionDef> Actions { get; set; } = new();
    public Dictionary<string, List<DictItem>> Dicts { get; set; } = new();
    public List<Dictionary<string, object?>> Rows { get; set; } = new();

    [BindProperty(SupportsGet = true)] public string? Status { get; set; }
    [BindProperty(SupportsGet = true)] public string? Search { get; set; }

    public IndexModel(AppDbContext db, DataService data) : base(db) => _data = data;

    public async Task OnGetAsync(string? entity)
    {
        EntityKey = string.IsNullOrWhiteSpace(entity) ? "Project" : entity!;
        if (MetaCatalog.Get(EntityKey) is null) EntityKey = "Project";
        await LoadAsync();
    }

    private async Task LoadAsync()
    {
        Definition = MetaCatalog.Get(EntityKey);
        Fields = await Db.MetaFields.Where(f => f.EntityKey == EntityKey)
            .OrderBy(f => f.Sort).ToListAsync();
        Actions = await Db.MetaActions.Where(a => a.EntityKey == EntityKey)
            .OrderBy(a => a.ActionCode).ToListAsync();
        Dicts = await LoadDictsAsync(Fields.Where(f => !string.IsNullOrWhiteSpace(f.DictCode))
            .Select(f => f.DictCode!).Concat(new[] { "doc_status" }));
        Rows = await _data.ListAsync(EntityKey, Role, Email, Status, null, Search);
    }

    public async Task<IActionResult> OnPostActionAsync(string entity, Guid id, string action, bool confirm = false)
    {
        try
        {
            var result = await _data.ActionAsync(entity, id, action, Role, Email, confirm);
            TempData["Message"] = $"{action} 已执行，当前状态：{result.GetValueOrDefault("status_code")}";
        }
        catch (ApiException ex) { TempData["Message"] = ex.Message; }
        return Redirect($"/Data?entity={Uri.EscapeDataString(entity)}");
    }

    public async Task<IActionResult> OnPostDeleteAsync(string entity, Guid id, bool confirm = false)
    {
        try
        {
            await _data.DeleteAsync(entity, id, Email, confirm);
            TempData["Message"] = "已删除";
        }
        catch (ApiException ex) { TempData["Message"] = ex.Message; }
        return Redirect($"/Data?entity={Uri.EscapeDataString(entity)}");
    }

    public async Task<IActionResult> OnPostGrantAsync(string entity, Guid id, string email)
    {
        var record = await Db.Records.FirstOrDefaultAsync(r =>
            EF.Property<string>(r, "EntityType") == entity && r.Id == id);
        if (record is null) { TempData["Message"] = "记录不存在"; return Redirect($"/Data?entity={entity}"); }
        if (!IsAdmin && record.CreatedBy != Email)
        {
            TempData["Message"] = "仅创建人或管理员可授权";
            return Redirect($"/Data?entity={entity}");
        }
        if (!await Db.DataGrants.AnyAsync(g => g.EntityKey == entity && g.RecordId == id && g.UserEmail == email))
        {
            Db.DataGrants.Add(new DataGrant { EntityKey = entity, RecordId = id, UserEmail = email });
            await Db.SaveChangesAsync();
        }
        TempData["Message"] = "授权成功";
        return Redirect($"/Data?entity={Uri.EscapeDataString(entity)}");
    }

    public string Display(Dictionary<string, object?> row, MetaFieldDef field)
    {
        var value = row.GetValueOrDefault(field.FieldKey);
        if (value is null || string.IsNullOrWhiteSpace(value.ToString())) return "-";
        if (!string.IsNullOrWhiteSpace(field.DictCode))
            return DictName(Dicts, field.DictCode!, value);
        if (field.Control == "checkbox") return value.ToString() == "True" ? "是" : "否";
        if (field.Control == "number" && MoneyFieldPattern.IsMatch(field.FieldKey))
            return Money(value);
        if (field.Control is "date" or "datetime") return FmtDate(value);
        return value.ToString()!;
    }

    private static readonly System.Text.RegularExpressions.Regex MoneyFieldPattern =
        new("amount|balance|rate|cost|profit", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
}
