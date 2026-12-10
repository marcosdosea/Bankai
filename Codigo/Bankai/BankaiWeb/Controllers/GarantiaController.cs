using BankaiWeb.Mappers;
using BankaiWeb.Models;
using BankaiWeb.Utils;
using Core;
using Core.Service;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Service;

namespace BankaiWeb.Controllers
{
    [Authorize]
    public class GarantiaController : Controller
    {
        private readonly IGarantiaService garantiaService;
        private readonly BankaiContext context;
        
        public GarantiaController(IGarantiaService garantiaService, BankaiContext context)
        {
            this.garantiaService = garantiaService;
            this.context = context;
        }

        // GET: Garantia
        public ActionResult Index()
        {
            var chamados = garantiaService.GetAll();
            var chamadosViewModel = GarantiaMapper.ToViewModel(chamados);
            return View(chamadosViewModel);
        }

        // GET: Garantia/Details/5
        public ActionResult Details(uint id)
        {
            var chamado = garantiaService.Get(id);
            var chamadoViewModel = chamado != null ? GarantiaMapper.ToViewModel(chamado) : new GarantiaViewModel();
            return View(chamadoViewModel);
        }

        // GET: Garantia/Create
        public ActionResult Create()
        {
            var garantiaViewModel = new GarantiaViewModel
            {
                DataChamado = DateTime.Now,
                StatusGarantia = "S"
            };

            var idAgendamentoQuery = HttpContext?.Request?.Query["idAgendamento"].ToString();
            if (int.TryParse(idAgendamentoQuery, out var idAgendamento) && idAgendamento > 0)
            {
                garantiaViewModel.IdAgendamento = idAgendamento;
            }

            return View(garantiaViewModel);
        }

        // POST: Garantia/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Create(GarantiaViewModel garantiaViewModel)
        {
            ModelState.Remove(nameof(garantiaViewModel.Foto));

            try
            {
                garantiaViewModel.Foto = await ValidadorImagem.ValidarEConverterAsync(garantiaViewModel.FotoUpload);
            }
            catch (ArgumentException ex)
            {
                ModelState.AddModelError("", ex.Message);
                return View(garantiaViewModel);
            }

            if (!ModelState.IsValid)
                return View(garantiaViewModel);

            try
            {
                var chamado = GarantiaMapper.ToEntity(garantiaViewModel);
                garantiaService.Create(chamado);
                return RedirectToAction(nameof(Index));
            }
            catch (ArgumentException ex)
            {
                ModelState.AddModelError("", ex.Message);
                return View(garantiaViewModel);
            }
            catch (InvalidOperationException ex)
            {
                ModelState.AddModelError("", ex.Message);
                return View(garantiaViewModel);
            }
        }

        // GET: Garantia/Edit/5
        public ActionResult Edit(uint id)
        {
            var chamado = garantiaService.Get(id);
            var chamadoViewModel = chamado != null ? GarantiaMapper.ToViewModel(chamado) : new GarantiaViewModel();
            return View(chamadoViewModel);
        }

        // POST: Garantia/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(GarantiaViewModel garantiaViewModel)
        {
            if (ModelState.IsValid)
            {
                var chamado = GarantiaMapper.ToEntity(garantiaViewModel);
                garantiaService.Edit(chamado);
                return RedirectToAction(nameof(Index));
            }
            return View(garantiaViewModel);
        }

        // GET: Garantia/Delete/5
        public ActionResult Delete(uint id)
        {
            var chamado = garantiaService.Get(id);
            var chamadoViewModel = chamado != null ? GarantiaMapper.ToViewModel(chamado) : new GarantiaViewModel();
            return View(chamadoViewModel);
        }

        // POST: Garantia/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Delete(GarantiaViewModel garantiaViewModel)
        {
            garantiaService.Delete((uint)garantiaViewModel.Id);
            return RedirectToAction(nameof(Index));
        }

        // Get: Agendamento/BuscarAgendamentoPorId
        [HttpGet]
        public IActionResult ObterDetalhesAgendamento(int id)
        {
            if (id <= 0)
                return NotFound();

            var agendamento = context.Agendamentos
                .Where(a => a.Id == id)
                .Select(a => new
                {
                    a.Id,
                    DataFinal = (DateTime?)a.HorarioFim ?? a.Data,
                    NomeTecnico = a.IdProfissionalNavigation != null ? a.IdProfissionalNavigation.Nome : null,
                    NomeServico = a.Agendamentoservicos
                                    .Select(es => es.IdServicoNavigation.Nome)
                                    .FirstOrDefault(),
                    ValorTransacao = a.Pagamentos
                                     .Select(p => (decimal?)p.ValorTransacao)
                                     .FirstOrDefault()
                })
                .FirstOrDefault();

            if (agendamento == null)
                return NotFound();

            var resultado = new
            {
                codigo = $"#BKS-{agendamento.Id}",
                servico = agendamento.NomeServico ?? "Serviço Corretivo",
                tecnico = agendamento.NomeTecnico ?? "Técnico Alocado",
                conclusao = agendamento.DataFinal.ToString("dd/MM/yyyy HH:mm"),
                valor = agendamento.ValorTransacao.HasValue ? $"R$ {agendamento.ValorTransacao.Value:F2}" : "R$ 0,00"
            };

            return Json(resultado);
        }
    }
}
