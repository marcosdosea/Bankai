using Core.DTO;

namespace BankaiWeb.Models
{
    public class PainelClienteViewModel
    {
        public string NomeUsuario { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public int? IdPessoa { get; set; }
        public int TotalAgendamentos { get; set; }
        public int AgendamentosAtivos { get; set; }
        public int AgendamentosConcluidos { get; set; }
        public List<AgendamentoDTO> Agendamentos { get; set; } = new();
        public HashSet<int> AgendamentosPendentesAvaliacao { get; set; } = new();
    }

    public class PainelProfissionalViewModel
    {
        public string NomeUsuario { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public int? IdPessoa { get; set; }
        public decimal Saldo { get; set; }
        public bool CertificadoValidado { get; set; }
        public double NotaMedia { get; set; }
        public int TotalAvaliacoes { get; set; }
        public List<AgendamentoDTO> ServicosComoProfissional { get; set; } = new();
        public List<AgendamentoDTO> ServicosComoCliente { get; set; } = new();
        public HashSet<int> AgendamentosPendentesAvaliacao { get; set; } = new();
    }

    public class PainelAdminViewModel
    {
        public string NomeUsuario { get; set; } = string.Empty;
        public int TotalPessoas { get; set; }
        public int TotalProfissionais { get; set; }
        public int TotalClientes { get; set; }
        public int TotalEspecialidades { get; set; }
        public int TotalServicos { get; set; }
        public int TotalAgendamentos { get; set; }
    }
}
