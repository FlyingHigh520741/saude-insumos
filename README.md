# Saúde & Insumos — Controle Comunitário

> FIAP · Global Solution 2026/2 · **CitizenTech** · Turma 3ESOA
> Entrega: **19/11/2026, 23h55**

O cidadão consulta, antes de sair de casa, se o posto de saúde ou a ONG tem o medicamento ou a cesta básica de que precisa. Nos bastidores, sensores de temperatura e umidade monitoram o estoque e alertam o gestor quando as condições saem da faixa segura, evitando perdas.

| | |
|---|---|
| **Cidadão beneficiado** | Quem depende de postos de saúde e ONGs para retirar medicamentos e cestas básicas |
| **Problema** | Viagens perdidas por falta de informação de disponibilidade; insumos perdidos por mau armazenamento |
| **ODS** | 2 (Fome zero) · 3 (Saúde e bem-estar) |

## Arquitetura

```
┌──────────────────┐      HTTPS/JSON       ┌───────────────────────────┐
│ App Android      │ ────────────────────▶ │ API REST (ASP.NET Core)   │
│ Jetpack Compose  │ ◀──────────────────── │ Controller → Service →    │
└──────────────────┘   JWT (Bearer)        │ Repository (EF Core)      │
                                           └─────────────┬─────────────┘
┌──────────────────┐   POST /leituras                    │
│ Simulador IoT    │ ────────────────────▶               ▼
│ temperatura +    │   chave do dispositivo     ┌─────────────────┐
│ umidade (Python) │                            │ PostgreSQL      │
└──────────────────┘                            └─────────────────┘
```

Um domínio só: as entidades do banco são os recursos da API, e o app consome essa API. As leituras dos sensores entram pela mesma API; quando uma leitura sai da faixa segura do local de armazenamento, a API registra um alerta que o gestor vê no app.

## Estrutura do repositório

| Pasta | Parte da entrega | Pontos | Conteúdo |
|---|---|---|---|
| [`database/`](database/) | 1 · Banco de dados | 2 | Diagrama ER, `schema.sql`, `seed.sql`, `consultas.sql` |
| [`api/`](api/) | 2 · API RESTful + 5 · Segurança | 4 + 2 | ASP.NET Core, EF Core, JWT, Swagger |
| [`api/tests/`](api/tests/) + [`docs/evidencias/`](docs/evidencias/) | 3 · Plano de testes | 2 | Testes automatizados (xUnit), plano e evidências |
| [`mobile/`](mobile/) | 4 · Frontend mobile | 3 | App Android em Jetpack Compose |
| [`iot/`](iot/) | 6 · Simulação de IoT | 2 | Simulador dos sensores |
| [`docs/`](docs/) | PDF de entregáveis | — | Diagramas, plano de testes, evidências |

## Como executar

> Esta seção é preenchida conforme cada parte entra no repositório. Regra do projeto: cada parte precisa rodar seguindo **apenas** este README.

### Pré-requisitos

| Ferramenta | Versão usada |
|---|---|
| PostgreSQL | 18 (funciona a partir da 14) |
| .NET SDK | 10 |
| Python (simulador IoT) | 3.13 (funciona a partir da 3.8) |

### 1. Banco de dados

Com o PostgreSQL rodando, abra um terminal na raiz do projeto e execute (troque o usuário se não for `postgres`; a senha será pedida a cada comando):

```bash
psql -U postgres -c "CREATE DATABASE saude_insumos"
psql -U postgres -d saude_insumos -f database/schema.sql
psql -U postgres -d saude_insumos -f database/seed.sql
```

Para ver as consultas de uso:

```bash
psql -U postgres -d saude_insumos -f database/consultas.sql
```

> **No Windows (PowerShell)**, se `psql` não for reconhecido, crie um atalho antes dos comandos acima:
> ```powershell
> Set-Alias psql "C:\Program Files\PostgreSQL\18\bin\psql.exe"
> ```
> Os dados são gravados com acentos corretos em qualquer terminal. Se só a *exibição* das consultas aparecer com acentos trocados, execute `chcp 65001` antes.

O `schema.sql` pode ser executado de novo a qualquer momento: ele apaga e recria as tabelas. Depois dele, rode o `seed.sql` outra vez.

**Usuários de demonstração** (senha `Senha@123` para todos):

| Perfil | E-mail |
|---|---|
| Admin | `admin@saudeinsumos.org` |
| Gestor da UBS Vila Esperança | `gestor.ubs@saudeinsumos.org` |
| Gestor da ONG Mesa Solidária | `gestor.ong@saudeinsumos.org` |
| Cidadão | `maria@email.com` |

O modelo de dados, o diagrama ER e a explicação das consultas estão em [`docs/banco/modelo-de-dados.md`](docs/banco/modelo-de-dados.md).

### 2. API

Segredos não ficam no código nem no repositório. Configure dois valores uma única vez com o `user-secrets` do .NET:

