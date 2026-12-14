using System;
using System.Globalization;
using System.Web.Mvc;
using EnBubbleTea.Data;
using EnBubbleTea.Services;

namespace EnBubbleTea.Controllers
{
    public abstract class StoreController : Controller
    {
        private const string CartSessionKey = "Rot.Draft";
        private RotContext database;

        protected RotContext Db => database ?? (database = new RotContext());

        internal CartDraft Draft
        {
            get
            {
                var draft = Session[CartSessionKey] as CartDraft;
                if (draft != null)
                    return draft;

                draft = new CartDraft();
                Session[CartSessionKey] = draft;
                return draft;
            }
        }

        protected int? AccountId
        {
            get
            {
                if (User.Identity.IsAuthenticated &&
                    int.TryParse(User.Identity.Name, NumberStyles.None, CultureInfo.InvariantCulture, out int id))
                    return id;
                return null;
            }
        }

        protected override void OnActionExecuting(ActionExecutingContext filterContext)
        {
            ViewBag.CartCount = Draft.ItemCount;
            base.OnActionExecuting(filterContext);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                database?.Dispose();
            base.Dispose(disposing);
        }
    }
}
