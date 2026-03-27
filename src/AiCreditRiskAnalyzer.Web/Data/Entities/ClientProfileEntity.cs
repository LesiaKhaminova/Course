using AiCreditRiskAnalyzer.Models;

namespace AiCreditRiskAnalyzer.Data.Entities;

/// <summary>
/// Зберігає профіль клієнта, що подається на кредитний аудит.
/// </summary>
public class ClientProfileEntity
{
    public int Id { get; set; }

    public ClientType ClientType { get; set; }
    public int Age { get; set; }
    public string Job { get; set; } = string.Empty;
    public MaritalStatus MaritalStatus { get; set; }
    public EducationLevel Education { get; set; }
    public decimal MonthlyIncome { get; set; }
    public ExistingLoans ExistingLoans { get; set; }
    public decimal CreditAmount { get; set; }
    public int CreditTermMonths { get; set; }
    public int ContactHistory { get; set; }
    public string? Note { get; set; }

    // Навігаційна властивість (один клієнт — один результат аудиту)
    public AuditResultEntity? AuditResult { get; set; }
}
