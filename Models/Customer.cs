using System;
using CSharpBank.Enums;

namespace CSharpBank.Models
{
    public class Customer : Person
    {
        private string _email = string.Empty;
        private string _phoneNumber = string.Empty;

        public string Email
        {
            get => _email;
            set
            {
                if (string.IsNullOrWhiteSpace(value) || !value.Contains("@"))
                    throw new ArgumentException("Invalid email address.");
                _email = value.Trim();
            }
        }

        public string PhoneNumber
        {
            get => _phoneNumber;
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new ArgumentException("Phone number cannot be empty.");
                _phoneNumber = value.Trim();
            }
        }

        
        public UserRole Role { get; set; } = UserRole.Client;
        public string PasswordHash { get; set; } = string.Empty;
        public decimal MonthlyIncome { get; set; }   

        public DateTime RegisteredAt { get; set; } = DateTime.UtcNow;

        public override string GetRoleSummary()
        {
            return $"[{Role}] {base.GetRoleSummary()} | Email: {Email}";
        }
    }
}
