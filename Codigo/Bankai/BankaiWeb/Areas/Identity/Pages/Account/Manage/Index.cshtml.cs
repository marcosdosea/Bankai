using BankaiWeb.Areas.Identity.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.ComponentModel.DataAnnotations;

namespace BankaiWeb.Areas.Identity.Pages.Account.Manage
{
    [Authorize]
    public class IndexModel : PageModel
    {
        private readonly UserManager<UsuarioIdentity> _userManager;
        private readonly SignInManager<UsuarioIdentity> _signInManager;

        public IndexModel(
            UserManager<UsuarioIdentity> userManager,
            SignInManager<UsuarioIdentity> signInManager)
        {
            _userManager = userManager;
            _signInManager = signInManager;
        }

        public string Email { get; set; } = string.Empty;

        public IList<string> Perfis { get; set; } = new List<string>();

        [TempData]
        public string? StatusMessage { get; set; }

        [BindProperty]
        public InputModel Input { get; set; } = new();

        public class InputModel
        {
            [Required(ErrorMessage = "Informe seu nome completo.")]
            [StringLength(100, MinimumLength = 3, ErrorMessage = "O nome deve ter entre {2} e {1} caracteres.")]
            [Display(Name = "Nome Completo")]
            public string NomeCompleto { get; set; } = string.Empty;

            [Phone(ErrorMessage = "Informe um telefone válido.")]
            [StringLength(20, ErrorMessage = "O telefone deve ter no máximo {1} caracteres.")]
            [Display(Name = "Telefone")]
            public string? PhoneNumber { get; set; }
        }

        private async Task CarregarAsync(UsuarioIdentity user)
        {
            Email = await _userManager.GetEmailAsync(user) ?? user.UserName ?? string.Empty;
            Perfis = await _userManager.GetRolesAsync(user);

            Input = new InputModel
            {
                NomeCompleto = user.NomeCompleto ?? string.Empty,
                PhoneNumber = await _userManager.GetPhoneNumberAsync(user)
            };
        }

        public async Task<IActionResult> OnGetAsync()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return NotFound("Não foi possível carregar os dados do usuário autenticado.");
            }

            await CarregarAsync(user);
            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return NotFound("Não foi possível carregar os dados do usuário autenticado.");
            }

            if (!ModelState.IsValid)
            {
                Email = await _userManager.GetEmailAsync(user) ?? user.UserName ?? string.Empty;
                Perfis = await _userManager.GetRolesAsync(user);
                return Page();
            }

            var nomeLimpo = Input.NomeCompleto.Trim();
            if (!string.Equals(user.NomeCompleto, nomeLimpo, StringComparison.Ordinal))
            {
                user.NomeCompleto = nomeLimpo;
                var updateResult = await _userManager.UpdateAsync(user);
                if (!updateResult.Succeeded)
                {
                    StatusMessage = "Erro ao atualizar seu nome completo.";
                    return RedirectToPage();
                }
            }

            var phoneNumber = await _userManager.GetPhoneNumberAsync(user);
            var telefoneLimpo = Input.PhoneNumber?.Trim();
            if (!string.Equals(telefoneLimpo, phoneNumber, StringComparison.Ordinal))
            {
                var setPhoneResult = await _userManager.SetPhoneNumberAsync(user, telefoneLimpo);
                if (!setPhoneResult.Succeeded)
                {
                    StatusMessage = "Erro ao atualizar o número de telefone.";
                    return RedirectToPage();
                }
            }

            await _signInManager.RefreshSignInAsync(user);
            StatusMessage = "Seu perfil foi atualizado com sucesso.";
            return RedirectToPage();
        }
    }
}
