using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using CSharpBank.Enums;
using CSharpBank.Models;

namespace CSharpBank.Services
{
   
    public static class FileStorage
    {
        public const string FilePath = "bank_data.txt";

        private static string E(string s) => Uri.EscapeDataString(s ?? string.Empty);
        private static string D(string s) => Uri.UnescapeDataString(s);
        private static string N(decimal d) => d.ToString(CultureInfo.InvariantCulture);
        private static string T(DateTime d) => d.ToString("O", CultureInfo.InvariantCulture);
        private static decimal ParseDec(string s) => decimal.Parse(s, CultureInfo.InvariantCulture);
        private static DateTime ParseDate(string s) =>
            DateTime.Parse(s, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
        private static Guid? ParseNullableGuid(string s) =>
            string.IsNullOrEmpty(s) ? null : Guid.Parse(s);

        public static void Save(Bank bank)
        {
            var lines = new List<string>();

            foreach (var c in bank.Customers)
                lines.Add($"CUSTOMER|{c.Id}|{E(c.FirstName)}|{E(c.LastName)}|{E(c.PersonalId)}|" +
                          $"{E(c.Email)}|{E(c.PhoneNumber)}|{c.Role}|{c.PasswordHash}|{T(c.RegisteredAt)}|{N(c.MonthlyIncome)}");

            foreach (var a in bank.Accounts)
                lines.Add($"ACCOUNT|{a.Id}|{E(a.AccountNumber)}|{a.CustomerId}|{a.AccountType}|" +
                          $"{a.Currency}|{N(a.Balance)}|{T(a.CreatedAt)}|{a.IsActive}");

            foreach (var t in bank.Transactions)
                lines.Add($"TRANSACTION|{t.Id}|{t.SourceAccountId}|{t.TargetAccountId}|{N(t.Amount)}|" +
                          $"{t.Currency}|{t.Type}|{t.Status}|{E(t.Description)}|{T(t.Timestamp)}");

            foreach (var l in bank.Loans)
                lines.Add($"LOAN|{l.Id}|{l.CustomerId}|{l.TargetAccountId}|{N(l.PrincipalAmount)}|" +
                          $"{N(l.RemainingBalance)}|{N(l.InterestRate)}|{l.TermMonths}|{l.Status}|{T(l.IssuedAt)}");

            foreach (var d in bank.Cards)
                lines.Add($"CARD|{d.Id}|{d.AccountId}|{E(d.CardHolderName)}|{d.CardNumber}|" +
                          $"{T(d.ExpiryDate)}|{d.Cvv}|{d.PinHash}|{d.IsBlocked}|{T(d.IssuedAt)}");

            File.WriteAllLines(FilePath, lines);
        }

        public static Bank Load()
        {
            var bank = new Bank();
            if (!File.Exists(FilePath))
                return bank;

            foreach (var line in File.ReadAllLines(FilePath))
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                var p = line.Split('|');

                switch (p[0])
                {
                    case "CUSTOMER":
                        bank.Customers.Add(new Customer
                        {
                            Id = Guid.Parse(p[1]),
                            FirstName = D(p[2]),
                            LastName = D(p[3]),
                            PersonalId = D(p[4]),
                            Email = D(p[5]),
                            PhoneNumber = D(p[6]),
                            Role = Enum.Parse<UserRole>(p[7]),
                            PasswordHash = p[8],
                            RegisteredAt = ParseDate(p[9]),
                            MonthlyIncome = p.Length > 10 ? ParseDec(p[10]) : 0m
                        });
                        break;

                    case "ACCOUNT":
                        bank.Accounts.Add(new BankAccount
                        {
                            Id = Guid.Parse(p[1]),
                            AccountNumber = D(p[2]),
                            CustomerId = Guid.Parse(p[3]),
                            AccountType = Enum.Parse<AccountType>(p[4]),
                            Currency = Enum.Parse<Currency>(p[5]),
                            Balance = ParseDec(p[6]),
                            CreatedAt = ParseDate(p[7]),
                            IsActive = bool.Parse(p[8])
                        });
                        break;

                    case "TRANSACTION":
                        bank.Transactions.Add(new Transaction
                        {
                            Id = Guid.Parse(p[1]),
                            SourceAccountId = ParseNullableGuid(p[2]),
                            TargetAccountId = ParseNullableGuid(p[3]),
                            Amount = ParseDec(p[4]),
                            Currency = Enum.Parse<Currency>(p[5]),
                            Type = Enum.Parse<TransactionType>(p[6]),
                            Status = Enum.Parse<TransactionStatus>(p[7]),
                            Description = D(p[8]),
                            Timestamp = ParseDate(p[9])
                        });
                        break;

                    case "CARD":
                        bank.Cards.Add(new DebitCard
                        {
                            Id = Guid.Parse(p[1]),
                            AccountId = Guid.Parse(p[2]),
                            CardHolderName = D(p[3]),
                            CardNumber = p[4],
                            ExpiryDate = ParseDate(p[5]),
                            Cvv = p[6],
                            PinHash = p[7],
                            IsBlocked = bool.Parse(p[8]),
                            IssuedAt = ParseDate(p[9])
                        });
                        break;

                    case "LOAN":
                        bank.Loans.Add(new Loan
                        {
                            Id = Guid.Parse(p[1]),
                            CustomerId = Guid.Parse(p[2]),
                            TargetAccountId = Guid.Parse(p[3]),
                            PrincipalAmount = ParseDec(p[4]),
                            RemainingBalance = ParseDec(p[5]),
                            InterestRate = ParseDec(p[6]),
                            TermMonths = int.Parse(p[7]),
                            Status = Enum.Parse<LoanStatus>(p[8]),
                            IssuedAt = ParseDate(p[9])
                        });
                        break;
                }
            }

            return bank;
        }
    }
}
