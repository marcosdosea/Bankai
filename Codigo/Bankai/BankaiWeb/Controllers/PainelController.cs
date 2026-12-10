using BankaiWeb.Areas.Identity.Data;
using BankaiWeb.Models;
using BankaiWeb.Utils;
using Core;
using Core.DTO;
using Core.Service;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BankaiWeb.Controllers
{
    public class PainelController : Controller
    {
        private readonly UserManager<UsuarioIdentity> _userManager;
        private readonly BankaiContext _bankaiContext;
        private readonly IAgendamentoService _agendamentoService;
        private readonly IAvaliarService _avaliarService;

        public PainelController(
            UserManager<UsuarioIdentity> userManager,
            BankaiContext bankaiContext,
            IAgendamentoService agendamentoService,
            IAvaliarService avaliarService)
        {
            _userManager = userManager;
            _bankaiContext = bankaiContext;
            _agendamentoService = agendamentoService;
            _avaliarService = avaliarService;
        }

        [Authorize(Roles = PerfilUsuario.Cliente)]
        public async Task<IActionResult> Cliente()
        {
            var (usuario, pessoa) = await ObterUsuarioEPessoaAsync();
            if (usuario == null)
            {
                return Challenge();
            }

            var agendamentos = pessoa != null
                ? _agendamentoService.GetAllByUser(pessoa.Id)
                    .Where(a => a.IdCliente == pessoa.Id)
                    .ToList()
                : new List<AgendamentoDTO>();

            var pendentesAvaliacao = pessoa != null
                ? _avaliarService.GetPendentesPorCliente(pessoa.Id).Select(a => a.Id).ToHashSet()
                : new HashSet<int>();

            var viewModel = new PainelClienteViewModel
            {
                NomeUsuario = ObterNomeExibicao(usuario, pessoa),
                Email = usuario.Email ?? usuario.UserName ?? string.Empty,
                IdPessoa = pessoa?.Id ?? usuario.IdPessoa,
                TotalAgendamentos = agendamentos.Count,
                AgendamentosAtivos = agendamentos.Count(a => a.StatusAgendamento == "Novo" || a.StatusAgendamento == "Execucao"),
                AgendamentosConcluidos = agendamentos.Count(a => a.StatusAgendamento == "Concluido"),
                Agendamentos = agendamentos,
                AgendamentosPendentesAvaliacao = pendentesAvaliacao
            };

            return View(viewModel);
        }

        [Authorize(Roles = PerfilUsuario.Profissional)]
        public async Task<IActionResult> Profissional()
        {
            var (usuario, pessoa) = await ObterUsuarioEPessoaAsync();
            if (usuario == null)
            {
                return Challenge();
            }

            var todosAgendamentos = pessoa != null
                ? _agendamentoService.GetAllByUser(pessoa.Id).ToList()
                : new List<AgendamentoDTO>();

            var notaMedia = pessoa != null ? _avaliarService.CalcularMediaNota(pessoa.Id) : 0;
            var totalAvaliacoes = pessoa != null ? _avaliarService.GetByProfissional(pessoa.Id).Count() : 0;
            var pendentesAvaliacao = pessoa != null
                ? _avaliarService.GetPendentesPorCliente(pessoa.Id).Select(a => a.Id).ToHashSet()
                : new HashSet<int>();

            var viewModel = new PainelProfissionalViewModel
            {
                NomeUsuario = ObterNomeExibicao(usuario, pessoa),
                Email = usuario.Email ?? usuario.UserName ?? string.Empty,
                IdPessoa = pessoa?.Id ?? usuario.IdPessoa,
                Saldo = pessoa?.Saldo ?? 0m,
                CertificadoValidado = pessoa?.RegistroTecnico != null && pessoa.RegistroTecnico.Length > 0,
                NotaMedia = notaMedia,
                TotalAvaliacoes = totalAvaliacoes,
                ServicosComoProfissional = pessoa != null
                    ? todosAgendamentos.Where(a => a.IdProfissional == pessoa.Id).ToList()
                    : new List<AgendamentoDTO>(),
                ServicosComoCliente = pessoa != null
                    ? todosAgendamentos.Where(a => a.IdCliente == pessoa.Id).ToList()
                    : new List<AgendamentoDTO>(),
                AgendamentosPendentesAvaliacao = pendentesAvaliacao
            };

            return View(viewModel);
        }

        [Authorize(Roles = PerfilUsuario.Administrador)]
        public async Task<IActionResult> Admin()
        {
            var usuario = await _userManager.GetUserAsync(User);
            var totalPessoas = await _bankaiContext.Pessoas.AsNoTracking().CountAsync();
            var totalProfissionais = await _bankaiContext.Pessoas.AsNoTracking().CountAsync(p => p.EhProfissional);

            var viewModel = new PainelAdminViewModel
            {
                NomeUsuario = !string.IsNullOrWhiteSpace(usuario?.NomeCompleto)
                    ? usuario.NomeCompleto
                    : (usuario?.Email ?? User.Identity?.Name ?? "Administrador"),
                TotalPessoas = totalPessoas,
                TotalProfissionais = totalProfissionais,
                TotalClientes = Math.Max(0, totalPessoas - totalProfissionais),
                TotalEspecialidades = await _bankaiContext.Especialidades.AsNoTracking().CountAsync(),
                TotalServicos = await _bankaiContext.Servicos.AsNoTracking().CountAsync(),
                TotalAgendamentos = await _bankaiContext.Agendamentos.AsNoTracking().CountAsync()
            };

            return View(viewModel);
        }

        private async Task<(UsuarioIdentity? usuario, Pessoa? pessoa)> ObterUsuarioEPessoaAsync()
        {
            var usuario = await _userManager.GetUserAsync(User);
            if (usuario == null)
            {
                return (null, null);
            }

            Pessoa? pessoa = null;

            if (usuario.IdPessoa.HasValue)
            {
                pessoa = await _bankaiContext.Pessoas
                    .AsNoTracking()
                    .FirstOrDefaultAsync(p => p.Id == usuario.IdPessoa.Value);
            }

            if (pessoa == null && !string.IsNullOrWhiteSpace(usuario.Email))
            {
                var emailNormalizado = usuario.Email.Trim().ToLower();
                pessoa = await _bankaiContext.Pessoas
                    .AsNoTracking()
                    .FirstOrDefaultAsync(p => p.Email.ToLower() == emailNormalizado);

                if (pessoa != null && usuario.IdPessoa != pessoa.Id)
                {
                    usuario.IdPessoa = pessoa.Id;
                    await _userManager.UpdateAsync(usuario);
                }
            }

            return (usuario, pessoa);
        }

        private static string ObterNomeExibicao(UsuarioIdentity usuario, Pessoa? pessoa)
        {
            if (!string.IsNullOrWhiteSpace(usuario.NomeCompleto))
            {
                return usuario.NomeCompleto;
            }

            if (!string.IsNullOrWhiteSpace(pessoa?.Nome))
            {
                return pessoa.Nome;
            }

            return usuario.Email ?? usuario.UserName ?? "Usuário";
        }
    }
}
