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
junto com as atividades, os jovens e os atendimentos do modo demonstração do app. As datas delas são reposicionadas a cada início.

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
| 403 | Sem permissão | `not_in_team`, `participant_not_allowed`, `medical_record_closed`, `forbidden` |
| 404 | Registro ou rota inexistente | `activity_not_found`, `invitation_not_found`, `occurrence_not_found`, `medical_record_unavailable`, `not_found` |
| 409 | A situação atual não permite a ação | `activity_finished`, `already_member`, `invitation_pending`, `invitation_accepted`, `invitation_declined`, `request_rejected`, `occurrence_already_registered`, `conflict` |
| 422 | Dados informados inválidos | `validation_error`, `participant_not_enrolled`, `outside_activity_period`, `wrong_current_password`, `invalid_reset_token` |
| 429 | Muitas tentativas (cabeçalho `Retry-After`) | `too_many_requests` |
| 500 | Erro inesperado; os detalhes ficam só no log | `server_error` |
| 503 | Banco de dados ou PAXTU fora do ar | `service_unavailable`, `paxtu_unavailable` |

Também há 405 (`method_not_allowed`), 413 (`payload_too_large`) e 415 (`unsupported_media_type`).

No código, regras de negócio lançam um erro do catálogo `AppErrors`; nenhum controller monta resposta de erro.

## Dados dos jovens

- O profissional só vê jovens das atividades em que está **aprovado**; a ficha médica, só até o fim da atividade.
- Toda consulta (inclusive as negadas) é gravada em `access_logs` antes de os dados serem devolvidos.
  A exceção são as listas do que o próprio profissional registrou (`/api/occurrences` e a tela inicial).
- A ficha médica não é guardada no banco: vem do PAXTU a cada consulta. As respostas usam `Cache-Control: no-store`.
- Com `Paxtu:Mode` = `Fake` (só em desenvolvimento) as fichas são fictícias. Sem essa opção, a API responde
  `paxtu_unavailable`. Registros de teste: `6789012` não tem ficha, `7890123` simula o PAXTU fora do ar e
  `8901234` está fora das atividades do usuário de teste.

## Ocorrências

- `POST /api/occurrences` exige o cabeçalho `Idempotency-Key` (UUID). O reenvio devolve o registro já feito;
  a mesma chave com conteúdo diferente responde `occurrence_already_registered`.
- O atendimento pode ser enviado depois do fim da atividade, desde que o horário esteja no período dela (com 1 dia de folga).
- O profissional vê o que registrou, o que foi registrado nas atividades da sua equipe e, enquanto durar uma
  atividade em comum, todo o histórico do jovem.
- Registros não podem ser editados nem excluídos pela API.

## Pendências

- Cadastro de atividades, envio de convites e aprovação de solicitações: ainda sem endpoint nem tela.
- Inscrição de jovens nas atividades: só pelos dados de teste.
- PAXTU: a integração oficial deve implementar `IPaxtuClient`.
- Alerta médico das listas (`alertsSummary`): copiado na inscrição; falta definir como atualizá-lo.
- Auditoria: definir por quanto tempo guardar `access_logs` e quem pode consultá-la.
- Envio de e-mail: a redefinição de senha só escreve o token no log em desenvolvimento.
- Atrás de um proxy, configurar *forwarded headers*; o limite de tentativas de login é por IP.
