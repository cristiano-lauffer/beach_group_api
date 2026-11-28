# beach_group_api

Web API em .NET 10 (Minimal API + Dapper + MySQL) do projeto BeachGroup.

## Pré-requisitos

- .NET SDK 10
- MySQL com o banco criado pelos scripts do repositório `beach_group_db` (siga a ordem do README de lá)

## Como rodar

```bash
cd BeachGroupAPI
dotnet run
```

A API sobe em **http://localhost:5000** (perfil `http`, o padrão). O front (`beach_group_web`) aponta para
esse endereço. O Swagger fica em http://localhost:5000/swagger.

A conexão com o banco está em `appsettings.json` (`ConnectionStrings:DefaultConnection`). A senha precisa ser a
mesma do usuário `usr_app_beach` criado no `beach_group_db`.

## Autenticação

O login (`POST /api/login`) devolve um token JWT. Todos os outros endpoints exigem o cabeçalho
`Authorization: Bearer <token>`, **exceto** o cadastro de usuário (`POST /api/usuarios`) e o próprio login.
Sem token, ou com token vencido (8h), a API responde `401`.

O arquivo `BeachGroupAPI.http` tem exemplos de todas as chamadas: execute o **Login** primeiro, e as outras
requisições usam o token automaticamente.

## Endpoints

| Método | Rota | Observação |
|---|---|---|
| POST | `/api/login` | `401` se e-mail ou senha estiverem errados |
| POST | `/api/usuarios` | Público. `409` se o e-mail já existir |
| GET | `/api/usuarios` · `/api/usuarios/{id}` | |
| PUT | `/api/usuarios/{id}` | Campos vazios não são alterados |
| DELETE | `/api/usuarios/{id}` | `409` se o usuário tiver reservas |
| GET | `/api/quadras` · `/api/quadras/{id}` | |
| POST | `/api/quadras` | `409` se já existir quadra com o mesmo nome |
| PUT | `/api/quadras/{id}` | |
| DELETE | `/api/quadras/{id}` | `409` se a quadra tiver reservas |
| GET | `/api/reservas` · `/api/reservas/{id}` | Inclui `nomeUsuario` e `nomeQuadra` |
| POST | `/api/reservas` | `400` com a mensagem do motivo (ver regras abaixo) |
| DELETE | `/api/reservas/{id}` | Cancela (apaga) a reserva |

### Regras da reserva

- A reserva dura 1h e o horário de início vai de 6h a 23h.
- Não pode ser em data ou horário que já passou.
- Precisa estar dentro do horário de funcionamento da quadra: início ≥ abertura e início < fechamento. Se o
  fechamento for menor que a abertura (ex.: 18h às 2h), a quadra funciona virando a madrugada.
- Não pode haver duas reservas na mesma quadra, data e hora.
- O valor da reserva é o valor da quadra no momento da criação.
