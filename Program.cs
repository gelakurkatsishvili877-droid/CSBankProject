using System;
using System.Globalization;
using System.Linq;
using System.Text;
using CSharpBank.Enums;
using CSharpBank.Models;
using CSharpBank.Services;

namespace CSharpBank
{
    class Program
    {
        private static AtmService _atm = null!;

        static void Main()
        {
            Console.OutputEncoding = Encoding.UTF8;
            _atm = new AtmService(FileStorage.Load());

            while (true)
            {
                Console.WriteLine("\n=== CSharp Bank Georgia ATM ===");
                Console.WriteLine("1. Register");
                Console.WriteLine("2. Login");
                Console.WriteLine("0. Exit");
                Console.Write("Choose: ");

                switch (Console.ReadLine()?.Trim())
                {
                    case "1": RegisterFlow(); break;
                    case "2": LoginFlow(); break;
                    case "0": return;
                    default: Console.WriteLine("Invalid choice."); break;
                }
            }
        }

        // ---------- registration & login ----------

        static void RegisterFlow()
        {
            Console.WriteLine("\n--- Registration ---");
            string first = Ask("First name: ");
            string last = Ask("Last name: ");
            string pid = Ask("Personal ID (11 characters): ");
            string email = Ask("Email: ");
            string phone = Ask("Phone number: ");
            if (!TryReadAmount("Monthly income (GEL): ", out decimal income)) return;
            string password = ReadPassword("Password (min 4 chars): ");

            Console.WriteLine("Role: 1. Client   2. Admin");
            var role = Ask("Choose role: ") == "2" ? UserRole.Admin : UserRole.Client;

            try
            {
                _atm.Register(first, last, pid, email, phone, password, income, role);
                Console.WriteLine($"Registered successfully as {role}. You can log in now.");
            }
            catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException)
            {
                Console.WriteLine($"Registration failed: {ex.Message}");
            }
        }

        static void LoginFlow()
        {
            Console.WriteLine("\n--- Login ---");
            string pid = Ask("Personal ID: ");

            for (int attempt = 1; attempt <= 3; attempt++)
            {
                string password = ReadPassword("Password: ");
                var user = _atm.Login(pid, password);

                if (user != null)
                {
                    Console.WriteLine($"\nWelcome, {user.FullName} ({user.Role})!");
                    if (user.Role == UserRole.Admin) AdminMenu(user);
                    else ClientMenu(user);
                    return;
                }

                Console.WriteLine($"Wrong Personal ID or password ({attempt}/3).");
            }

            Console.WriteLine("Too many failed attempts.");
        }

        // ---------- menus ----------

        static void ClientMenu(Customer user)
        {
            while (true)
            {
                Console.WriteLine("\n--- Client Menu ---");
                Console.WriteLine("1. Check balance");
                Console.WriteLine("2. Deposit");
                Console.WriteLine("3. Withdraw");
                Console.WriteLine("4. Request a loan");
                Console.WriteLine("5. My loans");
                Console.WriteLine("6. Order debit card");
                Console.WriteLine("7. My debit card");
                Console.WriteLine("8. Block / unblock card");
                Console.WriteLine("0. Logout");
                Console.Write("Choose: ");

                switch (Console.ReadLine()?.Trim())
                {
                    case "1": ShowBalance(user); break;
                    case "2": DepositFlow(user); break;
                    case "3": WithdrawFlow(user); break;
                    case "4": RequestLoanFlow(user); break;
                    case "5": ShowMyLoans(user); break;
                    case "6": OrderCardFlow(user); break;
                    case "7": ShowCardFlow(user); break;
                    case "8": BlockCardFlow(user); break;
                    case "0": return;
                    default: Console.WriteLine("Invalid choice."); break;
                }
            }
        }

