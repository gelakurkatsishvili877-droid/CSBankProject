using System;
using System.Linq;
using CSharpBank.Enums;

namespace CSharpBank.Models
{
    public class AccountService
    {
        private readonly Bank _bank;
        private readonly Random _random = new Random();

        public AccountService(Bank bank)
        {
            _bank = bank;
        }

        public BankAccount CreateAccount(Guid customerId, AccountType accountType, Currency currency = Currency.GEL)
        {
         
            var customer = _bank.Customers.FirstOrDefault(c => c.Id == customerId);
            if (customer == null)
                throw new InvalidOperationException("Customer not found.");

            var account = new BankAccount
            {
                AccountNumber = GenerateAccountNumber(),
                CustomerId = customerId,
                AccountType = accountType,
                Currency = currency
            };

         
            _bank.Accounts.Add(account);
            return account;
        }

      
        private string GenerateAccountNumber()
        {
            string number;
            do
            {
                number = "GE" + _random.Next(100000000, 1000000000);
            }
            while (_bank.Accounts.Any(a => a.AccountNumber == number));

            return number;
        }
    }
}
