namespace AiCreditRiskAnalyzer.Models;

public record FeatureImpact(string Parameter, string ClientValue, decimal RiskWeight, string ImpactLevel);

public class AuditResult
{
    public bool Approved { get; init; }
    public float ApprovalProbability { get; init; }
    public float Score { get; init; }
    public RiskLevel RiskLevel { get; init; }
    public DateTimeOffset Timestamp { get; init; } = DateTimeOffset.UtcNow;
    public IReadOnlyList<FeatureImpact> FeatureImpacts { get; init; } = Array.Empty<FeatureImpact>();
}

public class AuditResultViewModel
{
    public required ClientProfileInput Input { get; init; }
    public required AuditResult Result { get; init; }
    public string ModelMode { get; init; } = "Demo";
}

// ──────────────────────────────────────────────────────────────────────────────
// ViewModels для сторінки Історії аудитів
// ──────────────────────────────────────────────────────────────────────────────

/// <summary>
/// Представляє один рядок в таблиці історії аудитів.
/// </summary>
public class AuditHistoryItemViewModel
{
    public int Id { get; init; }
    public DateTime Timestamp { get; init; }

    // Результат
    public bool Approved { get; init; }
    public float ApprovalProbability { get; init; }
    public RiskLevel RiskLevel { get; init; }
    public string Mode { get; init; } = string.Empty;
    public string? Warning { get; init; }

    // Профіль клієнта
    public int Age { get; init; }
    public string Job { get; init; } = string.Empty;
    public ClientType ClientType { get; init; }
    public MaritalStatus MaritalStatus { get; init; }
    public EducationLevel Education { get; init; }
    public decimal MonthlyIncome { get; init; }
    public ExistingLoans ExistingLoans { get; init; }
    public decimal CreditAmount { get; init; }
    public int CreditTermMonths { get; init; }
    public int ContactHistory { get; init; }
    public string? Note { get; init; }
}

/// <summary>
/// ViewModel для всієї сторінки Історії (таблиця + зведена статистика).
/// </summary>
public class AuditHistoryPageViewModel
{
    public IReadOnlyList<AuditHistoryItemViewModel> Items { get; init; } = Array.Empty<AuditHistoryItemViewModel>();
    public int TotalCount { get; init; }
    public int ApprovedCount { get; init; }
    public int RejectedCount { get; init; }
    public double AverageProbabilityPct { get; init; }
    public string Filter { get; init; } = "all";
}
