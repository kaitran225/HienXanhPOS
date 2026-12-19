using Microsoft.AspNetCore.Mvc.ApplicationModels;

namespace POS.Web.Infrastructure.Authorization;

public static class PageAuthorizationConvention
{
    public const string AdminPolicy = "AdminOnly";
    public const string ManagerPolicy = "ManagerOrAdmin";

    public static void AddPosPageAuthorization(this PageConventionCollection conventions)
    {
        conventions.AuthorizeFolder("/");
        conventions.AuthorizeFolder("/Admin", AdminPolicy);
        conventions.AuthorizeFolder("/Settings", AdminPolicy);
        conventions.AuthorizeFolder("/Menu", ManagerPolicy);
        conventions.AuthorizeFolder("/Inventory", ManagerPolicy);
        conventions.AuthorizeFolder("/Recipes", ManagerPolicy);
        conventions.AuthorizeFolder("/Finance", ManagerPolicy);
        conventions.AuthorizeFolder("/SalesLog", ManagerPolicy);
        conventions.AuthorizeFolder("/Reports", ManagerPolicy);
        conventions.AllowAnonymousToPage("/Account/Login");
        conventions.AllowAnonymousToPage("/Account/AccessDenied");
        conventions.AllowAnonymousToPage("/Error");
    }
}
