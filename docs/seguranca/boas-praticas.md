# Boas práticas de segurança

Parte 5 da entrega · Segurança. Cada prática diz o que protege, onde está no código e como conferir.

| # | Prática | Item da rubrica |
|---|---|---|
| 1 | Senha guardada só como hash BCrypt | 01 · Login seguro |
| 2 | Login com token JWT assinado e com validade | 01 · Login seguro |
| 3 | Perfis de acesso e "seguro por padrão" | 02 · Controle de acesso |
| 4 | Validação de entrada em todos os dados recebidos | 03 · Boas práticas |
| 5 | Proteção contra SQL injection | 03 · Boas práticas |
| 6 | Proteção contra XSS | 03 · Boas práticas |
| 7 | Limite de tentativas no login | 03 · Boas práticas |
| 8 | Segredos fora do código e do repositório | 03 · Boas práticas |
| 9 | Chave própria para cada sensor, guardada como hash | 03 · Boas práticas |
| 10 | Erros sem detalhes internos | 03 · Boas práticas |
| 11 | Login que não revela quais e-mails têm conta | 03 · Boas práticas |
| 12 | Cabeçalhos de segurança e HTTPS fora do desenvolvimento | 03 · Boas práticas |

---

### 1. Senha guardada só como hash BCrypt

**Protege contra:** vazamento do banco. Quem copiar a tabela `usuario` não vê nenhuma senha.

**Como:** a senha passa pelo BCrypt, que gera um *salt* aleatório por senha (duas pessoas com a mesma senha têm hashes diferentes) e é lento de propósito (custo 10), o que torna inviável testar milhões de senhas. A senha nunca é gravada nem devolvida em respostas ou logs.

**Onde:** `api/.../Services/HashDeSenha.cs` (único ponto que gera e confere hash); no banco, `database/seed.sql` usa o mesmo algoritmo (`crypt(..., gen_salt('bf', 10))`).

**Conferir:** `SELECT email, senha_hash FROM usuario;` mostra hashes começando com `$2a$10$`.

### 2. Login com token JWT assinado e com validade

**Protege contra:** falsificação de identidade e sessões eternas.

**Como:** o login devolve um token assinado com HMAC-SHA256, válido por 2 horas. A cada requisição, a API confere assinatura, emissor, público e validade. Token adulterado ou expirado gera 401. Além disso, a cada requisição a API confere no banco se a conta ainda existe e está ativa: o token de um usuário removido ou desativado para de funcionar na hora, sem esperar as 2 horas.

**Onde:** `Services/GeradorDeToken.cs` (gera), `Program.cs`, `AddJwtBearer` (valida) e `Infrastructure/RespostasDeAutenticacao.cs` (confere a conta).

**Conferir:** altere um caractere do token e chame `GET /api/auth/eu`: a resposta é 401. Remova um usuário (`DELETE /api/usuarios/{id}`) e use o token antigo dele: 401, "Esta conta foi removida ou desativada."

### 3. Perfis de acesso e "seguro por padrão"

**Protege contra:** usuário acessando o que não deveria (cidadão apagando unidade, gestor mexendo no estoque de outra unidade).

**Como:** cada endpoint declara quem pode acessar (`[Authorize(Roles = ...)]`). Uma política global exige login em todo endpoint que não declarar nada: um endpoint novo esquecido sem proteção já nasce protegido. O gestor só altera o estoque e os alertas da unidade que está no token dele.

**Onde:** `Program.cs` (`FallbackPolicy`), `Infrastructure/Perfis.cs`, `Services/Solicitante.cs`. Tabela completa em [`permissoes.md`](permissoes.md).

**Conferir:** com o token da cidadã, `POST /api/unidades` devolve 403.

### 4. Validação de entrada em todos os dados recebidos

**Protege contra:** dados inválidos ou maliciosos chegando ao banco.

**Como:** todo dado recebido passa por regras declaradas nos DTOs (obrigatório, tamanho, formato, faixa de valores) antes de chegar ao Service. Espaços nas pontas são removidos antes da validação. Tipos como `POSTO_SAUDE` só são aceitos por nome (números são recusados). O banco repete as regras críticas com `CHECK`, `UNIQUE` e `FOREIGN KEY`, como segunda barreira.

**Onde:** `api/.../Dtos/*.cs` (atributos `[Required]`, `[StringLength]`, `[Range]`, `[RegularExpression]`); `database/schema.sql` (constraints).

**Conferir:** `PATCH /api/estoques/2` com `"quantidade": -5` devolve 400 com a mensagem do campo.

### 5. Proteção contra SQL injection

**Protege contra:** alguém digitar SQL num campo de busca para ler ou apagar dados.

