using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;

namespace EnBubbleTea.Models
{
    public sealed class HomePage
    {
        public IList<Drink> Featured { get; set; }
        public int DrinkCount { get; set; }
    }

    public sealed class MenuPage
    {
        public IList<Drink> Drinks { get; set; }
        public IList<DrinkGroup> Groups { get; set; }
        public int? GroupId { get; set; }
        public string Query { get; set; }
    }

    public sealed class CartPage
    {
        public IList<CartRow> Lines { get; set; }
        public string CheckoutToken { get; set; }
        public decimal Total => Lines.Sum(line => line.Subtotal);
        public int ItemCount => Lines.Sum(line => line.Quantity);
    }

    public sealed class CartRow
    {
        public Drink Drink { get; set; }
        public int Quantity { get; set; }
        public decimal Subtotal => Drink.UnitPrice * Quantity;
    }

    public sealed class LoginForm
    {
        [Required(ErrorMessage = "Hãy nhập email.")]
        [EmailAddress(ErrorMessage = "Email chưa đúng định dạng.")]
        [StringLength(160, ErrorMessage = "Email dài tối đa 160 ký tự.")]
        public string Email { get; set; }

        [Required(ErrorMessage = "Hãy nhập mật khẩu.")]
        [StringLength(128, ErrorMessage = "Mật khẩu dài tối đa 128 ký tự.")]
        [DataType(DataType.Password)]
        public string Password { get; set; }

        public string ReturnUrl { get; set; }
    }

    public sealed class RegisterForm
    {
        [Required(ErrorMessage = "Hãy nhập tên của bạn.")]
        [StringLength(100, ErrorMessage = "Tên dài tối đa 100 ký tự.")]
        public string DisplayName { get; set; }

        [Required(ErrorMessage = "Hãy nhập email.")]
        [EmailAddress(ErrorMessage = "Email chưa đúng định dạng.")]
        [StringLength(160, ErrorMessage = "Email dài tối đa 160 ký tự.")]
        public string Email { get; set; }

        [Required(ErrorMessage = "Hãy nhập mật khẩu.")]
        [StringLength(128, MinimumLength = 8, ErrorMessage = "Mật khẩu cần từ 8 đến 128 ký tự.")]
        [DataType(DataType.Password)]
        public string Password { get; set; }

        [Required(ErrorMessage = "Hãy nhập lại mật khẩu.")]
        [Compare(nameof(Password), ErrorMessage = "Hai mật khẩu chưa khớp.")]
        [DataType(DataType.Password)]
        public string ConfirmPassword { get; set; }

        public string ReturnUrl { get; set; }
    }

    public sealed class OrderHistory
    {
        public IList<Receipt> Receipts { get; set; }
        public decimal TotalPaid { get; set; }
    }
}
