using System;

namespace CSharpBank.Models
{
    public abstract class Person
    {
        private string _firstName = string.Empty;
        private string _lastName = string.Empty;
        private string _personalId = string.Empty;

        public Guid Id { get; set; } = Guid.NewGuid();

        public string FirstName
        {
            get => _firstName;
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new ArgumentException("First name cannot be empty.");
                _firstName = value.Trim();
            }
        }

        public string LastName
        {
            get => _lastName;
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new ArgumentException("Last name cannot be empty.");
                _lastName = value.Trim();
            }
        }

        public string PersonalId
        {
            get => _personalId;
            set
            {
                if (string.IsNullOrWhiteSpace(value) || value.Length != 11)
                    throw new ArgumentException("Personal ID must be 11 characters.");
                _personalId = value.Trim();
            }
        }

        public string FullName => $"{FirstName} {LastName}";

        public virtual string GetRoleSummary()
        {
            return $"{FullName} (ID: {PersonalId})";
        }
    }
}