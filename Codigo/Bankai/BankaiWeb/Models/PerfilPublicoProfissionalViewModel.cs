namespace BankaiWeb.Models
{
    public class PerfilPublicoProfissionalViewModel
    {
        public int IdProfissional { get; set; }
        public string Nome { get; set; } = string.Empty;
        public bool Verificado { get; set; }
        public string Bairro { get; set; } = string.Empty;
        public string Cidade { get; set; } = string.Empty;
        public string Estado { get; set; } = string.Empty;
        public double NotaMedia { get; set; }
        public int TotalAvaliacoes { get; set; }
        public List<ServicoPublicoProfissionalItemViewModel> Servicos { get; set; } = new();
        public List<AvaliacaoPublicaItemViewModel> AvaliacoesRecentes { get; set; } = new();
    }

    public class ServicoPublicoProfissionalItemViewModel
    {
        public int IdServico { get; set; }
        public string NomeServico { get; set; } = string.Empty;
        public string NomeEspecialidade { get; set; } = string.Empty;
        public decimal Preco { get; set; }
    }

    public class AvaliacaoPublicaItemViewModel
    {
        public double NotaMedia { get; set; }
        public string? Depoimento { get; set; }
        public DateTime? DataServico { get; set; }
    }
}
