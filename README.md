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
| [`api/`](api/) (projeto de testes) + [`docs/`](docs/) | 3 · Plano de testes | 2 | Testes automatizados, plano e evidências |
| [`mobile/`](mobile/) | 4 · Frontend mobile | 3 | App Android em Jetpack Compose |
| [`iot/`](iot/) | 6 · Simulação de IoT | 2 | Simulador dos sensores |
| [`docs/`](docs/) | PDF de entregáveis | — | Diagramas, plano de testes, evidências |

## Como executar

> Esta seção é preenchida conforme cada parte entra no repositório. Regra do projeto: cada parte precisa rodar seguindo **apenas** este README.

1. **Banco de dados** — _a definir_
2. **API** — _a definir_
3. **Simulador IoT** — _a definir_
4. **App mobile** — _a definir_
5. **Testes** — _a definir_

## Integrantes

| Nome | RM |
|---|---|
| _a preencher_ | _a preencher_ |

## Vídeo pitch

_Link público a preencher (YouTube, Drive ou Vimeo — testar em aba anônima)._

## Uso de IA generativa

_Seção obrigatória pelas regras da GS: listar as ferramentas usadas e para quê. Todo código e texto gerado com apoio de IA deve ser revisado e compreendido pelo grupo antes de entrar no repositório._

| Ferramenta | Para que foi usada |
|---|---|
| _a preencher_ | _a preencher_ |
