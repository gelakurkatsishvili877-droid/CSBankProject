using System.Collections.Generic;

namespace CSharpBank.Models
{
    public class Bank
    {
        public string Name { get; set; } = "CSharp Bank Georgia";
        public List<Customer> Customers { get; set; } = new();
        public List<Employee> Employees { get; set; } = new();
        public List<BankAccount> Accounts { get; set; } = new();
        public List<Transaction> Transactions { get; set; } = new();
        public List<Loan> Loans { get; set; } = new();
        public List<DebitCard> Cards { get; set; } = new();
    }
}