using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using MyWebApp.Models;

namespace MyWebApp.Services
{
    public class BankService : IBankService
    {
        private readonly ConcurrentDictionary<Guid, Account> _accounts = new();
        private readonly ConcurrentDictionary<Guid, List<Transaction>> _ledger = new();

        public BankService()
        {
            // seed with a sample account
            var a = Create("Sample User", 1000m);
            _ = Create("Alice", 500m);
            _ = Create("Bob", 250m);
        }

        public Account Create(string ownerName, decimal initialDeposit)
        {
            var acc = new Account
            {
                OwnerName = ownerName,
                Balance = Math.Round(initialDeposit, 2)
            };

            if (!_accounts.TryAdd(acc.Id, acc))
                throw new InvalidOperationException("Could not create account");

            var tx = new Transaction
            {
                Type = TransactionType.Deposit,
                Amount = acc.Balance,
                Description = "Initial deposit",
                BalanceAfter = acc.Balance,
                ToAccountId = acc.Id
            };

            _ledger[acc.Id] = new List<Transaction> { tx };

            return acc;
        }

        public IEnumerable<Account> GetAll() => _accounts.Values.OrderBy(a => a.OwnerName);

        public Account? Get(Guid id)
        {
            _accounts.TryGetValue(id, out var acc);
            return acc;
        }

        public IEnumerable<Transaction> GetTransactions(Guid accountId)
        {
            if (_ledger.TryGetValue(accountId, out var list))
                return list.OrderByDescending(t => t.Date);
            return Enumerable.Empty<Transaction>();
        }

        public bool Deposit(Guid accountId, decimal amount, string? description = null)
        {
            if (amount <= 0) return false;
            if (!_accounts.TryGetValue(accountId, out var acc)) return false;

            lock (GetLockObj(accountId))
            {
                acc.Balance = Math.Round(acc.Balance + amount, 2);
                var tx = new Transaction
                {
                    Type = TransactionType.Deposit,
                    Amount = amount,
                    Description = description,
                    BalanceAfter = acc.Balance,
                    ToAccountId = accountId
                };
                _ledger.GetOrAdd(accountId, _ => new List<Transaction>()).Add(tx);
                return true;
            }
        }

        public bool Withdraw(Guid accountId, decimal amount, string? description = null)
        {
            if (amount <= 0) return false;
            if (!_accounts.TryGetValue(accountId, out var acc)) return false;

            lock (GetLockObj(accountId))
            {
                if (acc.Balance < amount) return false;
                acc.Balance = Math.Round(acc.Balance - amount, 2);
                var tx = new Transaction
                {
                    Type = TransactionType.Withdrawal,
                    Amount = amount,
                    Description = description,
                    BalanceAfter = acc.Balance,
                    FromAccountId = accountId
                };
                _ledger.GetOrAdd(accountId, _ => new List<Transaction>()).Add(tx);
                return true;
            }
        }

        public bool Transfer(Guid fromAccountId, Guid toAccountId, decimal amount, string? description = null)
        {
            if (amount <= 0) return false;
            if (fromAccountId == toAccountId) return false;
            if (!_accounts.TryGetValue(fromAccountId, out var from)) return false;
            if (!_accounts.TryGetValue(toAccountId, out var to)) return false;

            // Lock ordering to avoid deadlocks: compare GUIDs
            var first = fromAccountId.CompareTo(toAccountId) < 0 ? fromAccountId : toAccountId;
            var second = first == fromAccountId ? toAccountId : fromAccountId;

            lock (GetLockObj(first))
            {
                lock (GetLockObj(second))
                {
                    if (from.Balance < amount) return false;
                    from.Balance = Math.Round(from.Balance - amount, 2);
                    to.Balance = Math.Round(to.Balance + amount, 2);

                    var txFrom = new Transaction
                    {
                        Type = TransactionType.Transfer,
                        Amount = amount,
                        Description = description,
                        BalanceAfter = from.Balance,
                        FromAccountId = fromAccountId,
                        ToAccountId = toAccountId
                    };
                    var txTo = new Transaction
                    {
                        Type = TransactionType.Transfer,
                        Amount = amount,
                        Description = description,
                        BalanceAfter = to.Balance,
                        FromAccountId = fromAccountId,
                        ToAccountId = toAccountId
                    };

                    _ledger.GetOrAdd(fromAccountId, _ => new List<Transaction>()).Add(txFrom);
                    _ledger.GetOrAdd(toAccountId, _ => new List<Transaction>()).Add(txTo);
                    return true;
                }
            }
        }

        public bool Delete(Guid accountId)
        {
            // attempt to remove account and its ledger atomically
            if (!_accounts.ContainsKey(accountId)) return false;

            lock (GetLockObj(accountId))
            {
                var removedAcc = _accounts.TryRemove(accountId, out var _);
                var removedLedger = _ledger.TryRemove(accountId, out var _);
                // remove lock object if present
                _locks.TryRemove(accountId, out var _);
                return removedAcc;
            }
        }

        private readonly ConcurrentDictionary<Guid, object> _locks = new();
        private object GetLockObj(Guid id) => _locks.GetOrAdd(id, _ => new object());
    }
}
