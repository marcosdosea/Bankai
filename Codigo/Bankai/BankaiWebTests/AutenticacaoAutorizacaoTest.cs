using BankaiWeb.Areas.Identity.Data;
using BankaiWeb.Controllers;
using BankaiWeb.Helpers;
using BankaiWeb.Models;
using BankaiWeb.Utils;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Moq;
using System.Reflection;
using System.Security.Claims;

namespace BankaiWebTests
{
    [TestClass]
    public class AutenticacaoAutorizacaoTest
    {
        [TestMethod]
        public void PerfilUsuario_AutoCadastro_DevePermitirApenasClienteEProfissional()
        {
            Assert.IsTrue(PerfilUsuario.EhPerfilAutoCadastroValido(PerfilUsuario.Cliente));
            Assert.IsTrue(PerfilUsuario.EhPerfilAutoCadastroValido(PerfilUsuario.Profissional));
            Assert.IsFalse(PerfilUsuario.EhPerfilAutoCadastroValido(PerfilUsuario.Administrador));
            Assert.IsFalse(PerfilUsuario.EhPerfilAutoCadastroValido("Outro"));
            Assert.IsFalse(PerfilUsuario.EhPerfilAutoCadastroValido(string.Empty));
            Assert.IsFalse(PerfilUsuario.EhPerfilAutoCadastroValido(null));
        }

