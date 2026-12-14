using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using EnBubbleTea.Models;
using EnBubbleTea.Services;

namespace EnBubbleTea.Controllers
{
    [Authorize]
    public sealed class OrdersController : StoreController
    {
        [HttpGet]
        public ActionResult Index()
        {
            int? accountId = AccountId;
            if (!accountId.HasValue)
                return new HttpUnauthorizedResult();

            var history = Db.Receipts.AsNoTracking()
                .Where(receipt => receipt.AccountId == accountId.Value)
                .OrderByDescending(receipt => receipt.PlacedUtc)
                .ThenByDescending(receipt => receipt.Id)
                .ToList();
            return View(new OrderHistory
            {
                Receipts = history,
                TotalPaid = ReceiptTotals.ForAccount(Db.SqlConnectionString, accountId.Value)
            });
        }

        [HttpGet]
        public ActionResult Invoice(int? id)
        {
            int? accountId = AccountId;
            if (!accountId.HasValue)
                return new HttpUnauthorizedResult();
            if (!id.HasValue)
                return HttpNotFound();

            var receipt = Db.Receipts.AsNoTracking().Include(item => item.Lines)
                .SingleOrDefault(item => item.Id == id.Value && item.AccountId == accountId.Value);
            if (receipt == null)
                return HttpNotFound();
            return View(receipt);
        }
    }
}
