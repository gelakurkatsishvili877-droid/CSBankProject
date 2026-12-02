using System;
using CSharpBank.Enums;

namespace CSharpBank.Models
{
    public class BankAccount
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string AccountNumber { get; set; } = string.Empty;
        public Guid CustomerId { get; set; }
        public AccountType AccountType { get; set; }
        public Currency Currency { get; set; } = Currency.GEL;
        public decimal Balance { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public bool IsActive { get; set; } = true;

        public void Deposit(decimal amount)
        {
            if (amount <= 0)
                throw new ArgumentException("Deposit amount must be more than zero.");
            Balance += amount;
        }

        public void Withdraw(decimal amount)
        {
            if (amount <= 0)
                throw new ArgumentException("Withdrawal amount must be more than zero.");
            if (amount > Balance)
                throw new InvalidOperationException("not anough money.");
            Balance -= amount;
        }
    }
}