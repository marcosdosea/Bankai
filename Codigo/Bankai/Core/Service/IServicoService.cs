using Core.DTO;
using System;
using System.Collections.Generic;

namespace Core.Service
{
    public interface IServicoService
    {
        int Create(Servico servico);
        void Edit(Servico servico);
        void Delete(int id);
        Servico? Get(int id);
        IEnumerable<Servico> GetAll();
        IEnumerable<Servico> GetByNome(string nome);

        /// <summary>
        /// Lista as especialidades disponíveis no catálogo ordenadas por nome.
        /// </summary>
        IEnumerable<Especialidade> ObterEspecialidades();

        /// <summary>
        /// Busca serviços do catálogo aplicando filtros opcionais de termo, especialidade, data desejada
        /// e restrição de exibir apenas serviços com profissionais disponíveis.
        /// </summary>
        IEnumerable<ServicoBuscaDTO> BuscarServicos(
            string? termo,
            int? idEspecialidade,
            DateTime? dataDesejada,
            bool apenasComProfissionais = false);

        /// <summary>
        /// Busca profissionais que oferecem um serviço específico, com filtros de verificação, disponibilidade na data,
        /// preço máximo, cidade/bairro e ordenação.
        /// </summary>
        IEnumerable<ProfissionalDisponivelDTO> BuscarProfissionaisPorServico(
            int idServico,
            DateTime? dataDesejada,
            string? ordenarPor = "melhor_avaliado",
            bool apenasVerificados = false,
            bool apenasDisponiveisNaData = false,
            decimal? precoMaximo = null,
            string? cidade = null);

        /// <summary>
        /// Obtém o mapa de serviços ofertados pelo profissional e seus respectivos preços.
        /// </summary>
        IDictionary<int, decimal> ObterPrecosServicosDoProfissional(int idPessoa);

        /// <summary>
        /// Vincula (ou atualiza o preço de) um serviço ofertado por um profissional.
        /// </summary>
        void VincularProfissionalServico(int idPessoa, int idServico, decimal preco);

        /// <summary>
        /// Remove o vínculo de oferta de um serviço para o profissional informado.
        /// </summary>
        void DesvincularProfissionalServico(int idPessoa, int idServico);
    }
}
