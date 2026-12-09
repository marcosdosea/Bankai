using BankaiWeb.Models;
using BankaiWeb.Utils;
using Core;
using Core.Service;
using MapsterMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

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
            //trabalha com o DTO
            var listaAgendamentos = _agendamentoService.GetAllByUser(idPessoa);
            return View(listaAgendamentos);
        }

        // GET: AgendamentoController/Details
        public ActionResult Details(int id)
        {
            Agendamento agendamento = _agendamentoService.Get(id);
            if(agendamento == null)
            {
                return NotFound();
            }
            AgendamentoViewModel agendamentoModel = _mapper.Map<AgendamentoViewModel>(agendamento);
            return View(agendamentoModel);
        }

        //GET: AgendamentoController/Create
        public ActionResult Create()
        {
            return View();
        }

        //POST: AgendamentoController/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Create(AgendamentoViewModel agendamentoViewModel)
        {
            //é necessario, pois data é tratado depois e não na viewmodel, ja que nao aparecerá o campo
            //no formulário
            ModelState.Remove(nameof(agendamentoViewModel.Data));
            ModelState.Remove(nameof(agendamentoViewModel.Foto));

            if (!ModelState.IsValid)
                return View(agendamentoViewModel);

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

            try
            {
                await _agendamentoService.Create(agendamento);
            }
            catch (InvalidOperationException ex)
            {
                ModelState.AddModelError("", ex.Message);
                return View(agendamentoViewModel);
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

            return RedirectToAction(nameof(Index), new {idPessoa});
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

            return RedirectToAction(nameof(Index), new {idPessoa});
        }
    }

}
