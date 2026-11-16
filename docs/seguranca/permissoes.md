# Perfis e permissões

Parte 5 da entrega · Segurança, item 02 (controle de acesso)

## Perfis

| Perfil | Quem é | Como a conta é criada |
|---|---|---|
| `CIDADAO` | Quem procura medicamentos e cestas básicas | Pelo próprio cidadão, em `POST /api/auth/registrar` |
| `GESTOR` | Responsável por uma unidade (posto de saúde ou ONG) | Pelo admin, em `POST /api/usuarios`, sempre vinculado a uma unidade |
| `ADMIN` | Administra o sistema | Pelo admin, em `POST /api/usuarios` |

## Permissões por endpoint

✅ permitido · ❌ negado (403) · 🌐 público, sem login

| Endpoint | Sem login | Cidadão | Gestor | Admin |
|---|:-:|:-:|:-:|:-:|
| `POST /api/auth/registrar` | 🌐 | 🌐 | 🌐 | 🌐 |
| `POST /api/auth/login` | 🌐 | 🌐 | 🌐 | 🌐 |
| `GET /api/auth/eu` | 401 | ✅ | ✅ | ✅ |
| `GET /api/unidades` e `GET /api/unidades/{id}` | 401 | ✅ | ✅ | ✅ |
| `POST`, `PUT`, `DELETE /api/unidades` | 401 | ❌ | ❌ | ✅ |
| `GET /api/itens` e `GET /api/itens/{id}` | 401 | ✅ | ✅ | ✅ |
| `POST`, `PUT`, `DELETE /api/itens` | 401 | ❌ | ❌ | ✅ |
| `GET /api/usuarios` e `GET /api/usuarios/{id}` | 401 | ❌ | ❌ | ✅ |
| `POST /api/usuarios` e `DELETE /api/usuarios/{id}` | 401 | ❌ | ❌ | ✅ |
| `GET /api/disponibilidade` (com ou sem `?busca=`) | 401 | ✅ | ✅ | ✅ |
| `GET /api/unidades/{id}/disponibilidade` | 401 | ✅ | ✅ | ✅ |
| `POST /api/estoques` | 401 | ❌ | ✅ só a própria unidade | ✅ |
| `PATCH` e `DELETE /api/estoques/{id}` | 401 | ❌ | ✅ só a própria unidade | ✅ |
| `GET /api/alertas` | 401 | ❌ | ✅ só os da própria unidade | ✅ todos |
| `PUT /api/alertas/{id}/resolver` | 401 | ❌ | ✅ só a própria unidade | ✅ |
| `POST /api/leituras` | 🔑 chave do dispositivo | — | — | — |

**Gestor de outra unidade.** O perfil GESTOR passa pela checagem de perfil, mas o service confere se o estoque ou o alerta pertence à unidade que está no token dele (`unidade_id`). Se não pertencer, a resposta é 403. A regra fica num lugar só (`Services/Solicitante.cs`).

**Sensores.** `POST /api/leituras` não usa login de usuário: cada sensor envia a própria chave no cabeçalho `X-Chave-Dispositivo`. O banco guarda só o hash SHA-256 da chave; chave ausente ou errada gera 401.

## Como funciona no código

1. **Login.** `POST /api/auth/login` confere a senha com BCrypt e devolve um token JWT assinado com HMAC-SHA256, válido por 2 horas. O token leva o id, o perfil (`role`) e, para o gestor, a unidade (`unidade_id`).
2. **Identificação.** Em cada requisição, a API confere a assinatura, o emissor, o público e a validade do token (`Program.cs`, `AddJwtBearer`). Token ausente, adulterado ou expirado gera **401**. O mesmo vale para o token de uma conta que foi removida ou desativada depois do login (`Infrastructure/RespostasDeAutenticacao.cs`).
3. **Autorização.** Cada endpoint declara quem pode acessar:
   - `[Authorize]`: qualquer usuário logado;
   - `[Authorize(Roles = Perfis.Admin)]`: só o admin (perfil errado gera **403**);
   - `[AllowAnonymous]`: público (apenas cadastro e login).
4. **Seguro por padrão.** Uma política global (`FallbackPolicy`) exige login em todo endpoint que não declare nada. Um endpoint novo esquecido sem `[Authorize]` já nasce protegido.
5. **Respostas padronizadas.** 401 e 403 voltam no formato ProblemDetails, em português (`Infrastructure/RespostasDeAutenticacao.cs`).

As demais práticas de segurança (hash de senha, limite de tentativas, proteção contra SQL injection e XSS, segredos fora do repositório) estão em [`boas-praticas.md`](boas-praticas.md).

## Usuários de demonstração

Senha de todos: `Senha@123`

| Perfil | E-mail |
|---|---|
| Admin | `admin@saudeinsumos.org` |
| Gestor da UBS Vila Esperança (unidade 1) | `gestor.ubs@saudeinsumos.org` |
| Gestor da ONG Mesa Solidária (unidade 3) | `gestor.ong@saudeinsumos.org` |
| Cidadã | `maria@email.com` |
