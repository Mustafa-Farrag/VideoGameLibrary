using Microsoft.AspNetCore.Identity;
using VideoGameLibrary.Web.Data;

namespace VideoGameLibrary.Web.Components.Account;

public static class AccountEndpoints
{
    public static void MapAccountEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/Account");

        group.MapPost("/Logout", async (SignInManager<ApplicationUser> signInManager, string? returnUrl) =>
        {
            await signInManager.SignOutAsync();
            return Results.LocalRedirect(returnUrl ?? "/");
        });
    }
}