- a **string de conexão**: troque `SUA_SENHA` pela senha do seu PostgreSQL;
- a **chave que assina os tokens de login (JWT)**: qualquer frase com pelo menos 32 caracteres, só sua.

```bash
cd api/src/SaudeInsumos.Api
dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Port=5432;Database=saude_insumos;Username=postgres;Password=SUA_SENHA"
dotnet user-secrets set "Jwt:Chave" "troque-por-uma-frase-secreta-com-32-ou-mais-caracteres"
```

Depois, para subir a API:

```bash
dotnet run
```

A API sobe em `http://localhost:5035`. O Swagger, com todos os endpoints e exemplos, fica em **http://localhost:5035/swagger**. O arquivo [`SaudeInsumos.Api.http`](api/src/SaudeInsumos.Api/SaudeInsumos.Api.http) traz requisições prontas para testar pelo editor.

**Documentação sem subir a API.** A especificação completa (OpenAPI 3) está exportada em [`docs/api/openapi.json`](docs/api/openapi.json). Ela abre no Postman (*Import* → selecione o arquivo, que vira uma coleção com todos os endpoints) ou em [editor.swagger.io](https://editor.swagger.io) (*File* → *Import file*). Para gerar de novo depois de mudar a API, com ela rodando:

```bash
curl.exe http://localhost:5035/swagger/v1/swagger.json -o docs/api/openapi.json
```

| Recurso | Endpoints |
|---|---|
| Autenticação | `POST /api/auth/registrar` · `POST /api/auth/login` · `GET /api/auth/eu` |
| Usuários (admin) | `GET /api/usuarios` · `GET /api/usuarios/{id}` · `POST /api/usuarios` · `DELETE /api/usuarios/{id}` |
| Unidades | `GET /api/unidades` · `GET /api/unidades/{id}` · `POST /api/unidades` · `PUT /api/unidades/{id}` · `DELETE /api/unidades/{id}` |
| Itens | `GET /api/itens` · `GET /api/itens/{id}` · `POST /api/itens` · `PUT /api/itens/{id}` · `DELETE /api/itens/{id}` |
| Estoque e disponibilidade | `GET /api/disponibilidade` (com ou sem `?busca=`) · `GET /api/unidades/{id}/disponibilidade` · `POST /api/estoques` · `PATCH /api/estoques/{id}` · `DELETE /api/estoques/{id}` |
| Sensores e alertas | `POST /api/leituras` (chave do dispositivo) · `GET /api/alertas` · `PUT /api/alertas/{id}/resolver` |

**Login.** Toda a API exige login, exceto cadastro e login. `POST /api/auth/login` com um dos usuários de demonstração (ex.: `admin@saudeinsumos.org` / `Senha@123`) devolve um token JWT válido por 2 horas. Envie o token no cabeçalho `Authorization: Bearer {token}`. No Swagger, clique em **Authorize** e cole só o token. As senhas são guardadas apenas como hash BCrypt.

**Sensores.** Cada sensor envia leituras para `POST /api/leituras` com a própria chave no cabeçalho `X-Chave-Dispositivo` (nos dados de demonstração, `dev-` + código do sensor, ex.: `dev-UBS01-GEL-TEMP`). Leitura fora da faixa segura abre um alerta; leituras seguidas fora da faixa não duplicam o alerta em aberto.

**Perfis.** Todos consultam unidades, itens e a disponibilidade. O gestor atualiza o estoque e resolve os alertas só da própria unidade. O admin cadastra, edita e exclui unidades e itens, gerencia usuários e altera o estoque de qualquer unidade. A tabela completa está em [`docs/seguranca/permissoes.md`](docs/seguranca/permissoes.md).

**Segurança.** Login e cadastro aceitam até 5 tentativas por minuto por IP (depois disso, 429). As 12 práticas de segurança adotadas, onde ficam no código e como conferir cada uma estão em [`docs/seguranca/boas-praticas.md`](docs/seguranca/boas-praticas.md).

Camadas, de fora para dentro: `Controllers` (HTTP) → `Services` (regras de negócio) → `Repositories` (acesso a dados) → `Data/AppDbContext` (EF Core sobre as tabelas do `schema.sql`). Erros seguem o padrão ProblemDetails, com status 400, 401, 403, 404, 409 e 429 conforme o caso.

### 3. Simulador IoT

Seis sensores simulados (temperatura e umidade de geladeiras, farmácias e do depósito da ONG) enviam uma leitura a cada 3 segundos para `POST /api/leituras`. Quando uma leitura sai da faixa segura, a API abre um alerta que o gestor da unidade vê na aba **Alertas** do app. O simulador usa só a biblioteca padrão do Python, sem instalar nada.

Com a API rodando, abra **outro terminal** na raiz do projeto:

```bash
python iot/simulador.py                                   # todos os sensores dentro da faixa (Ctrl+C para parar)
python iot/simulador.py --falha UBS01-GEL-TEMP            # a geladeira da UBS 1 passa de 8 °C e abre um alerta
python iot/simulador.py --falha UBS02-GEL-TEMP --abaixo   # a geladeira da UBS 2 cai abaixo de 2 °C
python iot/simulador.py --falha ONG03-DEP-UMID --ciclos 3 # 3 rodadas e para sozinho
```

> No Windows, se `python` não for reconhecido, use `py` no lugar.

Cada linha mostra o sensor, o valor e, quando for o caso, `FORA DA FAIXA` e `ALERTA ABERTO #n`. Leituras seguidas fora da faixa não duplicam o alerta. Para ver o alerta no app, entre como `gestor.ubs@saudeinsumos.org` e abra a aba **Alertas**.

Qual sensor, o que mede, de onde vem cada faixa segura e como a leitura vira alerta: [`docs/iot/sensores.md`](docs/iot/sensores.md).

### 4. App mobile

O projeto Android em [`mobile/`](mobile/) usa Jetpack Compose, Retrofit e armazenamento
criptografado (`EncryptedSharedPreferences`) para guardar o JWT. Para abrir no Android
Studio, selecione a pasta `mobile/` como projeto Gradle. No emulador, a API local é
`http://10.0.2.2:5035/`; em um aparelho físico, altere `BuildConfig.API_BASE_URL` em
`mobile/app/build.gradle.kts` para o endereço da máquina na rede.

O app oferece login/cadastro, busca de disponibilidade, detalhe da unidade com última
atualização, puxar para atualizar (na lista e nos alertas), estados de carregamento/vazio/erro,
gestão de estoque e alertas para gestores. Os endpoints de suporte são `/api/disponibilidade`,
`/api/unidades/{id}/disponibilidade`, `/api/estoques/{id}` e `/api/alertas`.

### 5. Testes

**Automatizados (xUnit).** O projeto [`api/tests/SaudeInsumos.Tests`](api/tests/SaudeInsumos.Tests/) tem 44 testes: regras de negócio isoladas (situação do estoque, regra de alerta dos sensores, hash de senha) e testes de API que sobem a aplicação em memória e fazem as chamadas HTTP de verdade (login certo e errado, 401 sem token, 403 por perfil, 400 em dado inválido, 409 em duplicado, 429 no limite de tentativas, CRUD de unidades, estoque e o ciclo leitura → alerta → resolução).

Os testes de API usam um banco **separado**, `saude_insumos_testes`, que eles mesmos apagam e recriam a cada execução com o `schema.sql` e o `seed.sql`. O banco `saude_insumos` não é tocado. Precisam só do PostgreSQL rodando e do `user-secrets` da seção 2 (o mesmo servidor e senha).

```bash
cd api
dotnet test
```

Para gerar o relatório em HTML (abre no navegador):

```bash
cd api
dotnet test --logger "html;LogFileName=relatorio-testes.html" --results-directory ../docs/evidencias/testes-automatizados
```

O resultado da última execução está em [`docs/evidencias/testes-automatizados/relatorio-testes.html`](docs/evidencias/testes-automatizados/relatorio-testes.html) e, em texto, em [`docs/evidencias/testes-automatizados.log`](docs/evidencias/testes-automatizados.log).

> Se a API estiver rodando (`dotnet run`) ao mesmo tempo, pare-a antes: no Windows ela trava o arquivo `SaudeInsumos.Api.dll` que o build dos testes precisa atualizar.

**Plano de testes e evidências.** Os 28 casos de teste, com cenário, entrada, saída esperada e status, estão em [`docs/testes/plano-de-testes.md`](docs/testes/plano-de-testes.md). Os prints, logs e relatórios de cada execução estão em [`docs/evidencias/`](docs/evidencias/README.md).

## Integrantes

| Nome | RM |
|---|---|
| Thamye | RM554605 |
| Lucas | RM554725 |
| Matheus | RM558801 |
| Daniel | RM556275 |

## Vídeo pitch

_Link público a preencher (YouTube, Drive ou Vimeo — testar em aba anônima)._

## Uso de IA generativa

| Ferramenta | Para que foi usada |
|---|---|
| Claude (Anthropic), pelo Claude Code no VS Code | Planejamento das sprints e das issues do GitHub |
| | Geração de código da API (C#) e dos scripts SQL, a partir das decisões do grupo sobre o domínio e as regras de negócio |
| | Testes automatizados (xUnit), opções `--abaixo` e `--ciclos` do simulador IoT e execução dos testes manuais do app no emulador |
| | Revisão de código, explicação de erros e sugestões de segurança |
| | Redação de documentação (README, modelo de dados, permissões) |

Todo código gerado com apoio da IA foi revisado, executado e testado pelo grupo antes de entrar no repositório. As evidências dos testes estão em [`docs/evidencias/`](docs/evidencias/).
