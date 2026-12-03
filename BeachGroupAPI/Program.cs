using BeachGroupAPI;
using BeachGroupAPI.DAL;
using BeachGroupAPI.DTO;
using BeachGroupAPI.Model;
using BeachGroupAPI.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using MySqlConnector;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// Configurando Autenticação via JWT
var jwtSettings = builder.Configuration.GetSection("Jwt");
var key = Encoding.UTF8.GetBytes(jwtSettings["SecretKey"]!);

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.RequireHttpsMetadata = false;
    options.SaveToken = true;
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(key),
        ValidateIssuer = true,
        ValidIssuer = jwtSettings["Issuer"],
        ValidateAudience = true,
        ValidAudience = jwtSettings["Audience"],
        ValidateLifetime = true,
        ClockSkew = TimeSpan.Zero
    };
});

builder.Services.AddAuthorization();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Configurando a política de CORS para que o navegador não bloqueie requisições vindas de outra porta
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowReactApp", policy =>
    {
        policy.WithOrigins("http://localhost:5173", "http://localhost:3000","http://localhost:5174") // Portas padrão do Vite/React
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

builder.Services.AddMySqlDataSource(
    builder.Configuration.GetConnectionString("DefaultConnection")!
);

builder.Services.AddScoped<UsuarioRepository>();
builder.Services.AddScoped<TokenService>();
builder.Services.AddScoped<UsuarioService>();
builder.Services.AddScoped<QuadraRepository>();
builder.Services.AddScoped<QuadraService>();
builder.Services.AddScoped<ReservaRepository>();
builder.Services.AddScoped<ReservaService>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
else
{
    // Em desenvolvimento o front chama a API em http://localhost:5000.
    // Redirecionar para https quebraria as requisições do navegador (CORS não segue redirect no preflight).
    app.UseHttpsRedirection();
}

app.UseCors("AllowReactApp");

// Valida o token JWT enviado no cabeçalho "Authorization: Bearer <token>"
app.UseAuthentication();
app.UseAuthorization();

// Endpoints
// Todos exigem usuário logado (token JWT), exceto o cadastro de usuário e o login.

//------------------------------------
// Usuários
//------------------------------------

//cadastro de usuário (público, usado na tela de cadastro)
app.MapPost("/api/usuarios", async (
    CriarUsuarioDto dto,
    UsuarioService usuarioService) =>
{
    var usuario = await usuarioService.CriarAsync(dto);

    if (usuario == null)
    {
        return Results.Conflict("Já existe um usuário com este e-mail.");
    }

    return Results.Created(
        $"/api/usuarios/{usuario.OidUsuario}",
        new
        {
            usuario.OidUsuario,
            usuario.NomUsuario,
            usuario.NomEmail
        }
    );
});

//listar usuários
app.MapGet("/api/usuarios", async (UsuarioService usuarioService) =>
{
    var usuarios = await usuarioService.ListarTodosAsync();
    return Results.Ok(usuarios);
}).RequireAuthorization();

//buscar usuário por id
app.MapGet("/api/usuarios/{id:long}", async (long id, UsuarioService usuarioService) =>
{
    var usuario = await usuarioService.BuscarPorIdAsync(id);
    if (usuario == null)
    {
        return Results.NotFound("Usuário não encontrado.");
    }
    return Results.Ok(usuario);
}).RequireAuthorization();

//atualizar usuário por id
app.MapPut("/api/usuarios/{id:long}", async (
    long id,
    AtualizarUsuarioDto dto,
    UsuarioService usuarioService) =>
{
    try
    {
        var usuarioAtualizado = await usuarioService.AtualizarAsync(id, dto);
        if (usuarioAtualizado == null)
        {
            return Results.NotFound("Usuário não encontrado.");
        }

        return Results.Ok(usuarioAtualizado);
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(ex.Message); // Retorna HTTP 400 com a mensagem de erro
    }


}).RequireAuthorization();




//deletar usuário por id
app.MapDelete("/api/usuarios/{id:long}", async (
    long id,
    UsuarioService usuarioService,
    ReservaService reservaService) =>
{
    var usuario = await usuarioService.BuscarPorIdAsync(id);
    if (usuario == null)
    {
        return Results.NotFound("Usuário não encontrado.");
    }

    if (await reservaService.ExisteReservaDoUsuarioAsync(id))
    {
        return Results.Conflict("Não é possível excluir: o usuário possui reservas. Cancele as reservas antes.");
    }

    await usuarioService.DeletarAsync(id);
    return Results.Content("Usuário deletado com sucesso.");
}).RequireAuthorization();

//------------------------------------
// Login
//------------------------------------

//login de usuário (público)
app.MapPost("/api/login", async (
    LoginDto login,
    UsuarioService usuarioService) =>
{
    var resultado = await usuarioService.LoginAsync(login);

    if (resultado == null)
    {
        return Results.Unauthorized();
    }

    return Results.Ok(resultado);
});

//------------------------------------
// Quadras
//------------------------------------

//buscar quadra por id
app.MapGet("/api/quadras/{id:long}", async (long id, QuadraService quadraService) =>
{
    var quadra = await quadraService.BuscarPorOidAsync(id);
    if (quadra == null)
    {
        return Results.NotFound("Quadra não encontrado.");
    }

    return Results.Ok(quadra);
}).RequireAuthorization();

//listar quadras
app.MapGet("/api/quadras", async (QuadraService quadraService) =>
{
    var usuarios = await quadraService.ListarTodosAsync();
    return Results.Ok(usuarios);
}).RequireAuthorization();

//cadastrar quadras
app.MapPost("/api/quadras", async (
    QuadraDto dto,
    QuadraService quadraService) =>
{
    var quadra = await quadraService.CriarAsync(dto);

    if (quadra == null)
    {
        return Results.Conflict("Já existe uma quadra com este nome.");
    }

    return Results.Created(
        $"/api/quadras/{quadra.Oid}",
        new
        {
            quadra.Nome,
            quadra.HorFuncionamentoInicio,
            quadra.HorFuncionamentoFim,
            quadra.VlrQuadra,
            quadra.DatCriacao
        }
    );
}).RequireAuthorization();

//atualizar quadra por id
app.MapPut("/api/quadras/{id:long}", async (
    long id,
    QuadraDto dto,
    QuadraService quadraService) =>
{
    var quadra= await quadraService.AtualizarAsync(id, dto);
    if (quadra == null)
    {
        return Results.NotFound("Quadra não encontrada.");
    }
    return Results.Ok(quadra);
}).RequireAuthorization();


//deletar quadra por id
app.MapDelete("/api/quadras/{id:long}", async (
    long id,
    QuadraService quadraService,
    ReservaService reservaService) =>
{
    var quadra = await quadraService.BuscarPorOidAsync(id);
    if (quadra == null)
    {
        return Results.NotFound("Quadra não encontrada.");
    }

    if (await reservaService.ExisteReservaDaQuadraAsync(id))
    {
        return Results.Conflict("Não é possível excluir: a quadra possui reservas. Cancele as reservas antes.");
    }

    await quadraService.DeletarAsync(id);
    return Results.Content("Quadra deletada com sucesso.");
}).RequireAuthorization();


//------------------------------------
// Reservas
//------------------------------------

// listar reservas
app.MapGet("/api/reservas", async (
    ReservaService reservaService) =>
{
    var reservas = await reservaService.ListarTodosAsync();

    return Results.Ok(reservas);
}).RequireAuthorization();

// buscar reserva por id
app.MapGet("/api/reservas/{id:long}", async (
    long id,
    ReservaService reservaService) =>
{
    var reserva = await reservaService.BuscarPorIdAsync(id);

    if (reserva == null)
    {
        return Results.NotFound("Reserva não encontrada.");
    }

    return Results.Ok(reserva);
}).RequireAuthorization();

// criar reserva
app.MapPost("/api/reservas", async (
    CriarReservaDto dto,
    ReservaService reservaService) =>
{
    var (reserva, erro) = await reservaService.CriarAsync(dto);

    if (reserva == null)
    {
        return Results.BadRequest(erro ?? "Usuário, quadra ou horário inválido.");
    }

    return Results.Created(
        $"/api/reservas/{reserva.OidReserva}",
        reserva
    );
}).RequireAuthorization();

// cancelar reserva
app.MapDelete("/api/reservas/{id:long}", async (
    long id,
    ReservaService reservaService) =>
{
    var cancelado = await reservaService.CancelarAsync(id);
    if (!cancelado)
    {
        return Results.NotFound("Reserva não encontrada ou já cancelada.");
    }
    return Results.Content("Reserva cancelada com sucesso.");
}).RequireAuthorization();


app.Run();
