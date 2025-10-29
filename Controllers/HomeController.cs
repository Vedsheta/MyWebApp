using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using MyWebApp.Models;
using MyWebApp.Services;

namespace MyWebApp.Controllers;

public class HomeController : Controller
{
    private readonly ILogger<HomeController> _logger;
    private readonly IBankService _bank;

    public HomeController(ILogger<HomeController> logger, IBankService bank)
    {
        _logger = logger;
        _bank = bank;
    }

    public IActionResult Index()
    {
        var accounts = _bank.GetAll().ToList();
        ViewBag.TotalAccounts = accounts.Count;
        ViewBag.TotalBalance = accounts.Sum(a => a.Balance);
        ViewBag.RecentAccounts = accounts.OrderByDescending(a => a.CreatedAt).Take(5).ToList();
        return View();
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
