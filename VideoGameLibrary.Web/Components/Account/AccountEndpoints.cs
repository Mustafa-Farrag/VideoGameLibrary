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

        group.MapPost("/Manage/LogOutOtherSessions", async (
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            HttpContext context) =>
        {
            var user = await userManager.GetUserAsync(context.User);
            if (user is not null)
            {
                await userManager.UpdateSecurityStampAsync(user);
                // Re-issue THIS session's cookie with the new stamp - otherwise
                // rotating the stamp signs out the current session too, not just
                // the other ones.
                await signInManager.RefreshSignInAsync(user);
            }

            return Results.LocalRedirect("/Account/Manage");
        });
    }
}
