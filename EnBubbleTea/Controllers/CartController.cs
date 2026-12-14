using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using EnBubbleTea.Models;
using EnBubbleTea.Services;

namespace EnBubbleTea.Controllers
{
    public sealed class CartController : StoreController
    {
        [HttpGet]
        public ActionResult Index()
        {
            var lines = ReadAvailableLines();
            var unavailable = Draft.Quantities.Keys.Except(lines.Select(line => line.Drink.Id)).ToList();
            foreach (var id in unavailable)
                Draft.ChangeQuantity(id, 0);

            ViewBag.CartCount = Draft.ItemCount;
            if (unavailable.Count > 0)
                ViewBag.CartNotice = "Một số món đã hết, giỏ hàng đã được cập nhật.";

            return View(new CartPage { Lines = lines, CheckoutToken = Draft.CheckoutKey.ToString("N") });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Add(int? id, int? quantity)
        {
            if (!id.HasValue || !IsValidQuantity(quantity))
                return BackToCart("Hãy chọn từ 1 đến 20 ly cho mỗi món.");

            int drinkId = id.Value;
            if (!Db.Drinks.Any(drink => drink.Id == drinkId && drink.IsActive))
                return HttpNotFound();

            Draft.Quantities.TryGetValue(drinkId, out int currentQuantity);
            int newQuantity = currentQuantity + quantity.Value;
            if (newQuantity > CartDraft.MaxQuantity)
                return BackToCart("Mỗi món tối đa 20 ly trong giỏ hàng.");

            Draft.ChangeQuantity(drinkId, newQuantity);
            return BackToCart("Đã thêm món vào giỏ.");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Update(int? id, int? quantity)
        {
            if (!id.HasValue || !Draft.Quantities.ContainsKey(id.Value))
                return BackToCart("Món này chưa có trong giỏ.");
            if (!IsValidQuantity(quantity))
                return BackToCart("Hãy chọn từ 1 đến 20 ly cho mỗi món.");

            Draft.ChangeQuantity(id.Value, quantity.Value);
            return BackToCart("Đã cập nhật số lượng.");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Remove(int? id)
        {
            if (id.HasValue && Draft.Quantities.ContainsKey(id.Value))
                Draft.ChangeQuantity(id.Value, 0);
            return BackToCart("Giỏ hàng đã được cập nhật.");
        }

        [Authorize, HttpPost, ValidateAntiForgeryToken]
        public ActionResult Checkout(string checkoutToken)
        {
            int? accountId = AccountId;
            if (!accountId.HasValue)
                return new HttpUnauthorizedResult();
            if (!Guid.TryParseExact(checkoutToken, "N", out Guid requestKey))
                return BackToCart("Phiên thanh toán đã hết hạn. Hãy kiểm tra lại giỏ hàng.");

            var saved = Db.Receipts.AsNoTracking().SingleOrDefault(receipt =>
                receipt.AccountId == accountId.Value && receipt.RequestKey == requestKey);
            if (saved != null)
                return RedirectToInvoice(saved.Id);

            if (requestKey != Draft.CheckoutKey)
                return BackToCart("Giỏ hàng đã thay đổi. Hãy kiểm tra trước khi thanh toán.");

            var account = Db.Accounts.Find(accountId.Value);
            if (account == null)
                return new HttpUnauthorizedResult();

            using (var transaction = Db.Database.BeginTransaction())
            {
                var lines = ReadAvailableLines();
                if (lines.Count == 0 || lines.Count != Draft.Quantities.Count)
                    return BackToCart("Hãy kiểm tra các món còn bán trước khi thanh toán.");

                var receipt = new Receipt
                {
                    AccountId = account.Id,
                    BuyerName = account.DisplayName,
                    RequestKey = requestKey,
                    PlacedUtc = DateTime.UtcNow,
                    Total = lines.Sum(line => line.Subtotal),
                    Lines = lines.Select(line => new ReceiptLine
                    {
                        DrinkId = line.Drink.Id,
                        DrinkName = line.Drink.Name,
                        UnitPrice = line.Drink.UnitPrice,
                        Quantity = line.Quantity
                    }).ToList()
                };
                Db.Receipts.Add(receipt);
                Db.SaveChanges();
                transaction.Commit();
                Draft.Clear();
                return RedirectToInvoice(receipt.Id);
            }
        }

        private IList<CartRow> ReadAvailableLines()
        {
            if (Draft.Quantities.Count == 0)
                return new List<CartRow>();

            var ids = Draft.Quantities.Keys.ToArray();
            return Db.Drinks.AsNoTracking().Include(drink => drink.Group)
                .Where(drink => ids.Contains(drink.Id) && drink.IsActive)
                .OrderBy(drink => drink.Id).ToList()
                .Select(drink => new CartRow { Drink = drink, Quantity = Draft.Quantities[drink.Id] })
                .ToList();
        }

        private static bool IsValidQuantity(int? quantity)
        {
            return quantity.HasValue && quantity.Value >= 1 && quantity.Value <= CartDraft.MaxQuantity;
        }

        private ActionResult BackToCart(string message)
        {
            TempData["Message"] = message;
            return RedirectToAction("Index");
        }

        private ActionResult RedirectToInvoice(int receiptId)
        {
            return RedirectToAction("Invoice", "Orders", new { id = receiptId });
        }
    }
}
