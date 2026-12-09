using Microsoft.AspNetCore.Http;

namespace BankaiWeb.Utils
{
    public class ValidadorImagem
    {
        private static readonly string[] ExtensoesPermitidas = { ".jpg", ".jpeg", ".png", ".webp" };
        private static readonly string[] MimeTypesPermitidos = { "image/jpeg", "image/png", "image/webp" };
        private const long TamanhoMaximoBytes = 5 * 1024 * 1024; // 5 MB


        public static async Task<byte[]?> ValidarEConverterAsync(IFormFile? arquivo)
        {
            if (arquivo == null || arquivo.Length == 0)
                return null;

            // 1. Validação de Tamanho
            if (arquivo.Length > TamanhoMaximoBytes)
                throw new ArgumentException("A imagem deve ter no máximo 5 MB.");

            // 2. Validação da Extensão
            var extensao = Path.GetExtension(arquivo.FileName).ToLowerInvariant();
            if (string.IsNullOrEmpty(extensao) || !ExtensoesPermitidas.Contains(extensao))
                throw new ArgumentException("Formato de arquivo não suportado. Envie apenas imagens (.jpg, .jpeg, .png, .webp).");

            // 3. Validação do MIME Type (segurança contra renomeação de arquivos)
            if (!MimeTypesPermitidos.Contains(arquivo.ContentType.ToLowerInvariant()))
                throw new ArgumentException("O arquivo enviado não é uma imagem válida.");

            // 4. Conversão para byte[]
            using var ms = new MemoryStream();
            await arquivo.CopyToAsync(ms);
            return ms.ToArray();

        }
    }
}
