# APH Escoteiro — Backend

API em .NET 10 + PostgreSQL para o app iOS `aphescoteiro-ios`.

## Como rodar

Requisitos: .NET SDK 10 e Docker.

```bash
docker compose up -d
dotnet user-secrets set Jwt:Secret "$(openssl rand -base64 48)" --project src/AphEscoteiro.Api
dotnet dev-certs https --trust
dotnet run --project src/AphEscoteiro.Api --launch-profile https
```

A API sobe em `https://localhost:7236`. Em desenvolvimento, as migrations são aplicadas sozinhas e um
usuário fictício é criado com os dados de `Seed` em `src/AphEscoteiro.Api/appsettings.Development.json`,
junto com as atividades do modo demonstração do app. As datas delas são reposicionadas a cada início.

## Testes

```bash
dotnet test
```

Usam um PostgreSQL descartável no Docker.

## Migrations

```bash
dotnet tool restore
dotnet ef migrations add NomeDaMudanca -p src/AphEscoteiro.Infrastructure -s src/AphEscoteiro.Api -o Persistences/Migrations
```

## Configuração em produção

| Variável | Uso |
|---|---|
| `ConnectionStrings__Default` | Conexão com o PostgreSQL |
| `Jwt__Secret` | Chave de assinatura, 32 bytes ou mais |

As migrations não são aplicadas automaticamente fora de desenvolvimento.

## Contrato

- Enums em `snake_case`; datas em ISO 8601 UTC (`Z`).
- Todo endpoint exige login, a menos que declare `AllowAnonymous`.

## Erros

Toda resposta de erro tem o mesmo formato (`application/problem+json`). `detail` é a mensagem para o usuário,
`code` é estável para o app decidir o que fazer e `traceId` localiza a requisição nos logs.

```json
{
  "type": "https://httpstatuses.io/409",
  "title": "Conflito",
  "status": 409,
  "detail": "Esta atividade já foi concluída.",
  "code": "activity_finished",
  "traceId": "00-..."
}
```

| Status | Quando | `code` |
|---|---|---|
| 400 | JSON ilegível ou parâmetro com valor inválido (`errors` lista os campos) | `invalid_request` |
| 401 | Login recusado ou sessão inválida | `invalid_credentials`, `unauthorized` |
| 403 | Sem permissão | `forbidden` |
| 404 | Registro ou rota inexistente | `activity_not_found`, `invitation_not_found`, `not_found` |
| 409 | A situação atual não permite a ação | `activity_finished`, `already_member`, `invitation_pending`, `invitation_accepted`, `invitation_declined`, `request_rejected`, `conflict` |
| 422 | Dados informados inválidos | `validation_error`, `wrong_current_password`, `invalid_reset_token` |
| 429 | Muitas tentativas (cabeçalho `Retry-After`) | `too_many_requests` |
| 500 | Erro inesperado; os detalhes ficam só no log | `server_error` |
| 503 | Banco de dados fora do ar | `service_unavailable` |

Também há 405 (`method_not_allowed`), 413 (`payload_too_large`) e 415 (`unsupported_media_type`).

No código, regras de negócio lançam um erro do catálogo `AppErrors`; nenhum controller monta resposta de erro.

## Pendências

- Cadastro de atividades, envio de convites e aprovação de solicitações: ainda sem endpoint nem tela.
- `participantsCount` é um número informado na atividade até existir a inscrição de cada jovem.
- Envio de e-mail: a redefinição de senha só escreve o token no log em desenvolvimento.
- Atrás de um proxy, configurar *forwarded headers*; o limite de tentativas de login é por IP.
