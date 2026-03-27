using System.Globalization;
using System.Text.Json;
using AiCreditRiskAnalyzer.Data;
using AiCreditRiskAnalyzer.Data.Entities;
using AiCreditRiskAnalyzer.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.ML;
using Microsoft.ML.Data;

namespace AiCreditRiskAnalyzer.Services;

public interface ICreditAuditService
{
    CreditAuditOutcome RunAudit(ClientProfileInput input);
}

public record CreditAuditOutcome(AuditResult Result, string Mode, string? Warning);

/// <summary>
/// Singleton-сервіс кредитного аудиту.
/// Реєструється як Singleton для кешування ML-моделі.
/// Для запису до БД використовує IServiceScopeFactory (щоб уникнути
/// конфлікту між Singleton і Scoped-контекстом EF Core).
/// </summary>
public class CreditAuditService : ICreditAuditService
{
    private readonly IConfiguration _config;
    private readonly IAppPaths _paths;
    private readonly IFeatureImpactService _impactService;
    private readonly IServiceScopeFactory _scopeFactory;

    // ML-модель кешується в пам'яті (lock для потокобезпеки)
    private readonly object _mlLock = new();
    private MLContext? _ml;
    private ITransformer? _model;
    private PredictionEngine<CreditModelInput, CreditModelOutput>? _predEngine;

    private static readonly JsonSerializerOptions JsonOpts =
        new(JsonSerializerDefaults.Web) { WriteIndented = false };

    public CreditAuditService(
        IConfiguration config,
        IAppPaths paths,
        IFeatureImpactService impactService,
        IServiceScopeFactory scopeFactory)
    {
        _config = config;
        _paths = paths;
        _impactService = impactService;
        _scopeFactory = scopeFactory;
    }