        static void AdminMenu(Customer user)
        {
            while (true)
            {
                Console.WriteLine("\n--- Admin Menu ---");
                Console.WriteLine("1. Check balance");
                Console.WriteLine("2. Deposit");
                Console.WriteLine("3. Withdraw");
                Console.WriteLine("4. Review pending loan requests");
                Console.WriteLine("5. Order debit card");
                Console.WriteLine("6. My debit card");
                Console.WriteLine("7. Block / unblock card");
                Console.WriteLine("0. Logout");
                Console.Write("Choose: ");

                switch (Console.ReadLine()?.Trim())
                {
                    case "1": ShowBalance(user); break;
                    case "2": DepositFlow(user); break;
                    case "3": WithdrawFlow(user); break;
                    case "4": ReviewLoansFlow(); break;
                    case "5": OrderCardFlow(user); break;
                    case "6": ShowCardFlow(user); break;
                    case "7": BlockCardFlow(user); break;
                    case "0": return;
                    default: Console.WriteLine("Invalid choice."); break;
                }
            }
        }

        // ---------- operations ----------

        static void ShowBalance(Customer user)
        {
            var acc = _atm.GetAccount(user);
            Console.WriteLine($"\nAccount: {acc.AccountNumber}");
            Console.WriteLine($"Balance: {acc.Balance:N2} {acc.Currency}");
        }

