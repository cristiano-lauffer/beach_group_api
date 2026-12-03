using BeachGroupAPI.Model;
using Dapper;
using MySqlConnector;

namespace BeachGroupAPI.DAL;

public class ReservaRepository
{
    private readonly MySqlDataSource _dataSource;

    public ReservaRepository(MySqlDataSource dataSource)
    {
        _dataSource = dataSource;
    }

    // SELECT base com o nome do usuário e da quadra (JOIN), usado nas consultas de reservas
    private const string SelectReservas = """
        SELECT
            r.oid_reserva AS OidReserva,
            r.oid_usuario AS OidUsuario,
            u.nom_usuario AS NomeUsuario,
            r.oid_quadra AS OidQuadra,
            q.nom_quadra AS NomeQuadra,
            r.dat_reserva AS DatReserva,
            r.hor_inicio AS HorInicio,
            r.vlr_reserva AS VlrReserva,
            r.ind_confirmada AS IndConfirmada,
            r.ind_pago AS IndPago,
            r.vlr_multa_cancelamento AS VlrMultaCancelamento,
            r.dat_criacao AS DatCriacao,
            r.dat_alteracao AS DatAlteracao
        FROM reservas r
        INNER JOIN usuarios u ON u.oid_usuario = r.oid_usuario
        INNER JOIN quadras q ON q.oid_quadra = r.oid_quadra

        """;

    public async Task<IEnumerable<Reserva>> ListarTodosAsync()
    {
        const string sql = SelectReservas + """
        ORDER BY r.dat_reserva, r.hor_inicio
        """;

        await using var connection =
            await _dataSource.OpenConnectionAsync();

        return await connection.QueryAsync<Reserva>(sql);
    }

    public async Task<Reserva?> BuscarPorIdAsync(long id)
    {
        const string sql = SelectReservas + """
        WHERE r.oid_reserva = @Id
        """;

        await using var connection =
            await _dataSource.OpenConnectionAsync();

        return await connection.QueryFirstOrDefaultAsync<Reserva>(
            sql,
            new { Id = id }
        );
    }

    public async Task<Reserva> CriarAsync(Reserva reserva)
    {
        const string sql = """
        INSERT INTO reservas
        (
            oid_usuario,
            oid_quadra,
            dat_reserva,
            hor_inicio,
            vlr_reserva,
            ind_confirmada,
            ind_pago,
            vlr_multa_cancelamento,
            dat_criacao,
            dat_alteracao
        )
        VALUES
        (
            @OidUsuario,
            @OidQuadra,
            @DatReserva,
            @HorInicio,
            @VlrReserva,
            @IndConfirmada,
            @IndPago,
            @VlrMultaCancelamento,
            @DatCriacao,
            @DatAlteracao
        );

        SELECT LAST_INSERT_ID();
        """;

        await using var connection =
            await _dataSource.OpenConnectionAsync();

        reserva.OidReserva =
            await connection.ExecuteScalarAsync<long>(
                sql,
                reserva
            );

        return reserva;
    }
    public async Task<bool> ExisteReservaAsync(
    long oidQuadra,
    DateTime datReserva,
    int horInicio)
    {
        const string sql = """
    SELECT COUNT(*)
    FROM reservas
    WHERE oid_quadra = @OidQuadra
      AND dat_reserva = @DatReserva
      AND hor_inicio = @HorInicio
    """;

        await using var connection =
            await _dataSource.OpenConnectionAsync();

        var quantidade =
            await connection.ExecuteScalarAsync<int>(
                sql,
                new
                {
                    OidQuadra = oidQuadra,
                    DatReserva = datReserva.Date,
                    HorInicio = horInicio
                });

        return quantidade > 0;
    }

    public async Task<bool> DeletarAsync(long id)
    {
        const string sql = """
        DELETE FROM reservas
        WHERE oid_reserva = @Id
        """;
        await using var connection =
            await _dataSource.OpenConnectionAsync();
        var linhasAfetadas =
            await connection.ExecuteAsync(
                sql,
                new { Id = id }
            );
        return linhasAfetadas > 0;
    }

    // Usado para impedir a exclusão de usuário que tenha reservas (FK fk_reserva_usuario)
    public async Task<bool> ExisteReservaDoUsuarioAsync(long oidUsuario)
    {
        const string sql = """
        SELECT COUNT(*)
        FROM reservas
        WHERE oid_usuario = @OidUsuario
        """;
        await using var connection =
            await _dataSource.OpenConnectionAsync();
        var quantidade =
            await connection.ExecuteScalarAsync<int>(
                sql,
                new { OidUsuario = oidUsuario }
            );
        return quantidade > 0;
    }

    // Usado para impedir a exclusão de quadra que tenha reservas (FK fk_reserva_quadra)
    public async Task<bool> ExisteReservaDaQuadraAsync(long oidQuadra)
    {
        const string sql = """
        SELECT COUNT(*)
        FROM reservas
        WHERE oid_quadra = @OidQuadra
        """;
        await using var connection =
            await _dataSource.OpenConnectionAsync();
        var quantidade =
            await connection.ExecuteScalarAsync<int>(
                sql,
                new { OidQuadra = oidQuadra }
            );
        return quantidade > 0;
    }

}