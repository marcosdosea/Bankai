using BankaiWeb.Utils;
using Microsoft.AspNetCore.Http;
using Moq;
using System;
using System.Collections.Generic;
using System.Text;

namespace BankaiWebTests
{
    [TestClass]
    public class ValidadorImagemTests
    {
        [TestMethod]
        public async Task ValidarEConverterAsync_ArquivoNulo_DeveRetornarNulo()
        {
            // Act
            var resultado = await ValidadorImagem.ValidarEConverterAsync(null);

            // Assert
            Assert.IsNull(resultado);
        }

        [TestMethod]
        public async Task ValidarEConverterAsync_ExtensaoInvalida_DeveLancarArgumentException()
        {
            // Arrange 
            var fileMock = new Mock<IFormFile>();
            fileMock.Setup(f => f.FileName).Returns("documento.pdf");
            fileMock.Setup(f => f.Length).Returns(1024);
            fileMock.Setup(f => f.ContentType).Returns("application/pdf");

            // Act & Assert
            var ex = await Assert.ThrowsAsync<ArgumentException>(() =>
                ValidadorImagem.ValidarEConverterAsync(fileMock.Object));

            Assert.Contains("Formato de arquivo não suportado", ex.Message);
        }

        [TestMethod]
        public async Task ValidarEConverterAsync_TamanhoExcedido_DeveLancarArgumentException()
        {
            // Arrange 
            var fileMock = new Mock<IFormFile>();
            fileMock.Setup(f => f.FileName).Returns("imagem_gigante.png");
            fileMock.Setup(f => f.Length).Returns(6 * 1024 * 1024); // 6 MB
            fileMock.Setup(f => f.ContentType).Returns("image/png");

            // Act & Assert
            var ex = await Assert.ThrowsAsync<ArgumentException>(() =>
                ValidadorImagem.ValidarEConverterAsync(fileMock.Object));

            Assert.Contains("máximo 5 MB", ex.Message);
        }

        [TestMethod]
        public async Task ValidarEConverterAsync_ImagemValida_DeveRetornarByteArray()
        {
            // Arrange 
            var content = "conteudo da imagem ficticia";
            var fileName = "evidencia.png";
            var stream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(content));

            var fileMock = new Mock<IFormFile>();
            fileMock.Setup(f => f.FileName).Returns(fileName);
            fileMock.Setup(f => f.Length).Returns(stream.Length);
            fileMock.Setup(f => f.ContentType).Returns("image/png");
            fileMock.Setup(f => f.CopyToAsync(It.IsAny<Stream>(), default))
                    .Returns((Stream target, CancellationToken token) => stream.CopyToAsync(target, token));

            // Act
            var resultado = await ValidadorImagem.ValidarEConverterAsync(fileMock.Object);

            // Assert
            Assert.IsNotNull(resultado);
            Assert.IsTrue(resultado.Length > 0);
        }
    }
}
