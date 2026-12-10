using System;
using System.Linq;
using Core;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Core.Service;
using BankaiWeb.Models;
using BankaiWeb.Mappers;

namespace BankaiWeb.Controllers
{
    [Authorize]
    public class PagamentoController : Controller
    {
        private readonly IPagamentoService _pagamentoService;
        public PagamentoController(IPagamentoService pagamentoService)
        {
            _pagamentoService = pagamentoService;
        }

        public IActionResult Index()
        {
            var pagamentos = _pagamentoService.GetAll();
            var viewModel = PagamentoMapper.ToViewModel(pagamentos);
            return View(viewModel);
        }

        public IActionResult Details(int id)
        {
            var pagamento = _pagamentoService.Get(id);
            if (pagamento == null)
            {
                return NotFound();
            }
            var viewModel = PagamentoMapper.ToViewModel(pagamento);
            return View(viewModel);
        }

        [HttpGet]
        public IActionResult RealizarPagamento(int idAgendamento, decimal valor = 0, string servico = "", string profissional = "")
        {
            if (idAgendamento > 0 && (valor <= 0 || string.IsNullOrWhiteSpace(servico) || string.IsNullOrWhiteSpace(profissional)))
            {
                var bankaiContext = HttpContext?.RequestServices?.GetService<BankaiContext>();
                if (bankaiContext != null)
                {
                    var agendamento = bankaiContext.Agendamentos
                        .AsNoTracking()
                        .Include(a => a.IdProfissionalNavigation)
                        .Include(a => a.IdOrcamentoNavigation)
                        .Include(a => a.Agendamentoservicos)
                            .ThenInclude(ags => ags.IdServicoNavigation)
                        .FirstOrDefault(a => a.Id == idAgendamento);

                    if (agendamento != null)
                    {
                        if (string.IsNullOrWhiteSpace(profissional))
                        {
                            profissional = agendamento.IdProfissionalNavigation?.Nome ?? string.Empty;
                        }

                        if (string.IsNullOrWhiteSpace(servico))
                        {
                            var nomesServicos = agendamento.Agendamentoservicos
                                .Select(ags => ags.IdServicoNavigation?.Nome)
                                .Where(n => !string.IsNullOrWhiteSpace(n))
                                .ToList();

                            servico = nomesServicos.Count > 0
                                ? string.Join(", ", nomesServicos)
                                : "Serviço Agendado";
                        }

                        if (valor <= 0)
                        {
                            if (agendamento.IdOrcamentoNavigation != null && agendamento.IdOrcamentoNavigation.ValorProposto > 0)
                            {
                                valor = agendamento.IdOrcamentoNavigation.ValorProposto;
                            }
                            else
                            {
                                var idsServicos = agendamento.Agendamentoservicos
                                    .Select(ags => ags.IdServico)
                                    .ToList();

                                if (idsServicos.Count > 0)
                                {
                                    valor = bankaiContext.Profissionalservicos
                                        .AsNoTracking()
                                        .Where(ps => ps.IdPessoa == agendamento.IdProfissional && idsServicos.Contains(ps.IdServico))
                                        .Sum(ps => ps.Preco);
                                }
                            }
                        }
                    }
                }
            }

            var viewModel = new PagamentoViewModel
            {
                CodigoAgendamento = idAgendamento,
                ValorTransacao = valor,
                ServicoAdquirido = servico,
                NomeProfissional = profissional,
                FormaPagamento = "CC", // Padrão Cartão de Crédito (CC)
                StatusPagamento = "AP" // Padrão Agurdando Processamento (AP)
            };
            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult RealizarPagamento(PagamentoViewModel pagamentoViewModel)
        {
            if (!ModelState.IsValid)
            {
                return View(pagamentoViewModel);
            }
            
            try
            {
                var pagamento = PagamentoMapper.ToEntity(pagamentoViewModel);
                var pagamentoProcessado = _pagamentoService.RealizarPagamento(pagamento);

                return RedirectToAction(nameof(Details), new { id = pagamentoProcessado.Id });
            }
            catch (Exception ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                return View(pagamentoViewModel);
            }
        }

        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(PagamentoViewModel pagamentoViewModel)
        {
            if (ModelState.IsValid)
            {
                var pagamento = PagamentoMapper.ToEntity(pagamentoViewModel);
                _pagamentoService.Create(pagamento);
                return RedirectToAction(nameof(Index));
            }
            return View(pagamentoViewModel);
        }

        public IActionResult Edit(int id)
        {
            var pagamento = _pagamentoService.Get(id);
            if (pagamento == null)
            {
                return NotFound();
            }
            var viewModel = PagamentoMapper.ToViewModel(pagamento);
            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(int id, PagamentoViewModel pagamentoViewModel)
        {
            if (id != pagamentoViewModel.Codigo)
            {
                return BadRequest();
            }

            if (ModelState.IsValid)
            {
                var pagamento = PagamentoMapper.ToEntity(pagamentoViewModel);
                _pagamentoService.Edit(pagamento);
                return RedirectToAction(nameof(Index));
            }
            return View(pagamentoViewModel);
        }

        public IActionResult Delete(int id)
        {
            var pagamento = _pagamentoService.Get(id);
            if (pagamento == null)
            {
                return NotFound();
            }
            var viewModel = PagamentoMapper.ToViewModel(pagamento);
            return View(viewModel);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteConfirmed(int id)
        {
            var pagamento = _pagamentoService.Get(id);
            if (pagamento == null)
            {
                return NotFound();
            }
            _pagamentoService.Delete(id);
            return RedirectToAction(nameof(Index));
        }
    }
}
