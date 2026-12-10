using BankaiWeb.Areas.Identity.Data;
using BankaiWeb.Models;
using BankaiWeb.Utils;
using Core;
using Core.Service;
using MapsterMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Service;

namespace BankaiWeb.Controllers
{
    [Authorize]
    public class AgendamentoController : Controller
    {
        private readonly IAgendamentoService _agendamentoService;
        private readonly IMapper _mapper;

        public AgendamentoController(IAgendamentoService agendamentoService, IMapper mapper)
        {
            _agendamentoService = agendamentoService;
            _mapper = mapper;
        }

        public ActionResult Index(int idPessoa)
        {
            if (idPessoa <= 0)
            {
                idPessoa = ResolverIdPessoaLogada() ?? 0;
            }

            ViewBag.IdPessoaAtual = idPessoa;

            // trabalha com o DTO
            var listaAgendamentos = _agendamentoService.GetAllByUser(idPessoa);
            return View(listaAgendamentos);
        }

        // GET: AgendamentoController/Details
        public ActionResult Details(int id)
        {
            Agendamento agendamento = _agendamentoService.Get(id);
            if (agendamento == null)
            {
                return NotFound();
            }
            AgendamentoViewModel agendamentoModel = _mapper.Map<AgendamentoViewModel>(agendamento);
            return View(agendamentoModel);
        }

        // GET: AgendamentoController/Create
        public ActionResult Create()
        {
            var viewModel = new AgendamentoViewModel();
            var query = HttpContext?.Request?.Query;

            if (query != null)
            {
                if (int.TryParse(query["idProfissional"], out var idProfissional) && idProfissional > 0)
                {
                    viewModel.IdProfissional = idProfissional;
                }

                if (int.TryParse(query["idServico"], out var idServico) && idServico > 0)
                {
                    viewModel.IdServico = idServico;
                }

                if (DateTime.TryParse(query["data"], out var dataSelecionada))
                {
                    viewModel.DiaSemana = AgendamentoService.ObterDiaSemanaString(dataSelecionada.DayOfWeek);
                }
            }

            var idPessoaLogada = ResolverIdPessoaLogada();
            var ehAdmin = User?.IsInRole(PerfilUsuario.Administrador) == true;
            if (!ehAdmin && idPessoaLogada.HasValue)
            {
                viewModel.IdCliente = idPessoaLogada.Value;
            }

            PreencherContextoCreate(viewModel, idPessoaLogada, profissionalVeioDaUrl: viewModel.IdProfissional > 0);
            return View(viewModel);
        }

        // POST: AgendamentoController/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Create(AgendamentoViewModel agendamentoViewModel)
        {
            var idPessoaLogada = ResolverIdPessoaLogada();
            var ehAdmin = User?.IsInRole(PerfilUsuario.Administrador) == true;

            if (!ehAdmin && idPessoaLogada.HasValue)
            {
                agendamentoViewModel.IdCliente = idPessoaLogada.Value;
                ModelState.Remove(nameof(agendamentoViewModel.IdCliente));
            }

            // é necessario, pois data é tratado depois e não na viewmodel, ja que nao aparecerá o campo
            // no formulário
            ModelState.Remove(nameof(agendamentoViewModel.Data));
            ModelState.Remove(nameof(agendamentoViewModel.Foto));

            if (!ModelState.IsValid)
            {
                PreencherContextoCreate(agendamentoViewModel, idPessoaLogada, profissionalVeioDaUrl: false);
                return View(agendamentoViewModel);
            }

            // Dia da semana -> data dentro da semana atual
            agendamentoViewModel.Data = _agendamentoService.ObterDataNaSemanaAtual(agendamentoViewModel.DiaSemana);

            // Foto
            if (agendamentoViewModel.FotoUpload is { Length: > 0 })
            {
                using var ms = new MemoryStream();
                await agendamentoViewModel.FotoUpload.CopyToAsync(ms);
                agendamentoViewModel.Foto = ms.ToArray();
            }

            var agendamento = _mapper.Map<Agendamento>(agendamentoViewModel);

            int idAgendamentoCriado;
            try
            {
                idAgendamentoCriado = await _agendamentoService.Create(agendamento);
            }
            catch (InvalidOperationException ex)
            {
                ModelState.AddModelError("", ex.Message);
                PreencherContextoCreate(agendamentoViewModel, idPessoaLogada, profissionalVeioDaUrl: false);
                return View(agendamentoViewModel);
            }

            if (agendamentoViewModel.IdServico.HasValue && agendamentoViewModel.IdServico.Value > 0 && idAgendamentoCriado > 0)
            {
                await VincularServicoAoAgendamentoAsync(idAgendamentoCriado, agendamentoViewModel.IdServico.Value, agendamentoViewModel.Comentario);
            }

            return RedirectToAction(nameof(Index));
        }

