using System;
using CSharpBank.Enums;

namespace CSharpBank.Models
{
    public class Loan
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid CustomerId { get; set; }
        public Guid TargetAccountId { get; set; }
        public decimal PrincipalAmount { get; set; }
        public decimal RemainingBalance { get; set; }
        public decimal InterestRate { get; set; }
        public int TermMonths { get; set; }
        public LoanStatus Status { get; set; } = LoanStatus.Pending;
        public DateTime IssuedAt { get; set; } = DateTime.UtcNow;
    }
}