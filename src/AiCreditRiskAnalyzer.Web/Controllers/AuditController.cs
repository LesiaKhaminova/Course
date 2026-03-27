using AiCreditRiskAnalyzer.Data;
using AiCreditRiskAnalyzer.Models;
using AiCreditRiskAnalyzer.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AiCreditRiskAnalyzer.Controllers;

public class AuditController : Controller
{
    private const string SessionInputKey   = "LastInput";
    private const string SessionOutcomeKey = "LastOutcome";

    private readonly ICreditAuditService _audit;
    private readonly AppDbContext _db;
    private readonly IConfiguration _config;

    public AuditController(ICreditAuditService audit, AppDbContext db, IConfiguration config)
    {
        _audit  = audit;
        _db     = db;
        _config = config;
    }

    // ─────────────────────────────────────────────────────────────────────────
    // GET /Audit — форма введення профілю клієнта
    // ─────────────────────────────────────────────────────────────────────────

    [HttpGet]
    public IActionResult Index()
    {
        var input = HttpContext.Session.GetJson<ClientProfileInput>(SessionInputKey) ??
            new ClientProfileInput
            {
                DemoMode = bool.TryParse(_config["App:DemoMode"], out var dm) ? dm : true
            };
        return View(input);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // POST /Audit/Run — запуск аудиту
    // ─────────────────────────────────────────────────────────────────────────

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Run(ClientProfileInput input)
    {
        if (!ModelState.IsValid)
            return View("Index", input);

        var outcome = _audit.RunAudit(input);

        HttpContext.Session.SetJson(SessionInputKey,   input);
        HttpContext.Session.SetJson(SessionOutcomeKey, outcome);

        if (!string.IsNullOrWhiteSpace(outcome.Warning))
            TempData["Warning"] = outcome.Warning;

        return RedirectToAction(nameof(Result));
    }

    // ─────────────────────────────────────────────────────────────────────────
    // GET /Audit/Result — відображення результату аудиту
    // ─────────────────────────────────────────────────────────────────────────

    [HttpGet]
    public IActionResult Result()
    {
        var input   = HttpContext.Session.GetJson<ClientProfileInput>(SessionInputKey);
        var outcome = HttpContext.Session.GetJson<CreditAuditOutcome>(SessionOutcomeKey);

        if (input is null || outcome is null)
            return RedirectToAction(nameof(Index));

        var vm = new AuditResultViewModel
        {
            Input     = input,
            Result    = outcome.Result,
            ModelMode = outcome.Mode
        };

        ViewBag.Warning = TempData["Warning"] as string;
        return View(vm);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // GET /Audit/History — перегляд історії аудитів з БД
    // ─────────────────────────────────────────────────────────────────────────

    [HttpGet]
    public IActionResult History(string filter = "all", int pageNum = 1)
    {
        const int pageSize = 20;

        // Базовий запит з підвантаженням профілю клієнта (Include)
        var query = _db.AuditResults
            .Include(r => r.ClientProfile)
            .AsNoTracking();

        // Фільтрація за рішенням
        query = filter switch
        {
            "approved" => query.Where(r => r.Approved),
            "rejected" => query.Where(r => !r.Approved),
            _          => query
        };

        var totalCount = query.Count();

        var items = query
            .OrderByDescending(r => r.Timestamp)
            .Skip((pageNum - 1) * pageSize)
            .Take(pageSize)
            .Select(r => new AuditHistoryItemViewModel
            {
                Id                  = r.Id,
                Timestamp           = r.Timestamp,
                Approved            = r.Approved,
                ApprovalProbability = r.ApprovalProbability,
                RiskLevel           = r.RiskLevel,
                Mode                = r.Mode,
                Warning             = r.Warning,

                Age              = r.ClientProfile.Age,
                Job              = r.ClientProfile.Job,
                ClientType       = r.ClientProfile.ClientType,
                MaritalStatus    = r.ClientProfile.MaritalStatus,
                Education        = r.ClientProfile.Education,
                MonthlyIncome    = r.ClientProfile.MonthlyIncome,
                ExistingLoans    = r.ClientProfile.ExistingLoans,
                CreditAmount     = r.ClientProfile.CreditAmount,
                CreditTermMonths = r.ClientProfile.CreditTermMonths,
                ContactHistory   = r.ClientProfile.ContactHistory,
                Note             = r.ClientProfile.Note
            })
            .ToList();

        // Зведена статистика (завжди по всій таблиці, без фільтрів)
        var allResults = _db.AuditResults.AsNoTracking();
        var totalAll      = allResults.Count();
        var approvedAll   = allResults.Count(r => r.Approved);
        var avgProbAll    = totalAll > 0
            ? allResults.Average(r => (double)r.ApprovalProbability) * 100.0
            : 0.0;

        var vm = new AuditHistoryPageViewModel
        {
            Items                 = items,
            TotalCount            = totalCount,
            ApprovedCount         = allResults.Count(r => r.Approved),
            RejectedCount         = totalAll - approvedAll,
            AverageProbabilityPct = Math.Round(avgProbAll, 1),
            Filter                = filter
        };

        ViewBag.Page      = pageNum;
        ViewBag.PageSize  = pageSize;
        ViewBag.TotalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

        return View(vm);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // POST /Audit/Delete/{id} — видалення запису аудиту
    // ─────────────────────────────────────────────────────────────────────────

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Delete(int id, string filter = "all", int pageNum = 1)
    {
        // Видаляємо профіль клієнта — завдяки Cascade результат видалиться автоматично
        var profile = _db.ClientProfiles.Find(id);
        if (profile is not null)
        {
            _db.ClientProfiles.Remove(profile);
            _db.SaveChanges();
            TempData["SuccessMessage"] = $"Audit #{id} successfully deleted.";
        }

        return RedirectToAction(nameof(History), new { filter, pageNum });
    }

    // ─────────────────────────────────────────────────────────────────────────
    // POST /Audit/ClearAll — очищення всієї історії
    // ─────────────────────────────────────────────────────────────────────────

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult ClearAll()
    {
        _db.AuditResults.RemoveRange(_db.AuditResults);
        _db.ClientProfiles.RemoveRange(_db.ClientProfiles);
        _db.SaveChanges();
        TempData["SuccessMessage"] = "All audit history has been cleared.";
        return RedirectToAction(nameof(History));
    }
}
