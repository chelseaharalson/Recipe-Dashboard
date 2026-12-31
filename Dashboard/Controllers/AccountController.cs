using System.Web.Mvc;
using System.Web.Security;
using RecipeDashboard.Models;
using RecipeDashboard.Services;

namespace RecipeDashboard.Controllers
{
    public class AccountController : Controller
    {
        private readonly LoginService loginService = new LoginService();

        [HttpGet]
        [AllowAnonymous]
        public ActionResult Login(string returnUrl)
        {
            if (Request.IsAuthenticated)
            {
                return RedirectToAction("MainDashboard", "Dashboard");
            }

            return View(new LoginViewModel { ReturnUrl = returnUrl });
        }

        [HttpPost]
        [AllowAnonymous]
        public ActionResult Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var clientAddress = Request.UserHostAddress;
            if (loginService.CheckLogin(model.Username, model.Password, clientAddress))
            {
                FormsAuthentication.SetAuthCookie(model.Username, true);

                // Only follow links back into this site.
                if (Url.IsLocalUrl(model.ReturnUrl))
                {
                    return Redirect(model.ReturnUrl);
                }

                return RedirectToAction("MainDashboard", "Dashboard");
            }

            ModelState.AddModelError("", loginService.IsLockedOut(clientAddress)
                ? "Too many failed attempts. Try again in 15 minutes."
                : "That username or password is not right.");
            return View(model);
        }

        [HttpPost]
        public ActionResult Logout()
        {
            FormsAuthentication.SignOut();
            return RedirectToAction("Login");
        }
    }
}
