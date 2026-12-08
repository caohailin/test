using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Xingchi.Api.Services;
using Xingchi.Domain;

namespace Xingchi.Api.Pages.Data;

[Authorize]
public sealed class EditModel : AppPageModel
{
    private readonly DataService _data;

    public string EntityKey { get; set; } = "Project";
    public Guid? Id { get; set; }
    public EntityDef? Definition { get; set; }
    public List<MetaFieldDef> Fields { get; set; } = new();
    public Dictionary<string, List<DictItem>> Dicts { get; set; } = new();

    [BindProperty] public Dictionary<string, string> Form { get; set; } = new();

    public EditModel(AppDbContext db, DataService data) : base(db) => _data = data;

    public async Task OnGetAsync(string? entity, Guid? id)
    {
        EntityKey = string.IsNullOrWhiteSpace(entity) ? "Project" : entity!;
        if (MetaCatalog.Get(EntityKey) is null) EntityKey = "Project";
        Id = id;
        Definition = MetaCatalog.Get(EntityKey);
        Fields = await Db.MetaFields.Where(f => f.EntityKey == EntityKey)
            .Where(f => f.FieldKey != "id" && f.FieldKey != "created_by" &&
                        f.FieldKey != "created_at" && f.FieldKey != "updated_at" &&
                        f.FieldKey != "status_code" && f.FieldKey != "version")
            .OrderBy(f => f.Sort).ToListAsync();
        Dicts = await LoadDictsAsync(Fields.Where(f => !string.IsNullOrWhiteSpace(f.DictCode))
            .Select(f => f.DictCode!));

        var row = id.HasValue ? await _data.GetAsync(EntityKey, id.Value, Role, Email) : null;
        foreach (var field in Fields)
        {
            var value = row?.GetValueOrDefault(field.FieldKey);
            Form[field.FieldKey] = value?.ToString() ?? "";
        }
        if (!id.HasValue && Fields.Any(f => f.FieldKey == "sign_entity_code"))
            Form["sign_entity_code"] = "XC_EXPO";
    }

    public async Task<IActionResult> OnPostAsync(string entity, Guid? id)
    {
        EntityKey = entity;
        var payload = new Dictionary<string, object?>();
        foreach (var (key, value) in Form)
        {
            if (!string.IsNullOrWhiteSpace(value)) payload[key] = value;
        }
        var json = JsonSerializer.SerializeToElement(payload);

        try
        {
            if (id.HasValue)
                await _data.UpdateAsync(EntityKey, id.Value, json, Role, Email, false);
            else
                await _data.CreateAsync(EntityKey, json, Email);
            TempData["Message"] = "保存成功";
        }
        catch (ApiException ex) { TempData["Message"] = ex.Message; }
        return Redirect($"/Data?entity={Uri.EscapeDataString(EntityKey)}");
    }
}
