using AiCreditRiskAnalyzer.Data;
using AiCreditRiskAnalyzer.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// ─── MVC ───────────────────────────────────────────────────────────────────
builder.Services.AddControllersWithViews();

// ─── Session (для збереження останнього результату між сторінками) ──────────
builder.Services.AddSession(options =>
{
    options.Cookie.Name     = ".AiCreditRiskAnalyzer.Session";
    options.IdleTimeout     = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

// ─── Entity Framework Core + SQLite ─────────────────────────────────────────
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")
                      ?? "Data Source=Data/credit_audit.db"));

// ─── Сервіси застосунку ──────────────────────────────────────────────────────
builder.Services.AddSingleton<IAppPaths, AppPaths>();
builder.Services.AddSingleton<IFeatureImpactService, FeatureImpactService>();

// CreditAuditService — Singleton для кешування ML-моделі.
// Доступ до БД здійснюється через IServiceScopeFactory всередині сервісу.
builder.Services.AddSingleton<ICreditAuditService, CreditAuditService>();

// ─── Build ───────────────────────────────────────────────────────────────────
var app = builder.Build();

// ─── Автоматичне створення/оновлення схеми БД при запуску ───────────────────
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    // EnsureCreated() створює БД і таблиці, якщо вони ще не існують.
    // Для production слід замінити на db.Database.Migrate().
    db.Database.EnsureCreated();
}

// ─── Middleware ───────────────────────────────────────────────────────────────
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseSession();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