**Como:** nenhuma consulta é montada juntando texto. Todas passam pelo EF Core (LINQ), que envia os valores como **parâmetros**, separados do comando SQL. Não há SQL escrito à mão na API (nenhum `FromSqlRaw` ou `ExecuteSqlRaw`). Na busca por nome, os curingas do `LIKE` (`%` e `_`) também são escapados.

**Onde:** `Repositories/*.cs`; `Repositories/BuscaPorTexto.cs` (escape do `LIKE`).

**Conferir:** `GET /api/disponibilidade?busca=' OR 1=1 --` devolve lista vazia, e não todos os itens.

### 6. Proteção contra XSS

**Protege contra:** script malicioso salvo num campo (ex.: nome de unidade) sendo executado na tela de outra pessoa.

**Como:** a API só devolve JSON (`Content-Type: application/json`), nunca HTML, e envia `X-Content-Type-Options: nosniff`, que impede o navegador de tratar a resposta como página ou script. O app Android (Jetpack Compose) mostra os dados como texto, sem interpretar HTML.

**Onde:** `[Produces("application/json")]` nos controllers; cabeçalho em `Program.cs`.

### 7. Limite de tentativas no login

**Protege contra:** força bruta (programa testando milhares de senhas).

**Como:** login e cadastro aceitam no máximo 5 tentativas por minuto por endereço IP. Passou disso, a resposta é 429 com o cabeçalho `Retry-After: 60`, mesmo que a senha esteja certa.

**Onde:** `Infrastructure/LimiteDeTentativas.cs`; `[EnableRateLimiting]` em `Controllers/AuthController.cs`.

**Conferir:** 6 logins seguidos com senha errada: a 6ª resposta é 429.

### 8. Segredos fora do código e do repositório

**Protege contra:** senha do banco e chave do JWT vazando pelo GitHub.

**Como:** a string de conexão e a chave que assina os tokens ficam no `user-secrets` do .NET, fora da pasta do projeto. A API não sobe sem elas e avisa como configurar. O `.gitignore` bloqueia arquivos de segredo (`.env`, `appsettings.Local.json`, certificados).

**Onde:** `Program.cs` (leitura e checagem); `README.md`, seção API (configuração); `.gitignore`.

### 9. Chave própria para cada sensor, guardada como hash

**Protege contra:** leituras falsas enviadas por quem não é um sensor cadastrado.

**Como:** cada sensor envia a própria chave no cabeçalho `X-Chave-Dispositivo`. O banco guarda só o hash SHA-256 da chave; a API calcula o hash do que recebeu e compara. Chave errada ou ausente: 401, sem revelar quais sensores existem.

**Onde:** `Services/LeituraService.cs`; coluna `sensor.chave_api_hash` em `database/schema.sql`.

**Conferir:** `POST /api/leituras` com `X-Chave-Dispositivo: chave-falsa` devolve 401.

### 10. Erros sem detalhes internos

**Protege contra:** dar pistas a um atacante (nomes de tabelas, trechos de SQL, caminhos de arquivos).

**Como:** todo erro sai no formato padrão ProblemDetails, em português. Erro inesperado vira 500 com mensagem genérica; os detalhes ficam só no log do servidor. Mensagens internas de leitura do JSON também não são devolvidas.

**Onde:** `Infrastructure/TratadorDeExcecoes.cs`, `Infrastructure/RespostaDeValidacao.cs`; `AllowInputFormatterExceptionMessages = false` em `Program.cs`.

### 11. Login que não revela quais e-mails têm conta

**Protege contra:** alguém descobrir se uma pessoa usa o sistema.

**Como:** e-mail inexistente, senha errada e conta desativada recebem a mesma mensagem ("E-mail ou senha inválidos.") e levam o mesmo tempo: mesmo sem usuário, a senha é conferida contra um hash fictício com o mesmo custo.

**Onde:** `Services/AuthService.cs` e `Services/HashDeSenha.cs`.

### 12. Cabeçalhos de segurança e HTTPS fora do desenvolvimento

**Como:** toda resposta leva `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY` (a API não pode ser embutida em outra página) e `Referrer-Policy: no-referrer`. Fora do ambiente de desenvolvimento, a API redireciona para HTTPS e ativa HSTS, para que senha e token nunca trafeguem em texto aberto.

**Onde:** `Program.cs`.

---

## Limites conhecidos

- O limite de tentativas é por IP: várias pessoas atrás do mesmo roteador dividem o mesmo limite. Uma evolução seria limitar também por conta.
- Em desenvolvimento a API roda em HTTP (`localhost`), para facilitar os testes com o emulador Android.
- As chaves dos sensores de demonstração seguem um padrão previsível (`dev-` + código). Em produção, cada dispositivo receberia uma chave aleatória.
