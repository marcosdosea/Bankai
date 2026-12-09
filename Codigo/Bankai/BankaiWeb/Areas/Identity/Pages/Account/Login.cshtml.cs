using BankaiWeb.Areas.Identity.Data;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.ComponentModel.DataAnnotations;

namespace BankaiWeb.Areas.Identity.Pages.Account
{
    [AllowAnonymous]
    public class LoginModel : PageModel
    {
        private readonly SignInManager<UsuarioIdentity> _signInManager;
        private readonly ILogger<LoginModel> _logger;

        public LoginModel(SignInManager<UsuarioIdentity> signInManager, ILogger<LoginModel> logger)
        {
            _signInManager = signInManager;
            _logger = logger;
        }

        [BindProperty]
        public InputModel Input { get; set; } = new();

        public string ReturnUrl { get; set; } = string.Empty;

        [TempData]
        public string? ErrorMessage { get; set; }

        public class InputModel
        {
            [Required(ErrorMessage = "Informe seu e-mail de acesso.")]
            [EmailAddress(ErrorMessage = "Informe um endereço de e-mail válido.")]
            [Display(Name = "E-mail de Acesso")]
            public string Email { get; set; } = string.Empty;

            [Required(ErrorMessage = "Informe sua senha.")]
            [DataType(DataType.Password)]
            [Display(Name = "Senha")]
            public string Password { get; set; } = string.Empty;

            [Display(Name = "Manter conectado")]
            public bool RememberMe { get; set; }
        }

        public async Task<IActionResult> OnGetAsync(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return LocalRedirect(ResolverReturnUrl(returnUrl));
            }

            if (!string.IsNullOrEmpty(ErrorMessage))
            {
                ModelState.AddModelError(string.Empty, ErrorMessage);
            }

            await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);

            ReturnUrl = ResolverReturnUrl(returnUrl);
            return Page();
        }

        public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
        {
            ReturnUrl = ResolverReturnUrl(returnUrl);

            if (!ModelState.IsValid)
            {
                return Page();
            }

            var emailNormalizado = Input.Email.Trim();

            var result = await _signInManager.PasswordSignInAsync(
                emailNormalizado,
                Input.Password,
                Input.RememberMe,
                lockoutOnFailure: true);

            if (result.Succeeded)
            {
                _logger.LogInformation("Usuário autenticado com sucesso: {Email}.", emailNormalizado);
                return LocalRedirect(ReturnUrl);
            }

            if (result.IsLockedOut)
            {
                _logger.LogWarning("Conta temporariamente bloqueada por tentativas inválidas: {Email}.", emailNormalizado);
                return RedirectToPage("./Lockout");
            }

            ModelState.AddModelError(string.Empty, "E-mail ou senha inválidos.");
            return Page();
        }

        private string ResolverReturnUrl(string? returnUrl) =>
            !string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl)
                ? returnUrl
                : Url.Content("~/");
    }
}
