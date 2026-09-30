using Microsoft.AspNetCore.Identity;
using VideoGameLibrary.Web.Data;

namespace VideoGameLibrary.Web.Components.Account;

// No real email sending is configured - registration/password-reset links are
// simply not emailed anywhere yet. Fine for now since RequireConfirmedAccount
// is false and password reset isn't wired up in this pass.
internal sealed class IdentityNoOpEmailSender : IEmailSender<ApplicationUser>
{
    public Task SendConfirmationLinkAsync(ApplicationUser user, string email, string confirmationLink) => Task.CompletedTask;
    public Task SendPasswordResetLinkAsync(ApplicationUser user, string email, string resetLink) => Task.CompletedTask;
    public Task SendPasswordResetCodeAsync(ApplicationUser user, string email, string resetCode) => Task.CompletedTask;
}
