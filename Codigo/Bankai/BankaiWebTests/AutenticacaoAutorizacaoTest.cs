using BankaiWeb.Areas.Identity.Data;
using BankaiWeb.Controllers;
using BankaiWeb.Helpers;
using BankaiWeb.Utils;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Moq;
using System.Reflection;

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
        public void ServicoController_DeveExigirProfissionalOuAdminNaClasseELiberarBuscaPublica()
        {
            var authorizeClasse = typeof(ServicoController).GetCustomAttribute<AuthorizeAttribute>();
            Assert.IsNotNull(authorizeClasse);
            Assert.AreEqual(PerfilUsuario.ProfissionalOuAdmin, authorizeClasse.Roles);

            var buscarMethod = typeof(ServicoController).GetMethod(nameof(ServicoController.Buscar));
            var profissionaisMethod = typeof(ServicoController).GetMethod(nameof(ServicoController.ProfissionaisDisponiveis));

            Assert.IsNotNull(buscarMethod?.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.IsNotNull(profissionaisMethod?.GetCustomAttribute<AllowAnonymousAttribute>());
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

            Assert.AreEqual(
                PerfilUsuario.ClienteOuAdmin,
                typeof(PagamentoController).GetCustomAttribute<AuthorizeAttribute>()?.Roles);

            Assert.IsNotNull(typeof(AgendamentoController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.IsNotNull(typeof(GarantiaController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.IsNotNull(typeof(OrcamentoController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.IsNotNull(typeof(AvaliarController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.IsNotNull(typeof(PessoaController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.IsNull(typeof(HomeController).GetCustomAttribute<AuthorizeAttribute>());

            var pessoaIndex = typeof(PessoaController).GetMethod(nameof(PessoaController.Index));
            Assert.AreEqual(
                PerfilUsuario.Administrador,
                pessoaIndex?.GetCustomAttribute<AuthorizeAttribute>()?.Roles);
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

            var erroSenhaCurta = describer.PasswordTooShort(6);
            var erroEmailDuplicado = describer.DuplicateEmail("teste@bankai.com");

            StringAssert.Contains(erroSenhaCurta.Description, "6 caracteres");
            StringAssert.Contains(erroEmailDuplicado.Description, "teste@bankai.com");
        }
    }
}
