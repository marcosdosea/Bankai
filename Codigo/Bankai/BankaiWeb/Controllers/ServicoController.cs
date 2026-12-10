using BankaiWeb.Areas.Identity.Data;
using BankaiWeb.Mappers;
using BankaiWeb.Models;
using BankaiWeb.Utils;
using Core;
using Core.Service;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace BankaiWeb.Controllers
{
    [Authorize(Roles = PerfilUsuario.ProfissionalOuAdmin)]
    public class ServicoController : Controller
    {
        private readonly IServicoService servicoService;

        public ServicoController(IServicoService servicoService)
        {
            this.servicoService = servicoService;
        }

        // GET: Servico/Buscar
        [AllowAnonymous]
        public ActionResult Buscar(
            string? termo,
            int? idEspecialidade,
            DateTime? dataDesejada,
            bool apenasComProfissionais = false)
        {
            var termoLimpo = string.IsNullOrWhiteSpace(termo) ? null : termo.Trim();
            var especialidades = servicoService.ObterEspecialidades();
            var resultados = servicoService.BuscarServicos(termoLimpo, idEspecialidade, dataDesejada, apenasComProfissionais);

            var viewModel = new BuscarServicoViewModel
            {
                Termo = termoLimpo,
                IdEspecialidade = idEspecialidade,
                DataDesejada = dataDesejada,
                ApenasComProfissionais = apenasComProfissionais,
                Especialidades = EspecialidadeMapper.ToViewModel(especialidades),
                Resultados = ServicoMapper.ToResultadoViewModel(resultados)
            };

            return View(viewModel);
        }

        // GET: Servico/ProfissionaisDisponiveis/5
        [AllowAnonymous]
        public ActionResult ProfissionaisDisponiveis(
            int idServico,
            DateTime? dataDesejada,
            string? ordenarPor = "melhor_avaliado",
            bool apenasVerificados = false,
            bool apenasDisponiveisNaData = false,
            decimal? precoMaximo = null,
            string? cidade = null,
            string? termoBusca = null,
            int? idEspecialidadeBusca = null,
            bool apenasComProfissionaisBusca = false)
        {
            var servico = servicoService.Get(idServico);
            if (servico == null)
            {
                return NotFound();
            }

            var cidadeLimpa = string.IsNullOrWhiteSpace(cidade) ? null : cidade.Trim();
            var precoMaximoValido = precoMaximo.HasValue && precoMaximo.Value > 0 ? precoMaximo : null;
            var termoBuscaLimpo = string.IsNullOrWhiteSpace(termoBusca) ? null : termoBusca.Trim();

            var profissionais = servicoService.BuscarProfissionaisPorServico(
                idServico,
                dataDesejada,
                ordenarPor,
                apenasVerificados,
                apenasDisponiveisNaData,
                precoMaximoValido,
                cidadeLimpa);

            var viewModel = new ProfissionaisDisponiveisViewModel
            {
                IdServico = servico.Id,
                NomeServico = servico.Nome,
                DescricaoServico = servico.Descricao,
                DataDesejada = dataDesejada,
                OrdenarPor = string.IsNullOrWhiteSpace(ordenarPor) ? "melhor_avaliado" : ordenarPor,
                ApenasVerificados = apenasVerificados,
                ApenasDisponiveisNaData = apenasDisponiveisNaData,
                PrecoMaximo = precoMaximoValido,
                Cidade = cidadeLimpa,
                TermoBusca = termoBuscaLimpo,
                IdEspecialidadeBusca = idEspecialidadeBusca,
                ApenasComProfissionaisBusca = apenasComProfissionaisBusca,
                Profissionais = ServicoMapper.ToProfissionalResultadoViewModel(profissionais)
            };

            return View(viewModel);
        }

        // GET: Servico/PerfilProfissional/5
        [AllowAnonymous]
        public ActionResult PerfilProfissional(
            int id,
            [FromServices] BankaiContext bankaiContext,
            [FromServices] IAvaliarService avaliarService)
        {
            var profissional = bankaiContext.Pessoas
                .AsNoTracking()
                .Include(p => p.Profissionalservicos)
                    .ThenInclude(ps => ps.IdServicoNavigation)
                        .ThenInclude(s => s.IdEspecialidadeNavigation)
                .FirstOrDefault(p => p.Id == id && p.EhProfissional);

            if (profissional == null)
            {
                return NotFound();
            }

            var avaliacoes = avaliarService.GetByProfissional(id).ToList();
            var notaMedia = avaliarService.CalcularMediaNota(id);

            var viewModel = new PerfilPublicoProfissionalViewModel
            {
                IdProfissional = profissional.Id,
                Nome = profissional.Nome,
                Verificado = profissional.RegistroTecnico != null && profissional.RegistroTecnico.Length > 0,
                Bairro = profissional.Bairro,
                Cidade = profissional.Cidade,
                Estado = profissional.Estado,
                NotaMedia = notaMedia,
                TotalAvaliacoes = avaliacoes.Count,
                Servicos = profissional.Profissionalservicos
                    .Where(ps => ps.IdServicoNavigation != null)
                    .Select(ps => new ServicoPublicoProfissionalItemViewModel
                    {
                        IdServico = ps.IdServico,
                        NomeServico = ps.IdServicoNavigation.Nome,
                        NomeEspecialidade = ps.IdServicoNavigation.IdEspecialidadeNavigation?.Nome ?? string.Empty,
                        Preco = ps.Preco
                    })
                    .OrderBy(s => s.NomeServico)
                    .ToList(),
                AvaliacoesRecentes = avaliacoes
                    .Take(5)
                    .Select(a => new AvaliacaoPublicaItemViewModel
                    {
                        NotaMedia = Math.Round((a.Pontualidade + a.LimpezaLocal + a.QualidadeReparo) / 3.0, 1),
                        Depoimento = a.Depoimento,
                        DataServico = a.IdAgendamentoNavigation?.Data
                    })
                    .ToList()
            };

            return View(viewModel);
        }

        // GET: ServicoController
        public ActionResult Index(string? termo = null, int? idEspecialidade = null)
        {
            var servicos = servicoService.GetAll();
            var especialidadesLista = servicoService.ObterEspecialidades().ToList();
            var especialidades = especialidadesLista.ToDictionary(e => e.Id, e => e.Nome);

            var termoLimpo = termo?.Trim();

            if (idEspecialidade.HasValue && idEspecialidade.Value > 0)
            {
                servicos = servicos.Where(s => s.IdEspecialidade == idEspecialidade.Value);
            }

            if (!string.IsNullOrWhiteSpace(termoLimpo))
            {
                servicos = servicos.Where(s =>
                    s.Nome.Contains(termoLimpo, StringComparison.OrdinalIgnoreCase)
                    || s.Descricao.Contains(termoLimpo, StringComparison.OrdinalIgnoreCase));
            }

            var servicosViewModel = ServicoMapper.ToViewModel(servicos)
                .Select(vm =>
                {
                    if (string.IsNullOrWhiteSpace(vm.NomeEspecialidade)
                        && especialidades.TryGetValue(vm.IdEspecialidade, out var nomeEsp))
                    {
                        vm.NomeEspecialidade = nomeEsp;
                    }
                    return vm;
                })
                .OrderBy(vm => vm.Nome, StringComparer.CurrentCultureIgnoreCase)
                .ToList();

            ViewBag.Especialidades = new SelectList(especialidadesLista, "Id", "Nome", idEspecialidade);
            ViewBag.Termo = termoLimpo;
            ViewBag.IdEspecialidade = idEspecialidade;

            if (User?.IsInRole(PerfilUsuario.Profissional) == true)
            {
                var idPessoaProfissional = ResolverIdPessoaProfissionalLogado();
                if (idPessoaProfissional.HasValue)
                {
                    ViewBag.EhProfissionalLogado = true;
                    ViewBag.ServicosVinculados = servicoService.ObterPrecosServicosDoProfissional(idPessoaProfissional.Value);
                }
            }

            return View(servicosViewModel);
        }

        // GET: ServicoController/Details/5
        public ActionResult Details(int id)
        {
            var servico = servicoService.Get(id);
            if (servico == null)
            {
                return NotFound();
            }
            var servicoViewModel = ServicoMapper.ToViewModel(servico);
            return View(servicoViewModel);
        }

        // GET: ServicoController/Create
        public ActionResult Create()
        {
            CarregarEspecialidades();
            var servicoViewModel = new ServicoViewModel();
            return View(servicoViewModel);
        }

        // POST: ServicoController/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(ServicoViewModel servicoViewModel)
        {
            var ehProfissional = User?.IsInRole(PerfilUsuario.Profissional) == true;
            decimal precoOferta = 0;

            if (ehProfissional && !string.IsNullOrWhiteSpace(servicoViewModel.PrecoOferta))
            {
                if (!TentarConverterPreco(servicoViewModel.PrecoOferta, out precoOferta))
                {
                    ModelState.AddModelError(nameof(servicoViewModel.PrecoOferta), "Informe um preço válido maior que zero (ex: 120,00).");
                }
            }

            if (ModelState.IsValid)
            {
                try
                {
                    var servico = ServicoMapper.ToEntity(servicoViewModel);
                    var idServicoCriado = servicoService.Create(servico);

                    if (ehProfissional && precoOferta > 0)
                    {
                        var idPessoaProfissional = ResolverIdPessoaProfissionalLogado();
                        if (idPessoaProfissional.HasValue)
                        {
                            servicoService.VincularProfissionalServico(idPessoaProfissional.Value, idServicoCriado, precoOferta);
                            DefinirMensagemSucesso("Serviço cadastrado e vinculado à sua oferta com sucesso.");
                            return RedirectToAction(nameof(Index));
                        }
                    }

                    DefinirMensagemSucesso("Serviço cadastrado com sucesso.");
                    return RedirectToAction(nameof(Index));
                }
                catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException)
                {
                    ModelState.AddModelError(string.Empty, ex.Message);
                }
            }
            CarregarEspecialidades(servicoViewModel.IdEspecialidade);
            return View(servicoViewModel);
        }

        // POST: Servico/OfertarServico
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = PerfilUsuario.Profissional)]
        public ActionResult OfertarServico(int idServico, string? preco)
        {
            var idPessoaProfissional = ResolverIdPessoaProfissionalLogado();
            if (!idPessoaProfissional.HasValue)
            {
                DefinirMensagemErro("Não foi possível identificar seu cadastro profissional.");
                return RedirectToAction(nameof(Index));
            }

            if (!TentarConverterPreco(preco, out var precoDecimal))
            {
                DefinirMensagemErro("Informe um preço válido maior que zero (ex: 120,00).");
                return RedirectToAction(nameof(Index));
            }

            try
            {
                servicoService.VincularProfissionalServico(idPessoaProfissional.Value, idServico, precoDecimal);
                DefinirMensagemSucesso("Serviço vinculado à sua oferta com sucesso. Agora você já aparece na busca dos clientes!");
            }
            catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException)
            {
                DefinirMensagemErro(ex.Message);
            }

            return RedirectToAction(nameof(Index));
        }

        // POST: Servico/RemoverOfertaServico
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = PerfilUsuario.Profissional)]
        public ActionResult RemoverOfertaServico(int idServico)
        {
            var idPessoaProfissional = ResolverIdPessoaProfissionalLogado();
            if (!idPessoaProfissional.HasValue)
            {
                DefinirMensagemErro("Não foi possível identificar seu cadastro profissional.");
                return RedirectToAction(nameof(Index));
            }

            servicoService.DesvincularProfissionalServico(idPessoaProfissional.Value, idServico);
            DefinirMensagemSucesso("Serviço removido da sua lista de ofertas.");
            return RedirectToAction(nameof(Index));
        }

        // GET: ServicoController/Edit/5
        public ActionResult Edit(int id)
        {
            var servico = servicoService.Get(id);
            if (servico == null)
            {
                return NotFound();
            }
            var servicoViewModel = ServicoMapper.ToViewModel(servico);
            CarregarEspecialidades(servicoViewModel.IdEspecialidade);
            return View(servicoViewModel);
        }

        // POST: ServicoController/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(ServicoViewModel servicoViewModel)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    var servico = ServicoMapper.ToEntity(servicoViewModel);
                    servicoService.Edit(servico);
                    DefinirMensagemSucesso("Serviço atualizado com sucesso.");
                    return RedirectToAction(nameof(Index));
                }
                catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException)
                {
                    ModelState.AddModelError(string.Empty, ex.Message);
                }
            }
            CarregarEspecialidades(servicoViewModel.IdEspecialidade);
            return View(servicoViewModel);
        }

        // GET: ServicoController/Delete/5
        public ActionResult Delete(int id)
        {
            var servico = servicoService.Get(id);
            if (servico == null)
            {
                return NotFound();
            }
            var servicoViewModel = ServicoMapper.ToViewModel(servico);
            return View(servicoViewModel);
        }

        // POST: ServicoController/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Delete(ServicoViewModel servicoViewModel)
        {
            var existente = servicoService.Get(servicoViewModel.Id);
            if (existente == null)
            {
                return NotFound();
            }

            try
            {
                servicoService.Delete(servicoViewModel.Id);
                DefinirMensagemSucesso("Serviço excluído com sucesso.");
                return RedirectToAction(nameof(Index));
            }
            catch (InvalidOperationException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                return View(ServicoMapper.ToViewModel(existente));
            }
        }

        private void CarregarEspecialidades(int? idEspecialidadeSelecionada = null)
        {
            var especialidades = servicoService.ObterEspecialidades();
            ViewBag.Especialidades = new SelectList(especialidades, "Id", "Nome", idEspecialidadeSelecionada);
        }

        private void DefinirMensagemSucesso(string mensagem)
        {
            if (TempData != null)
            {
                TempData["MensagemSucesso"] = mensagem;
            }
        }

        private void DefinirMensagemErro(string mensagem)
        {
            if (TempData != null)
            {
                TempData["MensagemErro"] = mensagem;
            }
        }

        private int? ResolverIdPessoaProfissionalLogado()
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
                .FirstOrDefault(p => p.Email.ToLower() == emailLower && p.EhProfissional);

            if (pessoa != null)
            {
                usuario.IdPessoa = pessoa.Id;
                userManager.UpdateAsync(usuario).GetAwaiter().GetResult();
                return pessoa.Id;
            }

            return null;
        }

        private static bool TentarConverterPreco(string? texto, out decimal preco)
        {
            preco = 0;
            if (string.IsNullOrWhiteSpace(texto))
            {
                return false;
            }

            var limpo = texto.Trim().Replace("R$", string.Empty, StringComparison.OrdinalIgnoreCase).Trim();

            if (limpo.Contains(',') && limpo.Contains('.'))
            {
                limpo = limpo.Replace(".", string.Empty).Replace(",", ".");
            }
            else if (limpo.Contains(','))
            {
                limpo = limpo.Replace(",", ".");
            }

            return decimal.TryParse(limpo, NumberStyles.Number, CultureInfo.InvariantCulture, out preco)
                && preco > 0
                && preco <= 999999.99m;
        }
    }
}