    public CreditAuditOutcome RunAudit(ClientProfileInput input)
    {
        var demoMode = input.DemoMode;

        AuditResult result;
        string mode;
        string? warning = null;

        if (demoMode)
        {
            (result, mode) = RunDemo(input);
        }
        else
        {
            var modelPath = _paths.ModelPath;
            if (!File.Exists(modelPath))
            {
                warning = $"ML model file was not found at '{modelPath}'. Falling back to Demo Mode.";
                (result, mode) = RunDemo(input);
            }
            else
            {
                try
                {
                    (result, mode) = RunMlNet(input, modelPath);
                }
                catch (Exception ex)
                {
                    warning = $"ML prediction failed: {ex.Message}. Falling back to Demo Mode.";
                    (result, mode) = RunDemo(input);
                }
            }
        }

        // Зберігаємо до бази даних (через окремий Scope)
        SaveToDatabaseSafe(input, result, mode, warning);

        // Додатково зберігаємо CSV-лог
        AppendAuditLogSafe(input, result, mode);

        return new CreditAuditOutcome(result, mode, warning);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Збереження до SQLite через EF Core
    // ─────────────────────────────────────────────────────────────────────────

    private void SaveToDatabaseSafe(ClientProfileInput input, AuditResult result, string mode, string? warning)
    {
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            // 1. Зберігаємо профіль клієнта
            var profileEntity = new ClientProfileEntity
            {
                ClientType    = input.ClientType,
                Age           = input.Age,
                Job           = input.Job,
                MaritalStatus = input.MaritalStatus,
                Education     = input.Education,
                MonthlyIncome = input.MonthlyIncome,
                ExistingLoans = input.ExistingLoans,
                CreditAmount  = input.CreditAmount,
                CreditTermMonths = input.CreditTermMonths,
                ContactHistory   = input.ContactHistory,
                Note          = input.Note
            };
            db.ClientProfiles.Add(profileEntity);
            db.SaveChanges(); // генерує Id профілю

            // 2. Зберігаємо результат аудиту
            var impactsJson = JsonSerializer.Serialize(result.FeatureImpacts, JsonOpts);

            var auditEntity = new AuditResultEntity
            {
                ClientProfileId     = profileEntity.Id,
                Approved            = result.Approved,
                ApprovalProbability = result.ApprovalProbability,
                Score               = result.Score,
                RiskLevel           = result.RiskLevel,
                Mode                = mode,
                Timestamp           = result.Timestamp.UtcDateTime,
                FeatureImpactsJson  = impactsJson,
                Warning             = warning
            };
            db.AuditResults.Add(auditEntity);
            db.SaveChanges();
        }
        catch
        {
            // Помилка збереження до БД не повинна переривати потік аудиту
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Демо-режим (детерміністичний скоринг без ML-моделі)
    // ─────────────────────────────────────────────────────────────────────────

    private (AuditResult result, string mode) RunDemo(ClientProfileInput input)
    {
        var impacts = _impactService.BuildFeatureImpacts(input);
        var risk    = _impactService.DetermineRiskLevel(input);

        var avg      = (float)impacts.Average(x => x.RiskWeight);
        var baseProb = 1.0f - avg;

        var hc = new HashCode();
        hc.Add(input.Age);
        hc.Add(input.Job);
        hc.Add(input.MonthlyIncome);
        hc.Add(input.CreditAmount);
        hc.Add(input.CreditTermMonths);
        hc.Add(input.MaritalStatus);
        hc.Add(input.Education);
        hc.Add(input.ExistingLoans);

        var seed   = hc.ToHashCode();
        var jitter = (seed % 17 - 8) / 400f;
        var prob   = Math.Clamp(baseProb + jitter, 0.03f, 0.97f);

        return (
            new AuditResult
            {
                Approved            = prob >= 0.55f,
                ApprovalProbability = prob,
                Score               = prob,
                RiskLevel           = risk,
                Timestamp           = DateTimeOffset.UtcNow,
                FeatureImpacts      = impacts
            },
            "Demo");
    }

    // ─────────────────────────────────────────────────────────────────────────
    // ML.NET-режим (реальна навчена модель)
    // ─────────────────────────────────────────────────────────────────────────

    private (AuditResult result, string mode) RunMlNet(ClientProfileInput input, string modelPath)
    {
        EnsureModelLoaded(modelPath);

        if (_predEngine is null)
            throw new InvalidOperationException("Prediction engine was not initialized.");

        var impacts = _impactService.BuildFeatureImpacts(input);
        var risk    = _impactService.DetermineRiskLevel(input);

        var pred = _predEngine.Predict(CreditModelInput.From(input));
        var prob = Math.Clamp(pred.Probability, 0.0f, 1.0f);

        return (
            new AuditResult
            {
                Approved            = pred.PredictedLabel,
                ApprovalProbability = prob,
                Score               = pred.Score,
                RiskLevel           = risk,
                Timestamp           = DateTimeOffset.UtcNow,
                FeatureImpacts      = impacts
            },
            "ML.NET");
    }

    private void EnsureModelLoaded(string modelPath)
    {
        if (_predEngine != null) return;

        lock (_mlLock)
        {
            if (_predEngine != null) return;
            _ml ??= new MLContext(seed: 42);
            using var fs = File.OpenRead(modelPath);
            _model      = _ml.Model.Load(fs, out _);
            _predEngine = _ml.Model.CreatePredictionEngine<CreditModelInput, CreditModelOutput>(_model);
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    // CSV-лог (допоміжний, для відлагодження)
    // ─────────────────────────────────────────────────────────────────────────

    private void AppendAuditLogSafe(ClientProfileInput input, AuditResult result, string mode)
    {
        try
        {
            var logPath = _paths.AuditLogPath;
            Directory.CreateDirectory(Path.GetDirectoryName(logPath)!);

            const string header =
                "TimestampUtc,Mode,Approved,Probability,Age,Job,Marital,Education," +
                "ClientType,MonthlyIncome,CreditAmount,CreditTermMonths,ExistingLoans,ContactHistory";

            var line = string.Join(",",
                Escape(result.Timestamp.UtcDateTime.ToString("O", CultureInfo.InvariantCulture)),
                Escape(mode),
                Escape(result.Approved ? "1" : "0"),
                Escape(result.ApprovalProbability.ToString("0.000", CultureInfo.InvariantCulture)),
                Escape(input.Age.ToString(CultureInfo.InvariantCulture)),
                Escape(input.Job),
                Escape(input.MaritalStatus.ToString()),
                Escape(input.Education.ToString()),
                Escape(input.ClientType.ToString()),
                Escape(input.MonthlyIncome.ToString(CultureInfo.InvariantCulture)),
                Escape(input.CreditAmount.ToString(CultureInfo.InvariantCulture)),
                Escape(input.CreditTermMonths.ToString(CultureInfo.InvariantCulture)),
                Escape(input.ExistingLoans.ToString()),
                Escape(input.ContactHistory.ToString(CultureInfo.InvariantCulture)));

            var writeHeader = !File.Exists(logPath);
            using var sw = new StreamWriter(logPath, append: true);
            if (writeHeader) sw.WriteLine(header);
            sw.WriteLine(line);
        }
        catch
        {
            // Логування ніколи не повинно ламати основний потік
        }
    }

    private static string Escape(string value)
    {
        if (value.Contains(',') || value.Contains('"') || value.Contains('\n') || value.Contains('\r'))
            return '"' + value.Replace("\"", "\"\"") + '"';
        return value;
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Внутрішні класи для ML.NET
    // ─────────────────────────────────────────────────────────────────────────

    private class CreditModelInput
    {
        [LoadColumn(0)] public float Age { get; set; }
        [LoadColumn(1)] public string Job { get; set; } = "";
        [LoadColumn(2)] public string MaritalStatus { get; set; } = "";
        [LoadColumn(3)] public string Education { get; set; } = "";
        [LoadColumn(4)] public float MonthlyIncome { get; set; }
        [LoadColumn(5)] public string ExistingLoans { get; set; } = "";
        [LoadColumn(6)] public float CreditAmount { get; set; }
        [LoadColumn(7)] public float CreditTermMonths { get; set; }
        [LoadColumn(8)] public float ContactHistory { get; set; }
        [LoadColumn(9)] public string ClientType { get; set; } = "";

        public static CreditModelInput From(ClientProfileInput input) => new()
        {
            Age            = input.Age,
            Job            = input.Job,
            MaritalStatus  = input.MaritalStatus.ToString(),
            Education      = input.Education.ToString(),
            MonthlyIncome  = (float)input.MonthlyIncome,
            ExistingLoans  = input.ExistingLoans.ToString(),
            CreditAmount   = (float)input.CreditAmount,
            CreditTermMonths = input.CreditTermMonths,
            ContactHistory = input.ContactHistory,
            ClientType     = input.ClientType.ToString()
        };
    }

    private class CreditModelOutput
    {
        [ColumnName("PredictedLabel")] public bool PredictedLabel { get; set; }
        public float Probability { get; set; }
        public float Score { get; set; }
    }
}
