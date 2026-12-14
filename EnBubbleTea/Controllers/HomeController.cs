using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using EnBubbleTea.Models;

namespace EnBubbleTea.Controllers
{
    public sealed class HomeController : StoreController
    {
        [HttpGet]
        public ActionResult Index()
        {
            var activeDrinks = Db.Drinks.AsNoTracking().Where(drink => drink.IsActive);
            return View(new HomePage
            {
                Featured = activeDrinks.Include(drink => drink.Group)
                    .Where(drink => drink.IsFeatured).OrderBy(drink => drink.Id).ToList(),
                DrinkCount = activeDrinks.Count()
            });
        }

        [HttpGet]
        public ActionResult Error()
        {
            return new HttpStatusCodeResult(500, "Khong the xu ly yeu cau.");
        }
    }
}
