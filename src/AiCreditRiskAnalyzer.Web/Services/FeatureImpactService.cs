using AiCreditRiskAnalyzer.Models;

namespace AiCreditRiskAnalyzer.Services;

public interface IFeatureImpactService
{
    IReadOnlyList<FeatureImpact> BuildFeatureImpacts(ClientProfileInput input);
    RiskLevel DetermineRiskLevel(ClientProfileInput input);
}

public class FeatureImpactService : IFeatureImpactService
{
    public IReadOnlyList<FeatureImpact> BuildFeatureImpacts(ClientProfileInput input)
    {
        var impacts = new List<FeatureImpact>();

        var dti = (input.MonthlyIncome <= 0m) ? 99m : (input.CreditAmount / (input.MonthlyIncome * Math.Max(1, input.CreditTermMonths / 12m)));
        impacts.Add(Make("Debt-to-Income Proxy", $"{dti:0.00}",
            riskWeight: Clamp01(dti / 3.0m),
            positiveIfLower: true));

        impacts.Add(Make("Age", input.Age.ToString(),
            riskWeight: input.Age < 23 ? 0.75m : input.Age > 60 ? 0.55m : 0.25m,
            positiveIfLower: false));

        impacts.Add(Make("Monthly Income", $"${input.MonthlyIncome:0}",
            riskWeight: input.MonthlyIncome < 1200m ? 0.85m : input.MonthlyIncome < 2500m ? 0.55m : 0.20m,
            positiveIfLower: false));

        impacts.Add(Make("Credit Amount", $"${input.CreditAmount:0}",
            riskWeight: input.CreditAmount > 35000m ? 0.80m : input.CreditAmount > 20000m ? 0.55m : 0.25m,
            positiveIfLower: true));

        impacts.Add(Make("Credit Term", $"{input.CreditTermMonths} months",
            riskWeight: input.CreditTermMonths > 48 ? 0.70m : input.CreditTermMonths > 24 ? 0.45m : 0.25m,
            positiveIfLower: true));

        impacts.Add(new FeatureImpact(
            "Existing Loans",
            input.ExistingLoans.ToString(),
            input.ExistingLoans switch
            {
                ExistingLoans.None => 0.15m,
                ExistingLoans.OneToTwo => 0.55m,
                ExistingLoans.ThreePlus => 0.85m,
                _ => 0.50m
            },
            input.ExistingLoans == ExistingLoans.None ? "Positive" : input.ExistingLoans == ExistingLoans.OneToTwo ? "Neutral" : "Critical"));

        impacts.Add(new FeatureImpact(
            "Contact History",
            input.ContactHistory.ToString(),
            input.ContactHistory >= 8 ? 0.75m : input.ContactHistory >= 3 ? 0.45m : 0.25m,
            input.ContactHistory >= 8 ? "Neutral" : "Positive"));

        return impacts;
    }

    public RiskLevel DetermineRiskLevel(ClientProfileInput input)
    {
        var impacts = BuildFeatureImpacts(input);
        var avg = impacts.Average(x => x.RiskWeight);

        if (avg >= 0.66m) return RiskLevel.High;
        if (avg >= 0.40m) return RiskLevel.Medium;
        return RiskLevel.Low;
    }

    private static FeatureImpact Make(string param, string value, decimal riskWeight, bool positiveIfLower)
    {
        riskWeight = Clamp01(riskWeight);
        var impact = riskWeight >= 0.75m ? "Critical" : riskWeight >= 0.50m ? "Neutral" : "Positive";
        if (positiveIfLower)
        {
            impact = riskWeight >= 0.75m ? "Critical" : riskWeight >= 0.50m ? "Neutral" : "Positive";
        }
        return new FeatureImpact(param, value, riskWeight, impact);
    }

    private static decimal Clamp01(decimal v) => v < 0m ? 0m : v > 1m ? 1m : v;
}
