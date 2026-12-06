using Mapster;
using System.ComponentModel.DataAnnotations;

namespace BankaiWeb.Models
{
    public class GarantiaViewModel
    {
        [Key]
        [Display(Name = "ID")]
        public int Id { get; set; }

        [Required(ErrorMessage = "O agendamento é obrigatório.")]
        [Display(Name = "Agendamento")]
        public int IdAgendamento { get; set; }

        [Required(ErrorMessage = "A descrição do chamado de garantia é obrigatória.")]
        [StringLength(300, ErrorMessage = "A descrição do chamado de garantia não pode exceder 300 caracteres.")]
        [Display(Name = "Descrição")]
        public string Descricao { get; set; }

        [Display(Name = "Data do Chamado")]
        [DataType(DataType.DateTime)]
        public DateTime DataChamado { get; set; } = DateTime.Now;

        [Display(Name = "Status")]
        public string StatusGarantia { get; set; } = "S";

        [Display(Name = "Descrição do Status")]
        public string StatusGarantiaDescricao => StatusGarantia switch
        {
            "S" => "Solicitada",
            "A" => "Agendada",
            "R" => "Em Rota",
            "E" => "Em Execução",
            "C" => "Concluída",
        };

        [AdaptIgnore]
        public IFormFile? FotoUpload { get; set; }
        public byte[]? Foto { get; set; }
    }
}
