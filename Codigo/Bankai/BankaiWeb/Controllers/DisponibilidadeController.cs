using BankaiWeb.Areas.Identity.Data;
using BankaiWeb.Mappers;
using BankaiWeb.Models;
using BankaiWeb.Utils;
using Core;
using Core.Service;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Linq;

namespace BankaiWeb.Controllers
{
    [Authorize(Roles = PerfilUsuario.ProfissionalOuAdmin)]
    public class DisponibilidadeController : Controller
    {
        private readonly IDisponibilidadeService disponibilidadeService;

        public DisponibilidadeController(IDisponibilidadeService disponibilidadeService)
        {
            this.disponibilidadeService = disponibilidadeService;
        }

        public IActionResult Index(uint? idPessoa)
        {
            var profissionalId = idPessoa
                ?? ResolverIdPessoaProfissionalLogado()
                ?? this.disponibilidadeService.GetFirstProfissionalId();
            ViewBag.IdPessoa = profissionalId ?? 0;

            if (!profissionalId.HasValue || !this.disponibilidadeService.IsProfissional(profissionalId.Value))
            {
                ViewBag.PessoaIndisponivel = true;
                return View(Enumerable.Empty<DisponibilidadeViewModel>());
            }

            ViewBag.PessoaIndisponivel = false;
            var disponibilidades = this.disponibilidadeService.GetByIdPessoa(profissionalId.Value);
            return View(DisponibilidadeMapper.ToViewModel(disponibilidades));
        }

        // Recebe a disponibilidade semanal enviada pela view.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult SalvarLote(List<DisponibilidadeViewModel>? disponibilidades, uint? idPessoa)
        {
            if (disponibilidades == null || disponibilidades.Count != 7)
            {
                return BadRequest();
            }

            uint profissionalId = idPessoa ?? disponibilidades[0].IdPessoa ?? 0;
            var diasEsperados = new HashSet<string> { "D", "SF", "TF", "QF", "QIF", "SXF", "S" };
            var diasEnviados = disponibilidades.Select(disponibilidade => disponibilidade.DiaSemana).ToHashSet();
            var idsExistentes = disponibilidades.Where(disponibilidade => disponibilidade.Id != 0)
                .Select(disponibilidade => disponibilidade.Id)
                .ToList();

            if (!diasEsperados.SetEquals(diasEnviados)
                || idsExistentes.Count != idsExistentes.Distinct().Count()
                || disponibilidades.Any(disponibilidade => disponibilidade.IdPessoa != profissionalId))
            {
                return BadRequest();
            }

            if (!ModelState.IsValid)
            {
                return RetornarIndexComErroSemanal(profissionalId, disponibilidades);
            }

            if (!this.disponibilidadeService.IsProfissional(profissionalId))
            {
                ViewBag.IdPessoa = profissionalId;
                ViewBag.PessoaIndisponivel = true;
                return View("Index", disponibilidades);
            }

            foreach (var disponibilidade in disponibilidades.Where(item => item.Id != 0))
            {
                var existente = this.disponibilidadeService.Get(disponibilidade.Id);
                if (existente == null)
                {
                    return NotFound();
                }

                if (existente.IdPessoa != profissionalId || existente.DiaSemana != disponibilidade.DiaSemana)
                {
                    return BadRequest();
                }
            }

            try
            {
                foreach (var disponibilidade in disponibilidades)
                {
                    var entity = DisponibilidadeMapper.ToEntity(disponibilidade);
                    if (disponibilidade.Id == 0)
                    {
                        this.disponibilidadeService.Create(entity);
                    }
                    else
                    {
                        this.disponibilidadeService.Edit(entity);
                    }
                }
            }
            catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                return RetornarIndexComErroSemanal(profissionalId, disponibilidades);
            }

