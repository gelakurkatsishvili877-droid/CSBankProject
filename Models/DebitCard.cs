using System;

namespace CSharpBank.Models
{
    public class DebitCard
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid AccountId { get; set; }          
        public string CardHolderName { get; set; } = string.Empty;
        public string CardNumber { get; set; } = string.Empty;   
        public DateTime ExpiryDate { get; set; }
        public string Cvv { get; set; } = string.Empty;         
        public string PinHash { get; set; } = string.Empty;     
        public bool IsBlocked { get; set; } = false;
        public DateTime IssuedAt { get; set; } = DateTime.UtcNow;

        public string FormattedNumber =>
            $"{CardNumber.Substring(0, 4)} {CardNumber.Substring(4, 4)} {CardNumber.Substring(8, 4)} {CardNumber.Substring(12, 4)}";

    
        public string MaskedNumber => $"**** **** **** {CardNumber.Substring(12, 4)}";
    }
}
