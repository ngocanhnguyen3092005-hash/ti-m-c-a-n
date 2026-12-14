using System.Data.Entity.Infrastructure;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using System.Web.Mvc;
using System.Web.Security;
using EnBubbleTea.Models;
using EnBubbleTea.Services;

namespace EnBubbleTea.Controllers
{
    public sealed class AccountController : StoreController
    {
        [HttpGet]
        public ActionResult Login(string returnUrl)
        {
            if (AccountId.HasValue)
                return Destination(returnUrl);

            return View(new LoginForm { ReturnUrl = returnUrl });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Login(LoginForm model)
        {
            if (!ModelState.IsValid)
                return View(model);

            string email = model.Email.Trim().ToLowerInvariant();
            var account = Db.Accounts.SingleOrDefault(user => user.Email == email);
            if (account == null || !PasswordVerifier.Matches(model.Password, account.PasswordSalt, account.PasswordHash))
            {
                ModelState.AddModelError(string.Empty, "Email hoặc mật khẩu không đúng.");
                return View(model);
            }

            FormsAuthentication.SetAuthCookie(account.Id.ToString(CultureInfo.InvariantCulture), false);
            return Destination(model.ReturnUrl);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Register(RegisterForm model)
        {
            if (AccountId.HasValue)
                return Destination(model.ReturnUrl);
            if (!ModelState.IsValid)
                return View(model);

            string email = model.Email.Trim().ToLowerInvariant();
            if (Db.Accounts.Any(user => user.Email == email))
                return DuplicateEmail(model);

            var salt = PasswordVerifier.NewSalt();
            var account = new Account
            {
                DisplayName = model.DisplayName.Trim(),
                Email = email,
                PasswordSalt = salt,
                PasswordHash = PasswordVerifier.Hash(model.Password, salt)
            };
            Db.Accounts.Add(account);
            try
            {
                Db.SaveChanges();
            }
            catch (DbUpdateException ex) when (
                ex.GetBaseException() is SqlException error &&
                (error.Number == 2601 || error.Number == 2627))
            {
                return DuplicateEmail(model);
            }

            TempData["Message"] = "Tài khoản đã tạo. Bạn có thể đăng nhập ngay.";
            return RedirectToAction("Login", new { returnUrl = Url.IsLocalUrl(model.ReturnUrl) ? model.ReturnUrl : null });
        }

        [HttpGet]
        public ActionResult Register(string returnUrl)
        {
            if (AccountId.HasValue)
                return Destination(returnUrl);

            return View(new RegisterForm { ReturnUrl = returnUrl });
        }

        private ActionResult DuplicateEmail(RegisterForm model)
        {
            ModelState.AddModelError(nameof(model.Email), "Email này đã được đăng ký.");
            return View("Register", model);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Logout()
        {
            FormsAuthentication.SignOut();
            Session.Clear();
            Session.Abandon();
            return RedirectToAction("Index", "Home");
        }

        private ActionResult Destination(string returnUrl)
        {
            return Url.IsLocalUrl(returnUrl)
                ? (ActionResult)Redirect(returnUrl)
                : RedirectToAction("Index", "Menu");
        }
    }
}
