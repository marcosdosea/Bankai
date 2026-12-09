using BankaiWeb.Models;
using BankaiWeb.Utils;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace BankaiWeb.Controllers
{
    public class HomeController : Controller
    {
        public IActionResult Index()
        {
            if (User?.Identity?.IsAuthenticated == true)
            {
                if (User.IsInRole(PerfilUsuario.Administrador))
                {
                    return RedirectToAction("Admin", "Painel");
                }

                if (User.IsInRole(PerfilUsuario.Profissional))
                {
                    return RedirectToAction("Profissional", "Painel");
                }

                if (User.IsInRole(PerfilUsuario.Cliente))
                {
                    return RedirectToAction("Cliente", "Painel");
                }
            }

            return RedirectToAction("Buscar", "Servico");
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
