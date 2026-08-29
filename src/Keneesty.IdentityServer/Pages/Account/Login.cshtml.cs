using System.ComponentModel.DataAnnotations;
using Duende.IdentityServer.Services;
using Keneesty.IdentityServer.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Keneesty.IdentityServer.Pages.Account;

public sealed class LoginModel(SignInManager<ApplicationUser> signInManager, IIdentityServerInteractionService interaction) : PageModel
{
    [BindProperty] public InputModel Input { get; set; } = new();
    public async Task<IActionResult> OnGetAsync(string? returnUrl)
    {
        var context = await interaction.GetAuthorizationContextAsync(returnUrl);
        if (context is null && !Url.IsLocalUrl(returnUrl)) return BadRequest();
        Input.ReturnUrl = returnUrl ?? "/";
        return Page();
    }
    public async Task<IActionResult> OnPostAsync()
    {
        var context = await interaction.GetAuthorizationContextAsync(Input.ReturnUrl);
        if (context is null && !Url.IsLocalUrl(Input.ReturnUrl)) return BadRequest();
        if (!ModelState.IsValid) return Page();
        var user = await signInManager.UserManager.FindByEmailAsync(Input.Email);
        if (user is null || !user.IsActive)
        {
            ModelState.AddModelError(string.Empty, "Invalid sign-in attempt.");
            return Page();
        }
        var result = await signInManager.PasswordSignInAsync(Input.Email, Input.Password, Input.RememberLogin, lockoutOnFailure: true);
        if (result.Succeeded) return Redirect(Input.ReturnUrl);
        ModelState.AddModelError(string.Empty, "Invalid sign-in attempt.");
        return Page();
    }
    public sealed class InputModel
    {
        [Required, EmailAddress] public string Email { get; set; } = string.Empty;
        [Required, DataType(DataType.Password)] public string Password { get; set; } = string.Empty;
        public bool RememberLogin { get; set; }
        public string ReturnUrl { get; set; } = "/";
    }
}
