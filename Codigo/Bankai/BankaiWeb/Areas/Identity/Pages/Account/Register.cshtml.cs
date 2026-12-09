using BankaiWeb.Areas.Identity.Data;
using BankaiWeb.Utils;
using Core;
using Core.Service;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.Text;
using System.Text.Encodings.Web;

namespace BankaiWeb.Areas.Identity.Pages.Account
{
    [AllowAnonymous]
    public class RegisterModel : PageModel
    {
        private const long TamanhoMaximoAnexoBytes = 5 * 1024 * 1024;
        private static readonly string[] ExtensoesPermitidas = { ".pdf", ".jpg", ".jpeg", ".png" };
        private static readonly string[] MimeTypesPermitidos = { "application/pdf", "image/jpeg", "image/png" };

        private readonly SignInManager<UsuarioIdentity> _signInManager;
        private readonly UserManager<UsuarioIdentity> _userManager;
        private readonly IUserStore<UsuarioIdentity> _userStore;
        private readonly IUserEmailStore<UsuarioIdentity> _emailStore;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly ILogger<RegisterModel> _logger;
        private readonly IEmailSender _emailSender;
        private readonly BankaiContext _bankaiContext;
        private readonly IEspecialidadeService _especialidadeService;
        private readonly IPessoaService _pessoaService;

        public RegisterModel(
            UserManager<UsuarioIdentity> userManager,
            IUserStore<UsuarioIdentity> userStore,
            SignInManager<UsuarioIdentity> signInManager,
            RoleManager<IdentityRole> roleManager,
            ILogger<RegisterModel> logger,
            IEmailSender emailSender,
            BankaiContext bankaiContext,
            IEspecialidadeService especialidadeService,
            IPessoaService pessoaService)
        {
            _userManager = userManager;
            _userStore = userStore;
            _emailStore = ObterEmailStore();
            _signInManager = signInManager;
            _roleManager = roleManager;
            _logger = logger;
            _emailSender = emailSender;
            _bankaiContext = bankaiContext;
            _especialidadeService = especialidadeService;
            _pessoaService = pessoaService;
        }

        [BindProperty]
        public InputModel Input { get; set; } = new();

        public string ReturnUrl { get; set; } = string.Empty;

        public SelectList Especialidades { get; set; } = new(Enumerable.Empty<SelectListItem>());

        public class InputModel
        {
            [Required(ErrorMessage = "Informe seu nome completo.")]
            [StringLength(50, MinimumLength = 3, ErrorMessage = "O nome deve ter entre {2} e {1} caracteres.")]
            [Display(Name = "Nome Completo")]
            public string NomeCompleto { get; set; } = string.Empty;

            [Required(ErrorMessage = "Informe seu CPF ou CNPJ.")]
            [StringLength(18, MinimumLength = 11, ErrorMessage = "Informe um CPF (11 dígitos) ou CNPJ (14 dígitos) válido.")]
            [Display(Name = "CPF / CNPJ")]
            public string CpfCnpj { get; set; } = string.Empty;

            [Required(ErrorMessage = "Informe seu e-mail de acesso.")]
            [EmailAddress(ErrorMessage = "Informe um endereço de e-mail válido.")]
            [StringLength(50, ErrorMessage = "O e-mail deve ter no máximo {1} caracteres.")]
            [Display(Name = "E-mail de Acesso")]
            public string Email { get; set; } = string.Empty;

            [Required(ErrorMessage = "Selecione o tipo de conta.")]
            [Display(Name = "Tipo de Conta")]
            public string Perfil { get; set; } = PerfilUsuario.Cliente;

            [Required(ErrorMessage = "Informe uma senha.")]
            [StringLength(100, ErrorMessage = "A senha deve ter entre {2} e {1} caracteres.", MinimumLength = 8)]
            [DataType(DataType.Password)]
            [Display(Name = "Senha")]
            public string Password { get; set; } = string.Empty;

