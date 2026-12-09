using BankaiWeb.Areas.Identity.Data;
using BankaiWeb.Utils;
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
        private readonly UserManager<UsuarioIdentity> _userManager;
        private readonly ILogger<LoginModel> _logger;

        public LoginModel(
            SignInManager<UsuarioIdentity> signInManager,
            UserManager<UsuarioIdentity> userManager,
            ILogger<LoginModel> logger)
        {
            _signInManager = signInManager;
            _userManager = userManager;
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
                return RedirecionarPorClaims(returnUrl);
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

                if (!EhRaizOuVazio(ReturnUrl) && Url.IsLocalUrl(ReturnUrl))
                {
                    return LocalRedirect(ReturnUrl);
                }

                var user = await _userManager.FindByEmailAsync(emailNormalizado);
                if (user != null)
                {
                    if (await _userManager.IsInRoleAsync(user, PerfilUsuario.Administrador))
                    {
                        return RedirectToAction("Admin", "Painel", new { area = "" });
                    }
                    if (await _userManager.IsInRoleAsync(user, PerfilUsuario.Profissional))
                    {
                        return RedirectToAction("Profissional", "Painel", new { area = "" });
                    }
                    if (await _userManager.IsInRoleAsync(user, PerfilUsuario.Cliente))
                    {
                        return RedirectToAction("Cliente", "Painel", new { area = "" });
                    }
                }

                return RedirectToAction("Index", "Home", new { area = "" });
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

        private bool EhRaizOuVazio(string? returnUrl)
        {
            if (string.IsNullOrWhiteSpace(returnUrl))
            {
                return true;
            }

            var raiz = Url.Content("~/");
            return string.Equals(returnUrl, "/", StringComparison.Ordinal)
                || string.Equals(returnUrl, "~/", StringComparison.Ordinal)
                || string.Equals(returnUrl, raiz, StringComparison.Ordinal);
        }

        private IActionResult RedirecionarPorClaims(string? returnUrl)
        {
            var resolved = ResolverReturnUrl(returnUrl);
            if (!EhRaizOuVazio(resolved))
            {
                return LocalRedirect(resolved);
            }

            if (User.IsInRole(PerfilUsuario.Administrador))
            {
                return RedirectToAction("Admin", "Painel", new { area = "" });
            }
            if (User.IsInRole(PerfilUsuario.Profissional))
            {
                return RedirectToAction("Profissional", "Painel", new { area = "" });
            }
            if (User.IsInRole(PerfilUsuario.Cliente))
            {
                return RedirectToAction("Cliente", "Painel", new { area = "" });
            }

            return RedirectToAction("Buscar", "Servico", new { area = "" });
        }
    }
}
