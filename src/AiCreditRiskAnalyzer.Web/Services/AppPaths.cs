namespace AiCreditRiskAnalyzer.Services;

public interface IAppPaths
{
    string ModelPath { get; }
    string TrainingDataPath { get; }
    string AuditLogPath { get; }
    string Resolve(string relativePath);
}

public class AppPaths : IAppPaths
{
    private readonly IWebHostEnvironment _env;
    private readonly IConfiguration _config;

    public AppPaths(IWebHostEnvironment env, IConfiguration config)
    {
        _env = env;
        _config = config;
    }

    public string ModelPath => Resolve(_config["App:ModelPath"] ?? "MLModels/credit_model.zip");
    public string TrainingDataPath => Resolve(_config["App:TrainingDataPath"] ?? "Data/bank_marketing_enriched.csv");
    public string AuditLogPath => Resolve(_config["App:AuditLogPath"] ?? "Data/audit_log.csv");

    public string Resolve(string relativePath)
        => Path.Combine(_env.ContentRootPath, relativePath.Replace('/', Path.DirectorySeparatorChar));
}