            [Required(ErrorMessage = "Confirme sua senha.")]
            [DataType(DataType.Password)]
            [Display(Name = "Confirmar Senha")]
            [Compare("Password", ErrorMessage = "A senha e a confirmação de senha não coincidem.")]
            public string ConfirmPassword { get; set; } = string.Empty;

            [Display(Name = "Especialidade")]
            public int? IdEspecialidade { get; set; }

            [Display(Name = "Registro Técnico (Anexo)")]
            public IFormFile? ArquivoRegistroTecnico { get; set; }
        }

        public IActionResult OnGet(string? returnUrl = null, string? perfil = null)
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirecionarPorPerfilAtual();
            }

            ReturnUrl = ResolverReturnUrl(returnUrl);
            if (PerfilUsuario.EhPerfilAutoCadastroValido(perfil))
            {
                Input.Perfil = perfil!;
            }

            CarregarEspecialidades();
            return Page();
        }

        public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
        {
            ReturnUrl = ResolverReturnUrl(returnUrl);
            CarregarEspecialidades();

            if (!PerfilUsuario.EhPerfilAutoCadastroValido(Input.Perfil))
            {
                ModelState.AddModelError("Input.Perfil", "Selecione um tipo de conta válido (Cliente ou Profissional).");
            }

            var ehProfissional = string.Equals(Input.Perfil, PerfilUsuario.Profissional, StringComparison.Ordinal);
            var cpfCnpjLimpo = LimparDocumento(Input.CpfCnpj);

            if (!ehProfissional && cpfCnpjLimpo.Length != 11)
            {
                ModelState.AddModelError("Input.CpfCnpj", "Para conta de cliente, informe um CPF válido com 11 dígitos.");
            }
            else if (ehProfissional && cpfCnpjLimpo.Length != 11 && cpfCnpjLimpo.Length != 14)
            {
                ModelState.AddModelError("Input.CpfCnpj", "Para conta profissional, informe um CPF (11 dígitos) ou CNPJ (14 dígitos) válido.");
            }

            byte[]? registroTecnicoBytes = null;
            if (ehProfissional && Input.ArquivoRegistroTecnico != null && Input.ArquivoRegistroTecnico.Length > 0)
            {
                registroTecnicoBytes = await ValidarEConverterAnexoAsync(Input.ArquivoRegistroTecnico);
            }

            var emailNormalizado = Input.Email.Trim();

            var pessoaPorCpf = await _bankaiContext.Pessoas
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.CpfCnpj == cpfCnpjLimpo);

            var pessoaPorEmail = await _bankaiContext.Pessoas
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Email.ToLower() == emailNormalizado.ToLower());

            if (pessoaPorCpf != null && !string.Equals(pessoaPorCpf.Email, emailNormalizado, StringComparison.OrdinalIgnoreCase))
            {
                ModelState.AddModelError("Input.CpfCnpj", "Já existe um cadastro com este CPF/CNPJ.");
            }

            if (pessoaPorEmail != null && !string.Equals(pessoaPorEmail.CpfCnpj, cpfCnpjLimpo, StringComparison.Ordinal))
            {
                ModelState.AddModelError("Input.Email", "Já existe uma pessoa cadastrada com este e-mail.");
            }

            if (!ModelState.IsValid)
            {
                return Page();
            }

            var nomeLimpo = Input.NomeCompleto.Trim();
            var user = new UsuarioIdentity
            {
                NomeCompleto = nomeLimpo
            };

            await _userStore.SetUserNameAsync(user, emailNormalizado, CancellationToken.None);
            await _emailStore.SetEmailAsync(user, emailNormalizado, CancellationToken.None);

            var result = await _userManager.CreateAsync(user, Input.Password);

            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
                return Page();
            }

            try
            {
                if (!await _roleManager.RoleExistsAsync(Input.Perfil))
                {
                    await _roleManager.CreateAsync(new IdentityRole(Input.Perfil));
                }

                await _userManager.AddToRoleAsync(user, Input.Perfil);

                int idPessoa;
                if (pessoaPorEmail != null && string.Equals(pessoaPorEmail.CpfCnpj, cpfCnpjLimpo, StringComparison.Ordinal))
                {
                    idPessoa = pessoaPorEmail.Id;
                }
                else
                {
                    var novaPessoa = new Pessoa
                    {
                        Nome = nomeLimpo,
                        CpfCnpj = cpfCnpjLimpo,
                        Email = emailNormalizado,
                        Telefone = null,
                        EhProfissional = ehProfissional,
                        Cep = string.Empty,
                        Rua = string.Empty,
                        Bairro = string.Empty,
                        Cidade = string.Empty,
                        Estado = string.Empty,
                        NumeroCasa = string.Empty,
                        Saldo = 0m,
                        RegistroTecnico = registroTecnicoBytes
                    };

                    idPessoa = _pessoaService.Create(novaPessoa);
                }

                user.IdPessoa = idPessoa;
                await _userManager.UpdateAsync(user);

                if (ehProfissional && Input.IdEspecialidade.HasValue && Input.IdEspecialidade.Value > 0 && _bankaiContext.Database.IsRelational())
                {
                    try
                    {
                        await _bankaiContext.Database.ExecuteSqlInterpolatedAsync(
                            $"INSERT INTO profissionalespecialidade (idPessoa, idEspecialidade) VALUES ({idPessoa}, {Input.IdEspecialidade.Value})");
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Não foi possível vincular a especialidade {IdEspecialidade} ao profissional {IdPessoa}.", Input.IdEspecialidade.Value, idPessoa);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Falha ao vincular cadastro de pessoa para {Email}. Revertendo criação da conta Identity.", emailNormalizado);
                await _userManager.DeleteAsync(user);
                ModelState.AddModelError(string.Empty, "Não foi possível concluir o cadastro de dados pessoais. Verifique as informações e tente novamente.");
                return Page();
            }

            _logger.LogInformation("Nova conta criada e vinculada com sucesso: {Email} ({Perfil}).", emailNormalizado, Input.Perfil);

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

            if (!EhRaizOuVazio(ReturnUrl) && Url.IsLocalUrl(ReturnUrl))
            {
                return LocalRedirect(ReturnUrl);
            }

            return ehProfissional
                ? RedirectToAction("Profissional", "Painel", new { area = "" })
                : RedirectToAction("Cliente", "Painel", new { area = "" });
        }

        private async Task<byte[]?> ValidarEConverterAnexoAsync(IFormFile arquivo)
        {
            if (arquivo.Length > TamanhoMaximoAnexoBytes)
            {
                ModelState.AddModelError("Input.ArquivoRegistroTecnico", "O arquivo de registro técnico deve ter no máximo 5 MB.");
                return null;
            }

            var extensao = Path.GetExtension(arquivo.FileName).ToLowerInvariant();
            if (string.IsNullOrEmpty(extensao) || !ExtensoesPermitidas.Contains(extensao))
            {
                ModelState.AddModelError("Input.ArquivoRegistroTecnico", "Formato não suportado. Envie um arquivo PDF, JPG ou PNG.");
                return null;
            }

            if (!MimeTypesPermitidos.Contains(arquivo.ContentType.ToLowerInvariant()))
            {
                ModelState.AddModelError("Input.ArquivoRegistroTecnico", "O tipo do arquivo enviado não é válido.");
                return null;
            }

            using var memoryStream = new MemoryStream();
            await arquivo.CopyToAsync(memoryStream);
            return memoryStream.ToArray();
        }

        private void CarregarEspecialidades()
        {
            var especialidades = _especialidadeService.GetAll();
            Especialidades = new SelectList(especialidades, "Id", "Nome", Input.IdEspecialidade);
        }

        private static string LimparDocumento(string? valor) =>
            new((valor ?? string.Empty).Where(char.IsDigit).ToArray());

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

        private IActionResult RedirecionarPorPerfilAtual()
        {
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
