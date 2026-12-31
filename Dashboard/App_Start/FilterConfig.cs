using System;
using System.Web.Helpers;
using System.Web.Mvc;

namespace Dashboard
{
    public class FilterConfig
    {
        public static void RegisterGlobalFilters(GlobalFilterCollection filters)
        {
            filters.Add(new HandleErrorAttribute());

            // Every page needs a login unless it is marked [AllowAnonymous].
            filters.Add(new AuthorizeAttribute());
            filters.Add(new ValidateAntiForgeryOnPostAttribute());
        }
    }

    // Rejects any POST that did not come from one of this site's own forms.
    public class ValidateAntiForgeryOnPostAttribute : FilterAttribute, IAuthorizationFilter
    {
        public void OnAuthorization(AuthorizationContext filterContext)
        {
            // AuthorizeAttribute is already sending this request to the login page.
            if (filterContext.Result != null)
            {
                return;
            }

            if (string.Equals(filterContext.HttpContext.Request.HttpMethod, "POST", StringComparison.OrdinalIgnoreCase))
            {
                AntiForgery.Validate();
            }
        }
    }
}