        static void DepositFlow(Customer user)
        {
            if (!TryReadAmount("Amount to deposit: ", out decimal amount)) return;
            try
            {
                _atm.Deposit(user, amount);
                Console.WriteLine($"Deposited {amount:N2}. New balance: {_atm.GetBalance(user):N2}");
            }
            catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException)
            {
                Console.WriteLine($"Deposit failed: {ex.Message}");
            }
        }

        static void WithdrawFlow(Customer user)
        {
            if (!TryReadAmount("Amount to withdraw: ", out decimal amount)) return;
            try
            {
                _atm.Withdraw(user, amount);
                Console.WriteLine($"Withdrew {amount:N2}. New balance: {_atm.GetBalance(user):N2}");
            }
            catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException)
            {
                Console.WriteLine($"Withdrawal failed: {ex.Message}");
            }
        }

        static void RequestLoanFlow(Customer user)
        {
            if (!TryReadAmount("Loan amount: ", out decimal amount)) return;

            Console.Write("Term in months: ");
            if (!int.TryParse(Console.ReadLine(), out int months))
            {
                Console.WriteLine("Invalid number.");
                return;
            }

            try
            {
                var loan = _atm.RequestLoan(user, amount, months);
                decimal monthlyPayment = loan.RemainingBalance / months;

                if (loan.Status == LoanStatus.Rejected)
                {
                    Console.WriteLine("Loan DENIED: the monthly payment is too high for your income.");
                    Console.WriteLine($"Monthly payment would be {monthlyPayment:N2}, " +
                                      $"your maximum is {_atm.GetMaxMonthlyPayment(user):N2}.");
                }
                else
                {
                    Console.WriteLine($"Your income is high enough. Loan request sent (rate {loan.InterestRate}% per year).");
                    Console.WriteLine($"Total to repay: {loan.RemainingBalance:N2}, monthly payment: {monthlyPayment:N2}.");
                    Console.WriteLine("Waiting for admin approval.");
                }
            }
            catch (ArgumentException ex)
            {
                Console.WriteLine($"Request failed: {ex.Message}");
            }
        }

        static void ShowMyLoans(Customer user)
        {
            var loans = _atm.GetLoansOf(user);
            if (loans.Count == 0)
            {
                Console.WriteLine("You have no loans.");
                return;
            }

            Console.WriteLine();
            foreach (var l in loans)
                Console.WriteLine($"- {l.PrincipalAmount:N2} for {l.TermMonths} months | " +
                                  $"to repay: {l.RemainingBalance:N2} | status: {l.Status}");
        }

        static void ReviewLoansFlow()
        {
            var pending = _atm.GetPendingLoans();
            if (pending.Count == 0)
            {
                Console.WriteLine("No pending loan requests.");
                return;
            }

            Console.WriteLine("\nPending loan requests:");
            for (int i = 0; i < pending.Count; i++)
            {
                var l = pending[i];
                var borrower = _atm.FindCustomer(l.CustomerId);
                Console.WriteLine($"{i + 1}. {borrower?.FullName} | income {borrower?.MonthlyIncome:N2} | " +
                                  $"{l.PrincipalAmount:N2} for {l.TermMonths} months");
            }

            Console.Write("Select request number (0 to go back): ");
            if (!int.TryParse(Console.ReadLine(), out int index) || index < 1 || index > pending.Count)
                return;

            var selected = pending[index - 1];
            Console.Write("1. Approve   2. Reject: ");
            string decision = Console.ReadLine()?.Trim() ?? "";

            try
            {
                if (decision == "1")
                {
                    _atm.ApproveLoan(selected.Id);
                    Console.WriteLine("Loan approved and the money was added to the client's account.");
                }
                else if (decision == "2")
                {
                    _atm.RejectLoan(selected.Id);
                    Console.WriteLine("Loan rejected.");
                }
                else
                {
                    Console.WriteLine("Invalid choice.");
                }
            }
            catch (InvalidOperationException ex)
            {
                Console.WriteLine(ex.Message);
            }
        }

        // ---------- debit card ----------

        static void OrderCardFlow(Customer user)
        {
            string pin = ReadPassword("Choose a 4-digit PIN: ");
            string again = ReadPassword("Repeat the PIN: ");

            if (pin != again)
            {
                Console.WriteLine("The PINs don't match.");
                return;
            }

            try
            {
                var card = _atm.IssueCard(user, pin);
                Console.WriteLine("\nYour debit card is ready!");
                Console.WriteLine($"Card number: {card.FormattedNumber}");
                Console.WriteLine($"Holder:      {card.CardHolderName}");
                Console.WriteLine($"Expires:     {card.ExpiryDate:MM/yy}");
                Console.WriteLine($"CVV:         {card.Cvv}");
                Console.WriteLine("Remember your PIN. The full number is not shown again.");
            }
            catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException)
            {
                Console.WriteLine($"Could not issue card: {ex.Message}");
            }
        }

        static void ShowCardFlow(Customer user)
        {
            var card = _atm.GetCard(user);
            if (card == null)
            {
                Console.WriteLine("You don't have a debit card yet.");
                return;
            }

            Console.WriteLine($"\nCard number: {card.MaskedNumber}");
            Console.WriteLine($"Holder:      {card.CardHolderName}");
            Console.WriteLine($"Expires:     {card.ExpiryDate:MM/yy}");
            Console.WriteLine($"Status:      {(card.IsBlocked ? "Blocked" : "Active")}");
        }

        static void BlockCardFlow(Customer user)
        {
            try
            {
                bool blocked = _atm.ToggleBlockCard(user);
                Console.WriteLine(blocked ? "Your card is now BLOCKED." : "Your card is now ACTIVE.");
            }
            catch (InvalidOperationException ex)
            {
                Console.WriteLine(ex.Message);
            }
        }

        // ---------- input helpers ----------

        static string Ask(string prompt)
        {
            Console.Write(prompt);
            return Console.ReadLine() ?? string.Empty;
        }

        static bool TryReadAmount(string prompt, out decimal amount)
        {
            Console.Write(prompt);
            string? input = Console.ReadLine()?.Trim().Replace(',', '.');

            if (!decimal.TryParse(input, NumberStyles.Number, CultureInfo.InvariantCulture, out amount))
            {
                Console.WriteLine("Invalid amount.");
                return false;
            }
            return true;
        }

        // Reads the password and shows * for every character typed
        static string ReadPassword(string prompt)
        {
            Console.Write(prompt);
            var sb = new StringBuilder();

            while (true)
            {
                var key = Console.ReadKey(intercept: true);   // intercept = don't show the real key

                if (key.Key == ConsoleKey.Enter)
                {
                    Console.WriteLine();
                    return sb.ToString();
                }

                if (key.Key == ConsoleKey.Backspace)
                {
                    if (sb.Length > 0)
                    {
                        sb.Length--;
                        Console.Write("\b \b");   // remove the last * from the screen
                    }
                }
                else if (!char.IsControl(key.KeyChar))
                {
                    sb.Append(key.KeyChar);
                    Console.Write("*");
                }
            }
        }
    }
}
