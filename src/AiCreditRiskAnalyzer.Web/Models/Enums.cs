namespace AiCreditRiskAnalyzer.Models;

public enum ClientType
{
    Individual = 0,
    Entrepreneur = 1,
    Corporate = 2
}

public enum MaritalStatus
{
    Single = 0,
    Married = 1,
    Divorced = 2
}

public enum EducationLevel
{
    Secondary = 0,
    Bachelor = 1,
    Master = 2,
    PhD = 3
}

public enum ExistingLoans
{
    None = 0,
    OneToTwo = 1,
    ThreePlus = 2
}

public enum RiskLevel
{
    Low = 0,
    Medium = 1,
    High = 2
}
