using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using CSharpBank.Enums;
using CSharpBank.Models;

namespace CSharpBank.Services
{
    
    public class AtmService
    {
        public const decimal LoanInterestRate = 12m; 
        public const decimal MaxPaymentShareOfIncome = 0.4m; 

        private readonly Bank _bank;
        private readonly AccountService _accounts;
        private readonly Random _random = new Random();

        public AtmService(Bank bank)
        {
            _bank = bank ?? throw new ArgumentNullException(nameof(bank));
            _accounts = new AccountService(bank);
        }

        

        public Customer Register(string firstName, string lastName, string personalId,
                                 string email, string phone, string password, decimal monthlyIncome, UserRole role)
        {
            if (string.IsNullOrWhiteSpace(password) || password.Length <= 4)
                throw new ArgumentException("Password must be at least 4 characters.");

            if (monthlyIncome <= 0)
                throw new ArgumentException("Monthly income must be more than zero.");

            string pid = (personalId ?? string.Empty).Trim();
            if (_bank.Customers.Any(c => c.PersonalId == pid))
             throw new InvalidOperationException("this personal ID is already registered.");

          
            var customer = new Customer
            {
                FirstName = firstName,
                LastName = lastName,
                PersonalId = personalId,
                Email = email,
                PhoneNumber = phone,
                Role = role,
                PasswordHash = Hash(password),
                MonthlyIncome = monthlyIncome
            };

            _bank.Customers.Add(customer);
            _accounts.CreateAccount(customer.Id, AccountType.Checking, Currency.GEL);
            Save();
            return customer;
        }

        public Customer? Login(string personalId, string password)
        {
            string pid = (personalId ?? string.Empty).Trim();
            string hash = Hash(password ?? string.Empty);
            return _bank.Customers.FirstOrDefault(c => c.PersonalId == pid && c.PasswordHash == hash);
        }

        

        public BankAccount GetAccount(Customer customer)
        {
            return _bank.Accounts.First(a => a.CustomerId == customer.Id && a.IsActive);
        }

        public decimal GetBalance(Customer customer) => GetAccount(customer).Balance;

        public void Deposit(Customer customer, decimal amount)
        {
            var account = GetAccount(customer);
            account.Deposit(amount); 

            _bank.Transactions.Add(new Transaction
            {
                TargetAccountId = account.Id,
                Amount = amount,
                Currency = account.Currency,
                Type = TransactionType.Deposit,
                Status = TransactionStatus.Completed,
                Description = "ATM deposit"
            });
            Save();
        }

        public void Withdraw(Customer customer, decimal amount)
        {
            var account = GetAccount(customer);

            try
            {
                account.Withdraw(amount); 
            }
            catch (InvalidOperationException)
            {
                _bank.Transactions.Add(new Transaction
                {
                    SourceAccountId = account.Id,
                    Amount = amount,
                    Currency = account.Currency,
                    Type = TransactionType.Withdrawal,
                    Status = TransactionStatus.Failed,
                    Description = "ATM withdrawal failed: insufficient funds"
                });
                Save();
                throw;
            }

            _bank.Transactions.Add(new Transaction
            {
                SourceAccountId = account.Id,
                Amount = amount,
                Currency = account.Currency,
                Type = TransactionType.Withdrawal,
                Status = TransactionStatus.Completed,
                Description = "ATM withdrawal"
            });
            Save();
        }

        

        public Loan RequestLoan(Customer customer, decimal amount, int termMonths)
        {
            if (amount <= 0)
                throw new ArgumentException("Loan amount must be more than zero.");
            if (termMonths <= 0 || termMonths > 120)
                throw new ArgumentException("Term must be between 1 and 120 months.");

            
            decimal total = Math.Round(amount * (1 + LoanInterestRate / 100m * termMonths / 12m), 2);

            var loan = new Loan
            {
                CustomerId = customer.Id,
                TargetAccountId = GetAccount(customer).Id,
                PrincipalAmount = amount,
                RemainingBalance = total,
                InterestRate = LoanInterestRate,
                TermMonths = termMonths,
                Status = LoanStatus.Pending
            };

           
            decimal monthlyPayment = loan.RemainingBalance / termMonths;
            if (monthlyPayment > GetMaxMonthlyPayment(customer))
                loan.Status = LoanStatus.Rejected;   

            _bank.Loans.Add(loan);
            Save();
            return loan;
        }

