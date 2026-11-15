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
| `POST /api/usuarios` | 401 | ❌ | ❌ | ✅ |

Os endpoints de estoque e de alertas (issues #9 e #11) seguem a mesma regra: o gestor altera o estoque e vê os alertas **só da própria unidade**, e o admin vê todas.

## Como funciona no código

1. **Login.** `POST /api/auth/login` confere a senha com BCrypt e devolve um token JWT assinado com HMAC-SHA256, válido por 2 horas. O token leva o id, o perfil (`role`) e, para o gestor, a unidade (`unidade_id`).
2. **Identificação.** Em cada requisição, a API confere a assinatura, o emissor, o público e a validade do token (`Program.cs`, `AddJwtBearer`). Token ausente, adulterado ou expirado gera **401**.
3. **Autorização.** Cada endpoint declara quem pode acessar:
   - `[Authorize]`: qualquer usuário logado;
   - `[Authorize(Roles = Perfis.Admin)]`: só o admin (perfil errado gera **403**);
   - `[AllowAnonymous]`: público (apenas cadastro e login).
4. **Seguro por padrão.** Uma política global (`FallbackPolicy`) exige login em todo endpoint que não declare nada. Um endpoint novo esquecido sem `[Authorize]` já nasce protegido.
5. **Respostas padronizadas.** 401 e 403 voltam no formato ProblemDetails, em português (`Infrastructure/RespostasDeAutenticacao.cs`).

## Usuários de demonstração

Senha de todos: `Senha@123`

| Perfil | E-mail |
|---|---|
| Admin | `admin@saudeinsumos.org` |
| Gestor da UBS Vila Esperança (unidade 1) | `gestor.ubs@saudeinsumos.org` |
| Gestor da ONG Mesa Solidária (unidade 3) | `gestor.ong@saudeinsumos.org` |
| Cidadã | `maria@email.com` |
