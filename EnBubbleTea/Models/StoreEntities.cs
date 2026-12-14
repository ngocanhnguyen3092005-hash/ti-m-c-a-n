using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;

namespace EnBubbleTea.Models
{
    public sealed class DrinkGroup
    {
        public int Id { get; set; }
        public string Name { get; set; }
    }

    public sealed class Drink
    {
        public int Id { get; set; }
        public int GroupId { get; set; }
        public DrinkGroup Group { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public decimal UnitPrice { get; set; }
        public string ImagePath { get; set; }
        public bool IsActive { get; set; }
        public bool IsFeatured { get; set; }
    }

    public sealed class Account
    {
        public int Id { get; set; }
        public string DisplayName { get; set; }
        public string Email { get; set; }
        public byte[] PasswordSalt { get; set; }
        public byte[] PasswordHash { get; set; }
    }

    public sealed class Receipt
    {
        public int Id { get; set; }
        public int AccountId { get; set; }
        public Account Account { get; set; }
        public string BuyerName { get; set; }
        public DateTime PlacedUtc { get; set; }
        public decimal Total { get; set; }
        public Guid RequestKey { get; set; }
        public ICollection<ReceiptLine> Lines { get; set; } = new List<ReceiptLine>();

        [NotMapped]
        public string Number => $"EN-{Id:D6}";
    }

    public sealed class ReceiptLine
    {
        public int Id { get; set; }
        public int ReceiptId { get; set; }
        public Receipt Receipt { get; set; }
        public int DrinkId { get; set; }
        public Drink Drink { get; set; }
        public string DrinkName { get; set; }
        public decimal UnitPrice { get; set; }
        public int Quantity { get; set; }

        [NotMapped]
        public decimal Subtotal => UnitPrice * Quantity;
    }
}
