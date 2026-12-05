using System;
using System.Collections.Generic;
using System.Text;

namespace Service.Utils
{
    public static class ValidadorImagem
    {
        private static readonly string[] extensoesPermitidas = { ".jpg", ".jpeg", ".png", ".webp" };
        private static readonly string[] mimeTypesPermitidos = { "image/jpeg", "image/png", "image/webp" };
        private const long tamanhoMaximoArquivoBytes = 5 * 1024 * 1024; // 5 MB

        /// <summary>
        /// Valida se o arquivo é uma imagem suportada e converte para byte[].
        /// </summary>
        /// <param name="arquivo"></param>
        /// <returns></returns>
        /// <exception cref="ArgumentException"></exception>
        public static async Task<byte[]?> ValidarEConverterAsync(IFormFile? arquivo)
        {
            if (arquivo == null || arquivo.Length == 0)
                return null;

            if (arquivo.Length > TamanhoMaximoBytes)
                throw new ArgumentException("A imagem deve ter no máximo 5 MB.");

            var extensao = Path.GetExtension(arquivo.FileName).ToLowerInvariant();
            if (string.IsNullOrEmpty(extensao) || !ExtensoesPermitidas.Contains(extensao))
                throw new ArgumentException("Formato de arquivo não suportado. Envie apenas imagens (.jpg, .jpeg, .png, .webp).");

            if (!MimeTypesPermitidos.Contains(arquivo.ContentType.ToLowerInvariant()))
                throw new ArgumentException("O arquivo enviado não é uma imagem válida.");

            using var ms = new MemoryStream();
            await arquivo.CopyToAsync(ms);
            return ms.ToArray();
        }
    }
}
}