        public decimal GetMaxMonthlyPayment(Customer customer) =>
            Math.Round(customer.MonthlyIncome * MaxPaymentShareOfIncome, 2);

        public Customer? FindCustomer(Guid customerId) =>
            _bank.Customers.FirstOrDefault(c => c.Id == customerId);

        public List<Loan> GetLoansOf(Customer customer) =>
            _bank.Loans.Where(l => l.CustomerId == customer.Id).ToList();

        public List<Loan> GetPendingLoans() =>
            _bank.Loans.Where(l => l.Status == LoanStatus.Pending).ToList();

        public string GetCustomerName(Guid customerId) =>
            _bank.Customers.FirstOrDefault(c => c.Id == customerId)?.FullName ?? "Unknown";

        public void ApproveLoan(Guid loanId)
        {
            var loan = FindPendingLoan(loanId);
            var account = _bank.Accounts.First(a => a.Id == loan.TargetAccountId);

            account.Deposit(loan.PrincipalAmount);
            loan.Status = LoanStatus.Active;
            loan.IssuedAt = DateTime.UtcNow;

            _bank.Transactions.Add(new Transaction
            {
                TargetAccountId = account.Id,
                Amount = loan.PrincipalAmount,
                Currency = account.Currency,
                Type = TransactionType.Deposit,
                Status = TransactionStatus.Completed,
                Description = "Loan disbursement"
            });
            Save();
        }

        public void RejectLoan(Guid loanId)
        {
            var loan = FindPendingLoan(loanId);
            loan.Status = LoanStatus.Rejected;
            Save();
        }

        private Loan FindPendingLoan(Guid loanId)
        {
            var loan = _bank.Loans.FirstOrDefault(l => l.Id == loanId)
                ?? throw new InvalidOperationException("Loan not found.");
            if (loan.Status != LoanStatus.Pending)
                throw new InvalidOperationException("This loan has already been processed.");
            return loan;
        }

        

        public DebitCard? GetCard(Customer customer)
        {
            var account = GetAccount(customer);
            return _bank.Cards.FirstOrDefault(c => c.AccountId == account.Id);
        }

        public DebitCard IssueCard(Customer customer, string pin)
        {
            if (pin == null || pin.Length != 4 || !pin.All(char.IsDigit))
                throw new ArgumentException("PIN must be exactly 4 digits.");

            if (GetCard(customer) != null)
                throw new InvalidOperationException("You already have a debit card.");

            var card = new DebitCard
            {
                AccountId = GetAccount(customer).Id,
                CardHolderName = customer.FullName.ToUpper(),
                CardNumber = GenerateCardNumber(),
                ExpiryDate = DateTime.UtcNow.AddYears(4),
                Cvv = _random.Next(100, 1000).ToString(),
                PinHash = Hash(pin)
            };

            _bank.Cards.Add(card);
            Save();
            return card;
        }

      
        public bool ToggleBlockCard(Customer customer)
        {
            var card = GetCard(customer)
                ?? throw new InvalidOperationException("You don't have a debit card.");

            card.IsBlocked = !card.IsBlocked;
            Save();
            return card.IsBlocked;
        }

       
        private string GenerateCardNumber()
        {
            string number;
            do
            {
                number = "4";
                for (int i = 0; i < 15; i++)
                    number += _random.Next(0, 10);
            }
            while (_bank.Cards.Any(c => c.CardNumber == number));

            return number;
        }

        

        private void Save() => FileStorage.Save(_bank);

        private static string Hash(string password)
        {
            byte[] bytes = SHA256.HashData(Encoding.UTF8.GetBytes(password));
            return Convert.ToHexString(bytes);
        }
    }
}
