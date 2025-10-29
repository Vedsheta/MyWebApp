using System;
using Microsoft.AspNetCore.Mvc;
using MyWebApp.Models;
using MyWebApp.Services;

namespace MyWebApp.Controllers
{
    public class BankController : Controller
    {
        private readonly IBankService _bank;

        public BankController(IBankService bank)
        {
            _bank = bank;
        }

        public IActionResult Index()
        {
            var accounts = _bank.GetAll();
            return View(accounts);
        }

        public IActionResult Create() => View();

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(string ownerName, decimal initialDeposit = 0)
        {
            if (string.IsNullOrWhiteSpace(ownerName))
            {
                ModelState.AddModelError("OwnerName", "Owner name is required.");
                return View();
            }

            var acc = _bank.Create(ownerName.Trim(), initialDeposit);
            return RedirectToAction(nameof(Details), new { id = acc.Id });
        }

        public IActionResult Details(Guid id)
        {
            var acc = _bank.Get(id);
            if (acc == null) return NotFound();
            ViewBag.Transactions = _bank.GetTransactions(id);
            ViewBag.Accounts = _bank.GetAll();
            return View(acc);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Deposit(Guid accountId, decimal amount, string? description)
        {
            _bank.Deposit(accountId, amount, description);
            return RedirectToAction(nameof(Details), new { id = accountId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Withdraw(Guid accountId, decimal amount, string? description)
        {
            var ok = _bank.Withdraw(accountId, amount, description);
            if (!ok)
            {
                TempData["Error"] = "Insufficient funds or invalid request.";
            }
            return RedirectToAction(nameof(Details), new { id = accountId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Transfer(Guid fromAccountId, Guid toAccountId, decimal amount, string? description)
        {
            var ok = _bank.Transfer(fromAccountId, toAccountId, amount, description);
            if (!ok) TempData["Error"] = "Transfer failed (check balances and accounts).";
            return RedirectToAction(nameof(Details), new { id = fromAccountId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Delete(Guid id)
        {
            var ok = _bank.Delete(id);
            if (!ok)
            {
                TempData["Error"] = "Delete failed (account may not exist or is in use).";
            }
            return RedirectToAction(nameof(Index));
        }
    }
}
