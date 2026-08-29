using Duende.IdentityServer.Services;
using Keneesty.IdentityServer.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Keneesty.IdentityServer.Pages.Account;

public sealed class LogoutModel(SignInManager<ApplicationUser> signInManager, IIdentityServerInteractionService interaction) : PageModel
{
    [BindProperty] public string? LogoutId { get; set; }
    public void OnGet(string? logoutId) => LogoutId = logoutId;
    public async Task<IActionResult> OnPostAsync()
    {
        await signInManager.SignOutAsync();
        var context = await interaction.GetLogoutContextAsync(LogoutId);
        return Redirect(context?.PostLogoutRedirectUri ?? "/");
    }
}
