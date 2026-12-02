using System;

namespace CSharpBank.Models
{
    public class Employee : Person
    {
        public string Position { get; set; } = "Bank Teller";
        public decimal Salary { get; set; }
        public DateTime HireDate { get; set; } = DateTime.UtcNow;

        public override string GetRoleSummary()
        {
            return $"[Employee - {Position}] {base.GetRoleSummary()}";
        }
    }
}