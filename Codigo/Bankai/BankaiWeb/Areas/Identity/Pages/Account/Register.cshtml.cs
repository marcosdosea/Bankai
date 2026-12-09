using BankaiWeb.Areas.Identity.Data;
using BankaiWeb.Utils;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;
using System.ComponentModel.DataAnnotations;
using System.Text;
using System.Text.Encodings.Web;

namespace BankaiWeb.Areas.Identity.Pages.Account
{
    [AllowAnonymous]
    public class RegisterModel : PageModel
    {
        private readonly SignInManager<UsuarioIdentity> _signInManager;
        private readonly UserManager<UsuarioIdentity> _userManager;
        private readonly IUserStore<UsuarioIdentity> _userStore;
        private readonly IUserEmailStore<UsuarioIdentity> _emailStore;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly ILogger<RegisterModel> _logger;
        private readonly IEmailSender _emailSender;

        public RegisterModel(
            UserManager<UsuarioIdentity> userManager,
            IUserStore<UsuarioIdentity> userStore,
            SignInManager<UsuarioIdentity> signInManager,
            RoleManager<IdentityRole> roleManager,
            ILogger<RegisterModel> logger,
            IEmailSender emailSender)
        {
            _userManager = userManager;
            _userStore = userStore;
            _emailStore = ObterEmailStore();
            _signInManager = signInManager;
            _roleManager = roleManager;
            _logger = logger;
            _emailSender = emailSender;
        }

        [BindProperty]
        public InputModel Input { get; set; } = new();

        public string ReturnUrl { get; set; } = string.Empty;

        public class InputModel
        {
            [Required(ErrorMessage = "Informe seu nome completo.")]
            [StringLength(100, MinimumLength = 3, ErrorMessage = "O nome deve ter entre {2} e {1} caracteres.")]
            [Display(Name = "Nome Completo")]
            public string NomeCompleto { get; set; } = string.Empty;

            [Required(ErrorMessage = "Informe seu e-mail de acesso.")]
            [EmailAddress(ErrorMessage = "Informe um endereço de e-mail válido.")]
            [Display(Name = "E-mail de Acesso")]
            public string Email { get; set; } = string.Empty;

            [Required(ErrorMessage = "Selecione o tipo de conta.")]
            [Display(Name = "Tipo de Conta")]
            public string Perfil { get; set; } = PerfilUsuario.Cliente;

            [Required(ErrorMessage = "Informe uma senha.")]
            [StringLength(100, ErrorMessage = "A senha deve ter entre {2} e {1} caracteres.", MinimumLength = 6)]
            [DataType(DataType.Password)]
            [Display(Name = "Senha")]
            public string Password { get; set; } = string.Empty;

            [Required(ErrorMessage = "Confirme sua senha.")]
            [DataType(DataType.Password)]
            [Display(Name = "Confirmar Senha")]
            [Compare("Password", ErrorMessage = "A senha e a confirmação de senha não coincidem.")]
            public string ConfirmPassword { get; set; } = string.Empty;
        }

        public IActionResult OnGet(string? returnUrl = null, string? perfil = null)
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return LocalRedirect(ResolverReturnUrl(returnUrl));
            }

            ReturnUrl = ResolverReturnUrl(returnUrl);
            if (PerfilUsuario.EhPerfilAutoCadastroValido(perfil))
            {
                Input.Perfil = perfil!;
            }

            return Page();
        }

        public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
        {
            ReturnUrl = ResolverReturnUrl(returnUrl);

            if (!PerfilUsuario.EhPerfilAutoCadastroValido(Input.Perfil))
            {
                ModelState.AddModelError("Input.Perfil", "Selecione um tipo de conta válido (Cliente ou Profissional).");
            }

            if (!ModelState.IsValid)
            {
                return Page();
            }

            var emailNormalizado = Input.Email.Trim();
            var user = new UsuarioIdentity
            {
                NomeCompleto = Input.NomeCompleto.Trim()
            };

            await _userStore.SetUserNameAsync(user, emailNormalizado, CancellationToken.None);
            await _emailStore.SetEmailAsync(user, emailNormalizado, CancellationToken.None);

            var result = await _userManager.CreateAsync(user, Input.Password);

            if (result.Succeeded)
            {
                _logger.LogInformation("Nova conta criada com sucesso: {Email} ({Perfil}).", emailNormalizado, Input.Perfil);

                if (!await _roleManager.RoleExistsAsync(Input.Perfil))
                {
                    await _roleManager.CreateAsync(new IdentityRole(Input.Perfil));
                }

                await _userManager.AddToRoleAsync(user, Input.Perfil);

                var userId = await _userManager.GetUserIdAsync(user);
                var code = await _userManager.GenerateEmailConfirmationTokenAsync(user);
                code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(code));
                var callbackUrl = Url.Page(
                    "/Account/ConfirmEmail",
                    pageHandler: null,
                    values: new { area = "Identity", userId, code, returnUrl = ReturnUrl },
                    protocol: Request.Scheme);

                if (!string.IsNullOrEmpty(callbackUrl))
                {
                    await _emailSender.SendEmailAsync(
                        emailNormalizado,
                        "Confirme sua conta no BankaiWeb",
                        $"Olá, {HtmlEncoder.Default.Encode(user.NomeCompleto ?? emailNormalizado)}! Confirme sua conta <a href='{HtmlEncoder.Default.Encode(callbackUrl)}'>clicando aqui</a>.");
                }

                await _signInManager.SignInAsync(user, isPersistent: false);
                return LocalRedirect(ReturnUrl);
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return Page();
        }

        private IUserEmailStore<UsuarioIdentity> ObterEmailStore()
        {
            if (!_userManager.SupportsUserEmail)
            {
                throw new NotSupportedException("A interface padrão requer suporte a e-mail no UserStore.");
            }
            return (IUserEmailStore<UsuarioIdentity>)_userStore;
        }

        private string ResolverReturnUrl(string? returnUrl) =>
            !string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl)
                ? returnUrl
                : Url.Content("~/");
    }
}