        // GET: AgendamentoController/Edit
        [HttpGet]
        public ActionResult Edit(int id)
        {
            Agendamento agendamento = _agendamentoService.Get(id);
            if (agendamento == null) return NotFound();
            AgendamentoViewModel agendamentoViewModel = _mapper.Map<AgendamentoViewModel>(agendamento);
            return View(agendamentoViewModel);
        }

        // POST: AgendamentoController/Edit
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(int id, AgendamentoViewModel agendamentoViewModel)
        {
            ModelState.Remove(nameof(agendamentoViewModel.Data));
            ModelState.Remove(nameof(agendamentoViewModel.Foto));

            if (!ModelState.IsValid)
                return View(agendamentoViewModel);

            agendamentoViewModel.Data = _agendamentoService.ObterDataNaSemanaAtual(agendamentoViewModel.DiaSemana);

            var agendamento = _mapper.Map<Agendamento>(agendamentoViewModel);
            agendamento.Id = id;

            try
            {
                _agendamentoService.Edit(agendamento);
            }
            catch (InvalidOperationException ex)
            {
                ModelState.AddModelError("", ex.Message);
                return View(agendamentoViewModel);
            }

            return RedirectToAction(nameof(Index));
        }

        // GET: AgendamentoController/Delete
        [HttpGet]
        public ActionResult Delete(int id)
        {
            Agendamento agendamento = _agendamentoService.Get(id);
            if (agendamento == null) return NotFound();
            AgendamentoViewModel agendamentoViewModel = _mapper.Map<AgendamentoViewModel>(agendamento);
            return View(agendamentoViewModel);
        }

