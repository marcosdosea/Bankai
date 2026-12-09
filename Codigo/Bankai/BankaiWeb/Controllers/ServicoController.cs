using BankaiWeb.Mappers;
using BankaiWeb.Models;
using Core.Service;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System;
using System.Linq;

namespace BankaiWeb.Controllers
{
    public class ServicoController : Controller
    {
        private readonly IServicoService servicoService;

        public ServicoController(IServicoService servicoService)
        {
            this.servicoService = servicoService;
        }

        // GET: Servico/Buscar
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
            if (ModelState.IsValid)
            {
                try
                {
                    var servico = ServicoMapper.ToEntity(servicoViewModel);
                    servicoService.Create(servico);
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
    }
}
