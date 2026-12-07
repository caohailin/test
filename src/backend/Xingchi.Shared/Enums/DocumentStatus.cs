namespace Xingchi.Shared.Enums;

/// <summary>
/// 单据统一状态机：草稿 → 已提交 → 审核中 → 已生效；反审核统一回到草稿（BR-5-03 / BR-5-04）。
/// </summary>
public static class DocumentStatus
{
    public const string Draft = "DRAFT";
    public const string Submitted = "SUBMITTED";
    public const string Reviewing = "REVIEWING";
    public const string Effective = "EFFECTIVE";

    public static readonly string[] All = { Draft, Submitted, Reviewing, Effective };

    /// <summary>合法流转：key = 前置状态，value = 允许的目标状态集合。</summary>
    public static readonly IReadOnlyDictionary<string, string[]> Transitions =
        new Dictionary<string, string[]>
        {
            [Draft] = new[] { Submitted },
            [Submitted] = new[] { Reviewing, Draft },
            [Reviewing] = new[] { Effective, Draft },
            [Effective] = new[] { Draft } // 反审核唯一出口
        };

    public static bool CanTransition(string from, string to) =>
        Transitions.TryGetValue(from, out var targets) && targets.Contains(to);
}