            return RedirectToAction(nameof(Index), new { idPessoa = profissionalId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult BloquearData(uint idPessoa, DateTime? dataIndisponibilizade, string? descricaoIndisponibilidade)
        {
            if (!this.disponibilidadeService.IsProfissional(idPessoa))
            {
                ViewBag.IdPessoa = idPessoa;
                ViewBag.PessoaIndisponivel = true;
                return View("Index", Enumerable.Empty<DisponibilidadeViewModel>());
            }

            var atuais = this.disponibilidadeService.GetByIdPessoa(idPessoa).ToList();
            var motivo = descricaoIndisponibilidade?.Trim();

            if (!dataIndisponibilizade.HasValue)
            {
                ModelState.AddModelError(nameof(DisponibilidadeViewModel.DataIndisponibilizade), "Informe a data específica para o bloqueio.");
            }
            else
            {
                var dataEscolhida = dataIndisponibilizade.Value.Date;
                if (dataEscolhida < DateTime.Today)
                {
                    ModelState.AddModelError(nameof(DisponibilidadeViewModel.DataIndisponibilizade), "Não é permitido bloquear uma data passada.");
                }
                else if (atuais.Any(d => d.DataIndisponibilizade.HasValue && d.DataIndisponibilizade.Value.Date == dataEscolhida))
                {
                    ModelState.AddModelError(nameof(DisponibilidadeViewModel.DataIndisponibilizade), "Já existe um bloqueio cadastrado para esta data.");
                }
            }

            if (string.IsNullOrWhiteSpace(motivo))
            {
                ModelState.AddModelError(nameof(DisponibilidadeViewModel.DescricaoIndisponibilidade), "Informe o motivo da indisponibilidade.");
            }
            else if (motivo.Length > 255)
            {
                ModelState.AddModelError(nameof(DisponibilidadeViewModel.DescricaoIndisponibilidade), "O motivo da indisponibilidade deve ter no máximo 255 caracteres.");
            }

            if (!ModelState.IsValid)
            {
                return RetornarIndexComErroBloqueio(idPessoa, atuais, dataIndisponibilizade, motivo);
            }

            var dataBloqueio = dataIndisponibilizade!.Value.Date;
            var bloqueio = new Disponibilidade
            {
                IdPessoa = (int)idPessoa,
                StatusDisponibilidade = "ND",
                DiaSemana = ObterDiaSemanaSigla(dataBloqueio.DayOfWeek),
                HorarioInicio = TimeSpan.Zero,
                HorarioFim = new TimeSpan(23, 59, 0),
                DataIndisponibilizade = dataBloqueio,
                DescricaoIndisponibilidade = motivo
            };

            try
            {
                this.disponibilidadeService.Create(bloqueio);
            }
            catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                return RetornarIndexComErroBloqueio(idPessoa, atuais, dataIndisponibilizade, motivo);
            }

            return RedirectToAction(nameof(Index), new { idPessoa });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult RemoverBloqueio(uint id)
        {
            var bloqueio = this.disponibilidadeService.Get(id);
            if (bloqueio == null)
            {
                return NotFound();
            }

            this.disponibilidadeService.Delete(id);
            return RedirectToAction(nameof(Index), new { idPessoa = (uint)bloqueio.IdPessoa });
        }

        public IActionResult Details(uint id)
        {
            var disponibilidade = this.disponibilidadeService.Get(id);
            if (disponibilidade == null)
            {
                return NotFound();
            }

            return View(DisponibilidadeMapper.ToViewModel(disponibilidade));
        }

        public IActionResult Edit(uint id)
        {
            var disponibilidade = this.disponibilidadeService.Get(id);
            if (disponibilidade == null)
            {
                return NotFound();
            }

            return View(DisponibilidadeMapper.ToViewModel(disponibilidade));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(uint id, DisponibilidadeViewModel disponibilidadeViewModel)
        {
            if (id != disponibilidadeViewModel.Id)
            {
                return BadRequest();
            }

            if (!ModelState.IsValid)
            {
                return View(disponibilidadeViewModel);
            }

            var existente = this.disponibilidadeService.Get(id);
            if (existente == null)
            {
                return NotFound();
            }

            if (disponibilidadeViewModel.IdPessoa != (uint)existente.IdPessoa)
            {
                return BadRequest();
            }

            if (disponibilidadeViewModel.DataIndisponibilizade.HasValue)
            {
                var dataNova = disponibilidadeViewModel.DataIndisponibilizade.Value.Date;
                if (existente.DataIndisponibilizade?.Date != dataNova && dataNova < DateTime.Today)
                {
                    ModelState.AddModelError(nameof(DisponibilidadeViewModel.DataIndisponibilizade), "Não é permitido bloquear uma data passada.");
                    return View(disponibilidadeViewModel);
                }

                var jaExisteNaData = this.disponibilidadeService
                    .GetByIdPessoa((uint)existente.IdPessoa)
                    .Any(d => d.Id != (int)id
                        && d.DataIndisponibilizade.HasValue
                        && d.DataIndisponibilizade.Value.Date == dataNova);

                if (jaExisteNaData)
                {
                    ModelState.AddModelError(nameof(DisponibilidadeViewModel.DataIndisponibilizade), "Já existe um bloqueio cadastrado para esta data.");
                    return View(disponibilidadeViewModel);
                }
            }

            try
            {
                this.disponibilidadeService.Edit(DisponibilidadeMapper.ToEntity(disponibilidadeViewModel));
            }
            catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                return View(disponibilidadeViewModel);
            }

            return RedirectToAction(nameof(Index), new { idPessoa = disponibilidadeViewModel.IdPessoa });
        }

        public IActionResult Delete(uint id)
        {
            var disponibilidade = this.disponibilidadeService.Get(id);
            if (disponibilidade == null)
            {
                return NotFound();
            }

            return View(DisponibilidadeMapper.ToViewModel(disponibilidade));
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteConfirmed(uint id)
        {
            var disponibilidade = this.disponibilidadeService.Get(id);
            if (disponibilidade == null)
            {
                return NotFound();
            }

            this.disponibilidadeService.Delete(id);
            return RedirectToAction(nameof(Index), new { idPessoa = (uint)disponibilidade.IdPessoa });
        }

        private IActionResult RetornarIndexComErroSemanal(uint profissionalId, List<DisponibilidadeViewModel> disponibilidades)
        {
            var isProfissional = this.disponibilidadeService.IsProfissional(profissionalId);
            ViewBag.IdPessoa = profissionalId;
            ViewBag.PessoaIndisponivel = !isProfissional;
            ViewBag.ErroSemanal = true;

            var modeloCompleto = new List<DisponibilidadeViewModel>(disponibilidades);
            if (isProfissional)
            {
                var bloqueiosExistentes = this.disponibilidadeService
                    .GetByIdPessoa(profissionalId)
                    .Where(d => d.DataIndisponibilizade.HasValue);

                modeloCompleto.AddRange(DisponibilidadeMapper.ToViewModel(bloqueiosExistentes));
            }

            return View("Index", modeloCompleto);
        }

        private IActionResult RetornarIndexComErroBloqueio(
            uint idPessoa,
            IEnumerable<Disponibilidade> atuais,
            DateTime? dataIndisponibilizade,
            string? motivo)
        {
            ViewBag.IdPessoa = idPessoa;
            ViewBag.PessoaIndisponivel = false;
            ViewBag.ErroBloqueio = true;
            ViewBag.DataIndisponibilizade = dataIndisponibilizade?.ToString("yyyy-MM-dd");
            ViewBag.DescricaoIndisponibilidade = motivo;

            return View("Index", DisponibilidadeMapper.ToViewModel(atuais));
        }

        private static string ObterDiaSemanaSigla(DayOfWeek dia) => dia switch
        {
            DayOfWeek.Sunday => "D",
            DayOfWeek.Monday => "SF",
            DayOfWeek.Tuesday => "TF",
            DayOfWeek.Wednesday => "QF",
            DayOfWeek.Thursday => "QIF",
            DayOfWeek.Friday => "SXF",
            DayOfWeek.Saturday => "S",
            _ => "D"
        };

        private uint? ResolverIdPessoaProfissionalLogado()
        {
            var services = HttpContext?.RequestServices;
            if (services == null || User?.Identity?.IsAuthenticated != true || !User.IsInRole(PerfilUsuario.Profissional))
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
                return (uint)usuario.IdPessoa.Value;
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

            if (pessoa != null && pessoa.Id > 0)
            {
                usuario.IdPessoa = pessoa.Id;
                userManager.UpdateAsync(usuario).GetAwaiter().GetResult();
                return (uint)pessoa.Id;
            }

            return null;
        }
    }
}