        // POST: AgendamentoController/Delete
        [HttpPost]
        [HttpDelete]
        [ValidateAntiForgeryToken]
        public ActionResult Delete(int id, AgendamentoViewModel agendamentoViewModel)
        {
            try
            {
                _agendamentoService.Delete(id);
            }
            catch (InvalidOperationException ex)
            {
                ModelState.AddModelError("", ex.Message);
                return View(agendamentoViewModel);
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = PerfilUsuario.ProfissionalOuAdmin)]
        public ActionResult Iniciar(int id, int idPessoa)
        {
            try
            {
                _agendamentoService.Iniciar(id);
            }
            catch (KeyNotFoundException)
            {
                return NotFound();
            }
            catch (InvalidOperationException ex)
            {
                TempData["Erro"] = ex.Message;
            }

            return RedirectToAction(nameof(Index), new { idPessoa });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Concluir(int id, int idPessoa)
        {
            try
            {
                _agendamentoService.Concluir(id);
            }
            catch (KeyNotFoundException)
            {
                return NotFound();
            }
            catch (InvalidOperationException ex)
            {
                TempData["Erro"] = ex.Message;
            }

            return RedirectToAction(nameof(Index), new { idPessoa });
        }

        private int? ResolverIdPessoaLogada()
        {
            var services = HttpContext?.RequestServices;
            if (services == null || User?.Identity?.IsAuthenticated != true)
            {
                return null;
            }

            var userManager = services.GetService<UserManager<UsuarioIdentity>>();
            if (userManager == null)
            {
                return null;
            }

            var usuario = userManager.GetUserAsync(User).GetAwaiter().GetResult();
            if (usuario == null)
            {
                return null;
            }

            if (usuario.IdPessoa.HasValue && usuario.IdPessoa.Value > 0)
            {
                return usuario.IdPessoa.Value;
            }

            var bankaiContext = services.GetService<BankaiContext>();
            if (bankaiContext == null || string.IsNullOrWhiteSpace(usuario.Email))
            {
                return null;
            }

            var emailLower = usuario.Email.Trim().ToLower();
            var pessoa = bankaiContext.Pessoas
                .AsNoTracking()
                .FirstOrDefault(p => p.Email.ToLower() == emailLower);

            if (pessoa != null)
            {
                usuario.IdPessoa = pessoa.Id;
                userManager.UpdateAsync(usuario).GetAwaiter().GetResult();
                return pessoa.Id;
            }

            return null;
        }

        private void PreencherContextoCreate(AgendamentoViewModel viewModel, int? idPessoaLogada, bool profissionalVeioDaUrl)
        {
            var bankaiContext = HttpContext?.RequestServices?.GetService<BankaiContext>();
            if (bankaiContext == null)
            {
                return;
            }

            var ehAdmin = User?.IsInRole(PerfilUsuario.Administrador) == true;
            ViewBag.ClienteBloqueado = !ehAdmin && idPessoaLogada.HasValue;

            if (viewModel.IdCliente > 0)
            {
                viewModel.NomeCliente = bankaiContext.Pessoas
                    .AsNoTracking()
                    .Where(p => p.Id == viewModel.IdCliente)
                    .Select(p => p.Nome)
                    .FirstOrDefault();
            }

            if (viewModel.IdProfissional > 0)
            {
                viewModel.NomeProfissional = bankaiContext.Pessoas
                    .AsNoTracking()
                    .Where(p => p.Id == viewModel.IdProfissional && p.EhProfissional)
                    .Select(p => p.Nome)
                    .FirstOrDefault();
            }

            if (viewModel.IdServico.HasValue && viewModel.IdServico.Value > 0)
            {
                ViewBag.NomeServico = bankaiContext.Servicos
                    .AsNoTracking()
                    .Where(s => s.Id == viewModel.IdServico.Value)
                    .Select(s => s.Nome)
                    .FirstOrDefault();
            }

            var profissionais = bankaiContext.Pessoas
                .AsNoTracking()
                .Where(p => p.EhProfissional && (!idPessoaLogada.HasValue || ehAdmin || p.Id != idPessoaLogada.Value))
                .OrderBy(p => p.Nome)
                .Select(p => new { p.Id, p.Nome })
                .ToList();

            ViewBag.Profissionais = new SelectList(profissionais, "Id", "Nome", viewModel.IdProfissional);
            ViewBag.ProfissionalPreSelecionado = profissionalVeioDaUrl && !string.IsNullOrWhiteSpace(viewModel.NomeProfissional);

            if (ehAdmin || !idPessoaLogada.HasValue)
            {
                var clientes = bankaiContext.Pessoas
                    .AsNoTracking()
                    .OrderBy(p => p.Nome)
                    .Select(p => new { p.Id, p.Nome })
                    .ToList();
                ViewBag.Clientes = new SelectList(clientes, "Id", "Nome", viewModel.IdCliente);
            }
        }

        private async Task VincularServicoAoAgendamentoAsync(int idAgendamento, int idServico, string? comentario)
        {
            var bankaiContext = HttpContext?.RequestServices?.GetService<BankaiContext>();
            if (bankaiContext == null)
            {
                return;
            }

            try
            {
                var servico = await bankaiContext.Servicos
                    .AsNoTracking()
                    .FirstOrDefaultAsync(s => s.Id == idServico);

                if (servico == null)
                {
                    return;
                }

                var jaExiste = await bankaiContext.Agendamentoservicos
                    .AsNoTracking()
                    .AnyAsync(a => a.IdAgendamento == idAgendamento && a.IdServico == idServico);

                if (!jaExiste)
                {
                    bankaiContext.Agendamentoservicos.Add(new Agendamentoservico
                    {
                        IdAgendamento = idAgendamento,
                        IdServico = idServico,
                        DescricaoServico = string.IsNullOrWhiteSpace(comentario) ? servico.Nome : comentario.Trim(),
                        StatusServico = "E"
                    });
                    await bankaiContext.SaveChangesAsync();
                }
            }
            catch
            {
                // Mantém o agendamento criado mesmo que o vínculo auxiliar falhe
            }
        }
    }
}
