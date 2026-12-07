namespace Xingchi.Domain.Services;

/// <summary>
/// 独立编号服务：业务代码不得自行拼接编号（BR-4-16 / BR-4-17 / BR-4-18）。
/// </summary>
public interface INumberService
{
    /// <summary>
    /// 按"单据类型 + 日期 + 序列"生成全局唯一编号，如 HT-20260601-0001。
    /// 创建时一次性分配，不回收、不复用。
    /// </summary>
    Task<string> NextAsync(string documentType, CancellationToken cancellationToken = default);
}
