using BankaiWeb.Areas.Identity.Data;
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
    public class ForgotPasswordModel : PageModel
    {
        private readonly UserManager<UsuarioIdentity> _userManager;
        private readonly IEmailSender _emailSender;

        public ForgotPasswordModel(UserManager<UsuarioIdentity> userManager, IEmailSender emailSender)
        {
            _userManager = userManager;
            _emailSender = emailSender;
        }

        [BindProperty]
        public InputModel Input { get; set; } = new();

        public class InputModel
        {
            [Required(ErrorMessage = "Informe seu e-mail cadastrado.")]
            [EmailAddress(ErrorMessage = "Informe um endereço de e-mail válido.")]
            [Display(Name = "E-mail de Acesso")]
            public string Email { get; set; } = string.Empty;
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
            {
                return Page();
            }

            var emailNormalizado = Input.Email.Trim();
            var user = await _userManager.FindByEmailAsync(emailNormalizado);

            if (user == null)
            {
                // Resposta genérica para evitar enumeração de contas cadastradas
                return RedirectToPage("./ForgotPasswordConfirmation");
            }

            var code = await _userManager.GeneratePasswordResetTokenAsync(user);
            code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(code));

            var callbackUrl = Url.Page(
                "/Account/ResetPassword",
                pageHandler: null,
                values: new { area = "Identity", code },
                protocol: Request.Scheme);

            if (!string.IsNullOrEmpty(callbackUrl))
            {
                await _emailSender.SendEmailAsync(
                    emailNormalizado,
                    "Redefinição de senha — BankaiWeb",
                    $"Recebemos uma solicitação para redefinir sua senha. Para continuar, <a href='{HtmlEncoder.Default.Encode(callbackUrl)}'>clique aqui</a>.");
            }

            return RedirectToPage("./ForgotPasswordConfirmation");
        }
    }
}
