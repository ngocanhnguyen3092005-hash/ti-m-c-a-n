using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using EnBubbleTea.Models;

namespace EnBubbleTea.Controllers
{
    public sealed class MenuController : StoreController
    {
        [HttpGet]
        public ActionResult Index(string q, int? groupId)
        {
            string query = (q ?? string.Empty).Trim();
            if (query.Length > 80)
                query = query.Substring(0, 80);

            var drinks = Db.Drinks.AsNoTracking().Include(drink => drink.Group)
                .Where(drink => drink.IsActive);

            if (!string.IsNullOrEmpty(query))
                drinks = drinks.Where(drink => drink.Name.Contains(query));
            if (groupId.HasValue)
                drinks = drinks.Where(drink => drink.GroupId == groupId.Value);

            return View(new MenuPage
            {
                Drinks = drinks.OrderBy(drink => drink.GroupId).ThenBy(drink => drink.Id).ToList(),
                Groups = Db.DrinkGroups.AsNoTracking().OrderBy(group => group.Id).ToList(),
                GroupId = groupId,
                Query = query
            });
        }

        [HttpGet]
        public ActionResult Details(int? id)
        {
            if (!id.HasValue)
                return HttpNotFound();

            var drink = Db.Drinks.AsNoTracking().Include(item => item.Group)
                .SingleOrDefault(item => item.Id == id.Value && item.IsActive);
            if (drink == null)
                return HttpNotFound();
            return View(drink);
        }
    }
}
