using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Xingchi.Domain;

namespace Xingchi.Api.Pages.Meta;

[Authorize]
public sealed class IndexModel : AppPageModel
{
    public string EntityKey { get; set; } = "Contract";
    public List<EntityDef> Entities { get; set; } = new();
    public List<MetaFieldDef> Fields { get; set; } = new();
    public List<MetaActionDef> Actions { get; set; } = new();
    public Dictionary<string, List<DictItem>> Dicts { get; set; } = new();
    public string ActiveDict { get; set; } = "legal_entity";

    public IndexModel(AppDbContext db) : base(db) { }

    public async Task OnGetAsync(string? entity, string? dict)
    {
        EntityKey = string.IsNullOrWhiteSpace(entity) ? "Contract" : entity!;
        ActiveDict = string.IsNullOrWhiteSpace(dict) ? "legal_entity" : dict!;
        await LoadAsync();
    }

    private async Task LoadAsync()
    {
        Entities = MetaCatalog.Entities.Values.ToList();
        Fields = await Db.MetaFields.Where(f => f.EntityKey == EntityKey).OrderBy(f => f.Sort).ToListAsync();
        Actions = await Db.MetaActions.Where(a => a.EntityKey == EntityKey).OrderBy(a => a.ActionCode).ToListAsync();
        Dicts = await LoadDictsAsync(MetaCatalog.Dicts.Keys);
    }

    public async Task<IActionResult> OnPostAddDictAsync(string dictCode, string itemCode, string itemName)
    {
        if (!IsAdmin) { TempData["Message"] = "仅管理员可改字典"; return Redirect("/Meta"); }
        if (string.IsNullOrWhiteSpace(itemCode) || string.IsNullOrWhiteSpace(itemName))
        {
            TempData["Message"] = "编码与名称必填";
            return Redirect("/Meta");
        }
        if (!await Db.DictItems.AnyAsync(d => d.DictCode == dictCode && d.ItemCode == itemCode))
        {
            Db.DictItems.Add(new DictItem { DictCode = dictCode, ItemCode = itemCode, ItemName = itemName });
            await Db.SaveChangesAsync();
        }
        ActiveDict = dictCode;
        TempData["Message"] = "字典项已添加";
        return Redirect($"/Meta?dict={Uri.EscapeDataString(dictCode)}");
    }

    public async Task<IActionResult> OnPostDeleteDictAsync(Guid id, string dict)
    {
        if (!IsAdmin) { TempData["Message"] = "仅管理员可改字典"; return Redirect("/Meta"); }
        var item = await Db.DictItems.FindAsync(id);
        if (item is not null) Db.DictItems.Remove(item);
        await Db.SaveChangesAsync();
        TempData["Message"] = "字典项已删除";
        return Redirect($"/Meta?dict={Uri.EscapeDataString(dict)}");
    }

    public async Task<IActionResult> OnPostAddFieldAsync(string entityKey, string fieldKey, string label, string control, string? dictCode)
    {
        if (!IsAdmin) { TempData["Message"] = "仅管理员可改元数据"; return Redirect("/Meta"); }
        if (string.IsNullOrWhiteSpace(fieldKey) || string.IsNullOrWhiteSpace(label))
        {
            TempData["Message"] = "字段 Key 与名称必填";
            return Redirect($"/Meta?entity={Uri.EscapeDataString(entityKey)}");
        }
        if (!await Db.MetaFields.AnyAsync(f => f.EntityKey == entityKey && f.FieldKey == fieldKey))
        {
            Db.MetaFields.Add(new MetaFieldDef
            {
                EntityKey = entityKey,
                FieldKey = fieldKey,
                Label = label,
                Control = string.IsNullOrWhiteSpace(control) ? "text" : control,
                DictCode = string.IsNullOrWhiteSpace(dictCode) ? null : dictCode,
                Sort = 999
            });
            await Db.SaveChangesAsync();
        }
        TempData["Message"] = "字段已注册";
        return Redirect($"/Meta?entity={Uri.EscapeDataString(entityKey)}");
    }
}
