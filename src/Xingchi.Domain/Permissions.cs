namespace Xingchi.Domain;

public static class Roles
{
    public const string Admin = "Admin";
    public const string Sales = "Sales";
    public const string Manager = "Manager";
    public const string Finance = "Finance";
    public const string Field = "Field";
}

/// <summary>
/// 后端强制数据权限：可见性 = 角色数据范围 ∩ (显式授权列表 ∪ 创建者)。
/// 前端隐藏仅用于交互，不参与安全判定。
/// </summary>
public static class DataVisibility
{
    public static bool SeesAll(string role) => role is Roles.Admin or Roles.Finance or Roles.Manager;

    public static bool CanSee(string role, string email, string creator, bool explicitlyGranted)
    {
        if (SeesAll(role)) return true;
        return string.Equals(creator, email, StringComparison.OrdinalIgnoreCase) || explicitlyGranted;
    }

    public static bool CanWrite(string role, string email, string creator)
    {
        if (role == Roles.Admin) return true;
        return string.Equals(creator, email, StringComparison.OrdinalIgnoreCase);
    }

    public static bool CanAudit(string role) => role is Roles.Admin or Roles.Finance or Roles.Manager;
    public static bool CanReverse(string role) => role is Roles.Admin or Roles.Finance;
}
