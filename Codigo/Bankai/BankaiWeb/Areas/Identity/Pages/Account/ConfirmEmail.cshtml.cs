using BankaiWeb.Areas.Identity.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;
using System.Text;

namespace BankaiWeb.Areas.Identity.Pages.Account
{
    [AllowAnonymous]
    public class ConfirmEmailModel : PageModel
    {
        private readonly UserManager<UsuarioIdentity> _userManager;

        public ConfirmEmailModel(UserManager<UsuarioIdentity> userManager)
        {
            _userManager = userManager;
        }

        public bool Confirmado { get; set; }

        public string StatusMessage { get; set; } = string.Empty;

        public async Task<IActionResult> OnGetAsync(string? userId, string? code)
        {
            if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(code))
            {
                return RedirectToAction("Index", "Home", new { area = "" });
            }

            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
            {
                Confirmado = false;
                StatusMessage = "Não foi possível localizar o usuário para confirmação.";
                return Page();
            }

            try
            {
                var decodedCode = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(code));
                var result = await _userManager.ConfirmEmailAsync(user, decodedCode);
                Confirmado = result.Succeeded;
                StatusMessage = result.Succeeded
                    ? "Seu e-mail foi confirmado com sucesso."
                    : "Não foi possível confirmar seu e-mail. O link pode ter expirado.";
            }
            catch (FormatException)
            {
                Confirmado = false;
                StatusMessage = "O código de confirmação informado é inválido.";
            }

            return Page();
        }
    }
}
