using BeachGroupAPI.DAL;
using BeachGroupAPI.DTO;
using BeachGroupAPI.Model;
using MySqlConnector;

namespace BeachGroupAPI.Services;

public class ReservaService
{
    private readonly ReservaRepository _reservaRepository;
    private readonly UsuarioRepository _usuarioRepository;
    private readonly QuadraRepository _quadraRepository;

    public ReservaService(
        ReservaRepository reservaRepository,
        UsuarioRepository usuarioRepository,
        QuadraRepository quadraRepository)
    {
        _reservaRepository = reservaRepository;
        _usuarioRepository = usuarioRepository;
        _quadraRepository = quadraRepository;
    }

    // Retorna a reserva criada, ou null + a mensagem de erro que vai para o front
    public async Task<(Reserva? Reserva, string? Erro)> CriarAsync(CriarReservaDto dto)
    {
        //valida horário
        if (dto.HorInicio < 6 || dto.HorInicio > 23)
        {
            return (null, "Horário inválido. As reservas são das 6h às 23h.");
        }

        // valida data/hora no passado
        var agora = DateTime.Now;
        if (dto.DatReserva.Date < agora.Date
            || (dto.DatReserva.Date == agora.Date && dto.HorInicio <= agora.Hour))
        {
            return (null, "Não é possível reservar uma data ou horário que já passou.");
        }

        // valida usuário
        var usuario =
            await _usuarioRepository.BuscarPorIdAsync(dto.OidUsuario);

        if (usuario == null)
        {
            return (null, "Usuário não encontrado.");
        }

        // valida quadra
        var quadra =
            await _quadraRepository.BuscarPorOidAsync(dto.OidQuadra);

        if (quadra == null)
        {
            return (null, "Quadra não encontrada.");
        }

        // valida horário de funcionamento da quadra
        if (!EstaNoHorarioDeFuncionamento(quadra, dto.HorInicio))
        {
            return (null, $"A quadra {quadra.Nome} funciona das {quadra.HorFuncionamentoInicio}h às {quadra.HorFuncionamentoFim}h.");
        }

        // valida conflito de horário
        var existeReserva =
            await _reservaRepository.ExisteReservaAsync(
                dto.OidQuadra,
                dto.DatReserva,
                dto.HorInicio
            );

        if (existeReserva)
        {
            return (null, "Este horário já está reservado para esta quadra.");
        }

        var reserva = new Reserva
        {
            OidUsuario = dto.OidUsuario,
            OidQuadra = dto.OidQuadra,

            DatReserva = dto.DatReserva,
            HorInicio = dto.HorInicio,

            VlrReserva = quadra.VlrQuadra,

            IndConfirmada = false,
            IndPago = false,

            VlrMultaCancelamento = 0,

            DatCriacao = DateTime.Now,
            DatAlteracao = DateTime.Now
        };

        try
        {
            var criada = await _reservaRepository.CriarAsync(reserva);
            criada.NomeUsuario = usuario.NomUsuario;
            criada.NomeQuadra = quadra.Nome;
            return (criada, null);
        }
        catch (MySqlException ex) when (ex.ErrorCode == MySqlErrorCode.DuplicateKeyEntry)
        {
            // Duas pessoas reservando o mesmo horário ao mesmo tempo (uk_reserva_horario)
            return (null, "Este horário já está reservado para esta quadra.");
        }
    }

    public async Task<IEnumerable<Reserva>> ListarTodosAsync()
    {
        return await _reservaRepository.ListarTodosAsync();
    }

    public async Task<Reserva?> BuscarPorIdAsync(long id)
    {
        return await _reservaRepository.BuscarPorIdAsync(id);
    }

    public async Task<bool> CancelarAsync(long id)
    {
        var reserva = await _reservaRepository.BuscarPorIdAsync(id);
        if (reserva == null)
        {
            return false;
        }
        await _reservaRepository.DeletarAsync(id);
        return true;
    }

    public async Task<bool> ExisteReservaDoUsuarioAsync(long oidUsuario)
    {
        return await _reservaRepository.ExisteReservaDoUsuarioAsync(oidUsuario);
    }

    public async Task<bool> ExisteReservaDaQuadraAsync(long oidQuadra)
    {
        return await _reservaRepository.ExisteReservaDaQuadraAsync(oidQuadra);
    }

    // A reserva é de 1h começando em horInicio, então precisa terminar até o horário de fechamento.
    // Ex.: quadra das 8h às 22h aceita reservas com início das 8h até as 21h.
    // Se o fim for menor que o início (ex.: 18h às 2h), a quadra vira a madrugada.
    private static bool EstaNoHorarioDeFuncionamento(QuadraDto quadra, int horInicio)
    {
        var inicio = quadra.HorFuncionamentoInicio;
        var fim = quadra.HorFuncionamentoFim;

        if (inicio == fim)
        {
            return true; // sem restrição cadastrada
        }

        if (inicio < fim)
        {
            return horInicio >= inicio && horInicio < fim;
        }

        return horInicio >= inicio || horInicio < fim;
    }
}