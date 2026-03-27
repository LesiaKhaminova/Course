using AiCreditRiskAnalyzer.Models;

namespace AiCreditRiskAnalyzer.Data.Entities;

/// <summary>
/// Зберігає результат кредитного аудиту, пов'язаного з профілем клієнта.
/// </summary>
public class AuditResultEntity
{
    public int Id { get; set; }

    // Зовнішній ключ до ClientProfileEntity
    public int ClientProfileId { get; set; }
    public ClientProfileEntity ClientProfile { get; set; } = null!;

    public bool Approved { get; set; }
    public float ApprovalProbability { get; set; }
    public float Score { get; set; }
    public RiskLevel RiskLevel { get; set; }

    /// <summary>Режим роботи: "Demo" або "ML.NET".</summary>
    public string Mode { get; set; } = string.Empty;

    /// <summary>Час аудиту у UTC. Зберігається як DateTime для сумісності з SQLite.</summary>
    public DateTime Timestamp { get; set; }

    /// <summary>
    /// Список впливу параметрів, серіалізований у JSON.
    /// Десеріалізується в List&lt;FeatureImpact&gt; за потреби.
    /// </summary>
    public string FeatureImpactsJson { get; set; } = "[]";

    /// <summary>Попередження під час аудиту (якщо є).</summary>
    public string? Warning { get; set; }
}
