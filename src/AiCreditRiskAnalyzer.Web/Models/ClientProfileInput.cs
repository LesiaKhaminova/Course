using System.ComponentModel.DataAnnotations;

namespace AiCreditRiskAnalyzer.Models;

public class ClientProfileInput
{
    [Display(Name = "Client Type")]
    [Required]
    public ClientType ClientType { get; set; } = ClientType.Individual;

    [Display(Name = "Age")]
    [Range(18, 70)]
    public int Age { get; set; } = 30;

    [Display(Name = "Job")]
    [Required]
    [MaxLength(50)]
    public string Job { get; set; } = "services";

    [Display(Name = "Marital Status")]
    [Required]
    public MaritalStatus MaritalStatus { get; set; } = MaritalStatus.Single;

    [Display(Name = "Education")]
    [Required]
    public EducationLevel Education { get; set; } = EducationLevel.Bachelor;

    [Display(Name = "Monthly Income ($)")]
    [Range(500, 10000)]
    public decimal MonthlyIncome { get; set; } = 2500m;

    [Display(Name = "Existing Loans")]
    [Required]
    public ExistingLoans ExistingLoans { get; set; } = ExistingLoans.None;

    [Display(Name = "Credit Amount ($)")]
    [Range(1000, 50000)]
    public decimal CreditAmount { get; set; } = 12000m;

    [Display(Name = "Credit Term (months)")]
    [Range(6, 60)]
    public int CreditTermMonths { get; set; } = 24;

    [Display(Name = "Contact History (previous contacts)")]
    [Range(0, 30)]
    public int ContactHistory { get; set; } = 1;

    [Display(Name = "Demo Mode")]
    public bool DemoMode { get; set; } = true;

    [Display(Name = "Customer Internal Note")]
    [MaxLength(120)]
    public string? Note { get; set; }
}
