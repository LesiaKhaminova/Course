using Microsoft.AspNetCore.Mvc;

namespace AiCreditRiskAnalyzer.Controllers;

public class HomeController : Controller
{
    public IActionResult Index() => View();

    [HttpGet]
    public IActionResult About() => View();
}
