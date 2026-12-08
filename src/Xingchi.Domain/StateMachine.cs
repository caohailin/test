namespace Xingchi.Domain;

public static class DocStatus
{
    public const string Draft = "DRAFT";
    public const string Submitted = "SUBMITTED";
    public const string InReview = "IN_REVIEW";
    public const string Effective = "EFFECTIVE";
    public const string Void = "VOID";
}

/// <summary>全系统统一单据状态机。反审核统一回到草稿，非法跃迁由后端拒绝。</summary>
public static class StateMachine
{
    private static readonly Dictionary<(string From, string Action), string> Transitions = new()
    {
        [(DocStatus.Draft, "submit")] = DocStatus.Submitted,
        [(DocStatus.Submitted, "audit_submit")] = DocStatus.InReview,
        [(DocStatus.InReview, "audit_approve")] = DocStatus.Effective,
        [(DocStatus.InReview, "audit_reject")] = DocStatus.Draft,
        [(DocStatus.Effective, "reverse_audit")] = DocStatus.Draft,
        [(DocStatus.Effective, "void")] = DocStatus.Void
    };

    public static bool TryTransition(string from, string action, out string to)
        => Transitions.TryGetValue((from, action), out to!);

    public static string Risk(string action) => action switch
    {
        "reverse_audit" or "void" or "delete" or "amount_change" => "high",
        "submit" or "audit_submit" or "audit_approve" or "audit_reject" => "medium",
        _ => "low"
    };

    public static bool IsHighRisk(string action) => Risk(action) == "high";
    public static bool RequiresConfirm(string action) => IsHighRisk(action);
}
