using System;
using System.Collections.Generic;
using MyWebApp.Models;

namespace MyWebApp.Services
{
    public interface IBankService
    {
        IEnumerable<Account> GetAll();
        Account? Get(Guid id);
        Account Create(string ownerName, decimal initialDeposit);
        bool Deposit(Guid accountId, decimal amount, string? description = null);
        bool Withdraw(Guid accountId, decimal amount, string? description = null);
        bool Transfer(Guid fromAccountId, Guid toAccountId, decimal amount, string? description = null);
        IEnumerable<Transaction> GetTransactions(Guid accountId);
        bool Delete(Guid accountId);
    }
}