        [TestMethod]
        public void ServicoController_DeveExigirProfissionalOuAdminNaClasseELiberarRotasPublicas()
        {
            var authorizeClasse = typeof(ServicoController).GetCustomAttribute<AuthorizeAttribute>();
            Assert.IsNotNull(authorizeClasse);
            Assert.AreEqual(PerfilUsuario.ProfissionalOuAdmin, authorizeClasse.Roles);

            var buscarMethod = typeof(ServicoController).GetMethod(nameof(ServicoController.Buscar));
            var profissionaisMethod = typeof(ServicoController).GetMethod(nameof(ServicoController.ProfissionaisDisponiveis));
            var perfilProfissionalMethod = typeof(ServicoController).GetMethod(nameof(ServicoController.PerfilProfissional));

            Assert.IsNotNull(buscarMethod?.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.IsNotNull(profissionaisMethod?.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.IsNotNull(perfilProfissionalMethod?.GetCustomAttribute<AllowAnonymousAttribute>());

            var ofertarMethod = typeof(ServicoController).GetMethod(nameof(ServicoController.OfertarServico));
            var removerOfertaMethod = typeof(ServicoController).GetMethod(nameof(ServicoController.RemoverOfertaServico));

            Assert.AreEqual(PerfilUsuario.Profissional, ofertarMethod?.GetCustomAttribute<AuthorizeAttribute>()?.Roles);
            Assert.IsNotNull(ofertarMethod?.GetCustomAttribute<HttpPostAttribute>());
            Assert.IsNotNull(ofertarMethod?.GetCustomAttribute<ValidateAntiForgeryTokenAttribute>());

            Assert.AreEqual(PerfilUsuario.Profissional, removerOfertaMethod?.GetCustomAttribute<AuthorizeAttribute>()?.Roles);
            Assert.IsNotNull(removerOfertaMethod?.GetCustomAttribute<HttpPostAttribute>());
            Assert.IsNotNull(removerOfertaMethod?.GetCustomAttribute<ValidateAntiForgeryTokenAttribute>());
        }

        [TestMethod]
        public void ControllersProtegidas_DevemPossuirAtributosAuthorizeERolesEsperados()
        {
            Assert.AreEqual(
                PerfilUsuario.Administrador,
                typeof(EspecialidadeController).GetCustomAttribute<AuthorizeAttribute>()?.Roles);

            Assert.AreEqual(
                PerfilUsuario.ProfissionalOuAdmin,
                typeof(DisponibilidadeController).GetCustomAttribute<AuthorizeAttribute>()?.Roles);

            var pagamentoAuthorize = typeof(PagamentoController).GetCustomAttribute<AuthorizeAttribute>();
            Assert.IsNotNull(pagamentoAuthorize);
            Assert.IsNull(pagamentoAuthorize.Roles);

            var avaliarAuthorize = typeof(AvaliarController).GetCustomAttribute<AuthorizeAttribute>();
            Assert.IsNotNull(avaliarAuthorize);
            Assert.IsNull(avaliarAuthorize.Roles);

            var avaliarCreateGet = typeof(AvaliarController).GetMethod(nameof(AvaliarController.Create), new[] { typeof(int) });
            Assert.IsNull(avaliarCreateGet?.GetCustomAttribute<AuthorizeAttribute>());

            var agendamentoAuthorize = typeof(AgendamentoController).GetCustomAttribute<AuthorizeAttribute>();
            Assert.IsNotNull(agendamentoAuthorize);
            Assert.IsNull(agendamentoAuthorize.Roles);

            var agendamentoIniciar = typeof(AgendamentoController).GetMethod(nameof(AgendamentoController.Iniciar));
            Assert.AreEqual(
                PerfilUsuario.ProfissionalOuAdmin,
                agendamentoIniciar?.GetCustomAttribute<AuthorizeAttribute>()?.Roles);

            var agendamentoCreateGet = typeof(AgendamentoController).GetMethod(nameof(AgendamentoController.Create), Type.EmptyTypes);
            var agendamentoConcluir = typeof(AgendamentoController).GetMethod(nameof(AgendamentoController.Concluir));
            Assert.IsNull(agendamentoCreateGet?.GetCustomAttribute<AuthorizeAttribute>());
            Assert.IsNull(agendamentoConcluir?.GetCustomAttribute<AuthorizeAttribute>());

            Assert.IsNotNull(typeof(GarantiaController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.IsNotNull(typeof(OrcamentoController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.IsNotNull(typeof(PessoaController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.IsNull(typeof(HomeController).GetCustomAttribute<AuthorizeAttribute>());

            var pessoaIndex = typeof(PessoaController).GetMethod(nameof(PessoaController.Index));
            Assert.AreEqual(
                PerfilUsuario.Administrador,
                pessoaIndex?.GetCustomAttribute<AuthorizeAttribute>()?.Roles);
        }

        [TestMethod]
        public void PainelController_DeveExigirRolesCorretosPorPainel()
        {
            var clienteMethod = typeof(PainelController).GetMethod(nameof(PainelController.Cliente));
            var profissionalMethod = typeof(PainelController).GetMethod(nameof(PainelController.Profissional));
            var adminMethod = typeof(PainelController).GetMethod(nameof(PainelController.Admin));

            Assert.AreEqual(PerfilUsuario.Cliente, clienteMethod?.GetCustomAttribute<AuthorizeAttribute>()?.Roles);
            Assert.AreEqual(PerfilUsuario.Profissional, profissionalMethod?.GetCustomAttribute<AuthorizeAttribute>()?.Roles);
            Assert.AreEqual(PerfilUsuario.Administrador, adminMethod?.GetCustomAttribute<AuthorizeAttribute>()?.Roles);
        }

        [TestMethod]
        public void HomeController_Index_DeveRedirecionarPorEstadoERole()
        {
            var controllerAnonimo = CriarHomeControllerComUsuario(null);
            var resAnonimo = controllerAnonimo.Index() as RedirectToActionResult;
            Assert.IsNotNull(resAnonimo);
            Assert.AreEqual("Buscar", resAnonimo.ActionName);
            Assert.AreEqual("Servico", resAnonimo.ControllerName);

            var controllerCliente = CriarHomeControllerComUsuario(PerfilUsuario.Cliente);
            var resCliente = controllerCliente.Index() as RedirectToActionResult;
            Assert.IsNotNull(resCliente);
            Assert.AreEqual("Cliente", resCliente.ActionName);
            Assert.AreEqual("Painel", resCliente.ControllerName);

            var controllerProfissional = CriarHomeControllerComUsuario(PerfilUsuario.Profissional);
            var resProfissional = controllerProfissional.Index() as RedirectToActionResult;
            Assert.IsNotNull(resProfissional);
            Assert.AreEqual("Profissional", resProfissional.ActionName);
            Assert.AreEqual("Painel", resProfissional.ControllerName);

            var controllerAdmin = CriarHomeControllerComUsuario(PerfilUsuario.Administrador);
            var resAdmin = controllerAdmin.Index() as RedirectToActionResult;
            Assert.IsNotNull(resAdmin);
            Assert.AreEqual("Admin", resAdmin.ActionName);
            Assert.AreEqual("Painel", resAdmin.ControllerName);
        }

        [TestMethod]
        public async Task IdentitySeed_GarantirPerfisAsync_DeveCriarApenasPerfisAusentes()
        {
            var storeMock = new Mock<IRoleStore<IdentityRole>>();
            var roleManagerMock = new Mock<RoleManager<IdentityRole>>(
                storeMock.Object,
                Array.Empty<IRoleValidator<IdentityRole>>(),
                new UpperInvariantLookupNormalizer(),
                new IdentityErrorDescriber(),
                Mock.Of<ILogger<RoleManager<IdentityRole>>>());

            roleManagerMock.Setup(r => r.RoleExistsAsync(PerfilUsuario.Administrador)).ReturnsAsync(true);
            roleManagerMock.Setup(r => r.RoleExistsAsync(PerfilUsuario.Profissional)).ReturnsAsync(false);
            roleManagerMock.Setup(r => r.RoleExistsAsync(PerfilUsuario.Cliente)).ReturnsAsync(false);
            roleManagerMock.Setup(r => r.CreateAsync(It.IsAny<IdentityRole>())).ReturnsAsync(IdentityResult.Success);

            await IdentitySeed.GarantirPerfisAsync(roleManagerMock.Object);

            roleManagerMock.Verify(r => r.CreateAsync(It.Is<IdentityRole>(role => role.Name == PerfilUsuario.Administrador)), Times.Never);
            roleManagerMock.Verify(r => r.CreateAsync(It.Is<IdentityRole>(role => role.Name == PerfilUsuario.Profissional)), Times.Once);
            roleManagerMock.Verify(r => r.CreateAsync(It.Is<IdentityRole>(role => role.Name == PerfilUsuario.Cliente)), Times.Once);
        }

        [TestMethod]
        public async Task EmailSender_QuandoSmtpNaoConfigurado_NaoDeveLancarExcecao()
        {
            var config = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Smtp:Host"] = "",
                    ["Smtp:Port"] = "587"
                })
                .Build();

            var loggerMock = new Mock<ILogger<EmailSender>>();
            var sender = new EmailSender(config, loggerMock.Object);

            await sender.SendEmailAsync("usuario@bankai.com", "Teste", "<p>Mensagem</p>");
        }

        [TestMethod]
        public void MensagensIdentityPortugues_DeveRetornarDescricoesEmPortugues()
        {
            var describer = new MensagensIdentityPortugues();

            var erroSenhaCurta = describer.PasswordTooShort(8);
            var erroEmailDuplicado = describer.DuplicateEmail("teste@bankai.com");

            StringAssert.Contains(erroSenhaCurta.Description, "8 caracteres");
            StringAssert.Contains(erroEmailDuplicado.Description, "teste@bankai.com");
        }

        private static HomeController CriarHomeControllerComUsuario(string? role)
        {
            var identity = string.IsNullOrEmpty(role)
                ? new ClaimsIdentity()
                : new ClaimsIdentity(
                    new[]
                    {
                        new Claim(ClaimTypes.Name, "usuario@bankai.com"),
                        new Claim(ClaimTypes.Role, role)
                    },
                    "TestAuth");

            return new HomeController
            {
                ControllerContext = new ControllerContext
                {
                    HttpContext = new DefaultHttpContext
                    {
                        User = new ClaimsPrincipal(identity)
                    }
                }
            };
        }
    }
}
