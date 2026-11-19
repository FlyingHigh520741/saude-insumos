# Plano de testes

> Parte 3 da entrega. Execução e evidências de cada teste em [`docs/evidencias/`](../evidencias/README.md); testes automatizados em [`api/tests/SaudeInsumos.Tests`](../../api/tests/SaudeInsumos.Tests/).

## Objetivo

Confirmar que o cidadão encontra o que precisa, que cada perfil só faz o que pode e que os sensores avisam o gestor quando o estoque corre risco. Os casos de erro (dado inválido, sem login, perfil errado, sensor desconhecido) têm o mesmo peso que os casos de sucesso.

## Escopo

| Parte | O que é testado |
|---|---|
| API (parte 2) | Endpoints de unidades, disponibilidade, estoque, alertas e leituras; status HTTP; validação de entrada |
| Segurança (parte 5) | Login, senha só como hash, 401 sem token, 403 por perfil, limite de tentativas |
| App (parte 4) | Login, busca, detalhe, edição de estoque, alertas e configuração de unidades, no emulador contra a API |
| IoT (parte 6) | Simulador → API → alerta → app |

Fora do escopo: carga e desempenho, e outros aparelhos além do emulador Pixel 7 (Android 15).

## Como os testes são feitos

| Tipo | Ferramenta | Onde |
|---|---|---|
| Automatizado, regras de negócio | xUnit, sem banco (repositórios em memória) | `api/tests/.../Regras` |
| Automatizado, API | xUnit + `WebApplicationFactory`: a API sobe em memória e recebe chamadas HTTP de verdade, contra o banco `saude_insumos_testes`, recriado do `schema.sql` + `seed.sql` a cada execução | `api/tests/.../Api` |
| Manual, API | Swagger e `curl` | prints e logs em `docs/evidencias/` |
| Manual, app | Emulador Android contra a API local | prints em `docs/evidencias/app/` |
| Manual, IoT | `iot/simulador.py` contra a API | prints e logs em `docs/evidencias/` |

Um caso **passou** quando o status HTTP e o conteúdo da resposta (ou o que aparece na tela) são iguais ao esperado. Quando um caso falhou, o defeito foi corrigido e o caso executado de novo; a tabela mostra os dois momentos.

Para repetir os automatizados: `cd api` e `dotnet test` (README, seção 5).

## Casos de teste

Usuários do `seed.sql`, senha `Senha@123`: admin `admin@saudeinsumos.org`, gestora da UBS 1 `gestor.ubs@saudeinsumos.org`, cidadã `maria@email.com`. As linhas marcadas com **erro** testam um caso de erro.

| ID | Cenário | Entrada | Saída esperada | Status | Evidência |
|---|---|---|---|---|---|
| CT01 | Login com dados certos | `POST /api/auth/login` `{"email":"admin@saudeinsumos.org","senha":"Senha@123"}` | 200 com token JWT e `perfil: ADMIN` | Passou | Automatizado `Login_com_senha_certa_devolve_token_e_perfil`; app: teste 11 |
| CT02 | **erro** · Login com senha errada | Mesmo e-mail, senha `SenhaErrada@1` | 401, sem token, "E-mail ou senha inválidos." | Passou | Automatizado `Login_com_senha_errada_devolve_401_sem_token`; app: teste 17 |
| CT03 | **erro** · Login com e-mail que não existe | `ninguem@exemplo.com` | 401 com a mesma mensagem da senha errada (não revela quais e-mails têm conta) | Passou | Automatizado `Login_com_email_inexistente_devolve_a_mesma_resposta_da_senha_errada` |
| CT04 | **erro** · Rota protegida sem login | `GET /api/unidades`, `/api/disponibilidade`, `/api/alertas` sem token; e com token adulterado | 401 | Passou | Automatizado `Rota_protegida_sem_token_devolve_401`, `Token_adulterado_devolve_401` |
| CT05 | **erro** · Força bruta no login | 6 tentativas de login no mesmo minuto | As 5 primeiras são avaliadas; a 6ª devolve 429 com `Retry-After`, mesmo com a senha certa | Passou | Automatizado `Sexta_tentativa_de_login_no_mesmo_minuto_devolve_429` |
| CT06 | Cadastro de cidadão | `POST /api/auth/registrar` com nome, e-mail novo e senha de 8+ caracteres | 201, `perfil: CIDADAO`; no banco, só o hash BCrypt (`$2...`), nunca a senha | Passou | Automatizado `Cadastro_cria_cidadao_e_grava_so_o_hash_da_senha`; app: teste 11 |
| CT07 | **erro** · Cadastro inválido | E-mail já usado; senha `123` | 409; 400 com "A senha deve ter entre 8 e 64 caracteres." | Passou | Automatizado `Cadastro_com_email_ja_usado_devolve_409`, `Cadastro_com_senha_curta_devolve_400_com_a_mensagem` |
| CT08 | Admin cria, lê, edita e apaga uma unidade | `POST`, `GET`, `PUT`, `DELETE /api/unidades` | 201 com `Location` → 200 → 200 com o nome novo → 204 → 404 | Passou | Automatizado `Admin_cria_le_edita_e_apaga_uma_unidade`; Swagger: testes 01 a 03 |
| CT09 | **erro** · Unidade sem nome | `POST /api/unidades` com `"nome": ""` | 400 com "O nome é obrigatório." | Passou | Automatizado `Criar_unidade_sem_nome_devolve_400_com_a_mensagem_de_validacao`; Swagger: teste 04 |
| CT10 | **erro** · Recurso que não existe | `GET /api/unidades/99999`; `GET /api/unidades/99/disponibilidade` | 404 | Passou | Automatizado `Unidade_inexistente_devolve_404`; teste 07 |
| CT11 | **erro** · Cidadã tenta alterar dados | Token da cidadã: `PATCH /api/estoques/{id}` e `POST /api/unidades` | 403 nos dois | Passou | Automatizado `Cidada_nao_altera_estoque_nem_cria_unidade`; teste 08 |
| CT12 | Cidadã busca um medicamento | `GET /api/disponibilidade?busca=insulina`; no app, buscar "insulina" | Só a UBS Vila Esperança, com o item buscado | Passou | Automatizado `Busca_por_insulina_traz_so_as_unidades_que_tem_o_item`; app: testes 12 e 21 |
| CT13 | Busca sem resultado | `busca=xyzabc` | 200 com lista vazia; o app mostra "Nenhuma unidade tem esse item disponível." | Passou | Automatizado `Busca_sem_resultado_devolve_lista_vazia`; app: teste 21 |
| CT14 | Gestora atualiza o estoque da própria unidade | `PATCH /api/estoques/{id}` com quantidade 0, igual ao mínimo e acima do mínimo | 200 com situação `EM_FALTA`, `BAIXO` e `DISPONIVEL` | Passou | Automatizado `Gestor_atualiza_o_estoque_da_propria_unidade_e_a_situacao_e_recalculada`; app: testes 14 e 21 |
| CT15 | **erro** · Quantidade negativa | `PATCH /api/estoques/{id}` `{"quantidade": -5}` | 400 com "A quantidade deve estar entre 0 e 1.000.000." | Passou | Automatizado `Quantidade_negativa_devolve_400`; teste 08 |
| CT16 | **erro** · Gestora altera estoque de outra unidade | Gestora da UBS 1: `PATCH` num estoque da UBS 2 | 403 | Passou | Automatizado `Gestor_nao_altera_o_estoque_de_outra_unidade`; teste 08 |
| CT17 | Unidade desativada | Admin cria unidade com `ativo: false` | Some de `GET /api/unidades` e da busca do cidadão; aparece em `?incluirInativas=true` e no modo admin do app como "INATIVA" | Passou | Automatizado `Unidade_inativa_some_da_busca_do_cidadao_mas_aparece_para_o_admin`; app: teste 21 |
| CT18 | **erro** · Sensor sem chave ou com chave errada | `POST /api/leituras` sem `X-Chave-Dispositivo`; com `dev-SENSOR-QUE-NAO-EXISTE` | 401, leitura não gravada | Passou | Automatizado `Leitura_sem_chave_ou_com_chave_errada_devolve_401`, `Sem_chave_ou_com_chave_errada_a_leitura_e_recusada` |
| CT19 | **erro** · Leitura impossível | `{"valor": 500}` | 400 | Passou | Automatizado `Leitura_com_valor_impossivel_devolve_400` |
| CT20 | Geladeira acima do limite | Leituras de 9,9 e 10,4 °C no sensor `UBS01-GEL-TEMP` (faixa 2 a 8) | A 1ª abre alerta `ACIMA_DO_LIMITE`; a 2ª não duplica e aponta para o mesmo alerta | Passou | Automatizado `Leitura_fora_da_faixa_abre_um_alerta_sem_duplicar_e_o_gestor_resolve`, `Leituras_seguidas_fora_da_faixa_geram_um_alerta_so`; simulador: teste 05 |
| CT21 | Geladeira abaixo do limite | Simulador `--falha UBS02-GEL-TEMP --abaixo` | Alerta `ABAIXO_DO_LIMITE` | Passou | Automatizado `Leitura_fora_da_faixa_abre_alerta_do_tipo_certo`; simulador: teste 18 |
| CT22 | Gestora resolve o alerta | `PUT /api/alertas/{id}/resolver`; depois, de novo; depois, nova leitura fora da faixa | 200 `RESOLVIDO`; 409 "Este alerta já foi resolvido."; um alerta novo é aberto | Passou | Automatizado (mesmo do CT20); testes 06 e 08 |
| CT23 | **erro** · Alertas de outra unidade e da cidadã | Gestor da ONG resolve alerta da UBS 2; cidadã lista alertas | 403 nos dois | Passou | Automatizado `Gestor_nao_resolve_alerta_de_outra_unidade_e_cidada_nao_ve_alertas`; teste 08 |
| CT24 | Sensor → API → app | Simulador com a geladeira da UBS 1 em falha, gestora logada no app | O alerta aparece na aba Alertas com valor e faixa; "Marcar como resolvido" o tira da lista | Passou | App: testes 13 e 19 |
| CT25 | **erro** · Usuário removido usa o token antigo | Admin remove um gestor; o gestor usa o token que já tinha | 401 "Esta conta foi removida ou desativada." | Falhou na 1ª execução (o token ainda funcionava); passou depois da correção | Teste 09 |
| CT26 | Admin salva a unidade sem mexer no telefone | No app, abrir a unidade 2 e salvar | Telefone mantido | Falhou na 1ª execução (o telefone era apagado); passou depois da correção | Testes 15 e 17 |
| CT27 | Botão "← Voltar" no app | Tocar no texto, no detalhe e no admin | Volta à tela anterior | Falhou na 1ª execução (ficava sob a barra de status); passou depois da correção | Testes 16 e 17 |
| CT28 | App compila seguindo o README | `assembleDebug` com o projeto em `Área de Trabalho` | Build concluído | Falhou na 1ª execução (caminho com acento); passou depois da correção | Teste 21 |
| CT29 | Alerta novo aparece sem sair da aba | Gestora com a aba Alertas aberta e vazia; o simulador abre um alerta na geladeira da UBS 1; ela puxa a lista para baixo | O alerta aparece; depois de resolvido, puxar de novo mostra "Nenhum alerta aberto." | Falhou na 1ª execução (a aba não tinha o gesto; era preciso sair e voltar); passou depois da correção | Testes 19 e 22 |

**Resumo:** 29 casos, 14 deles de erro. Os 29 passam na versão atual; 5 falharam na primeira execução e foram corrigidos (CT25 a CT29). Os automatizados cobrem 23 casos com 44 testes; os outros 6 são do app e do simulador, testados à mão.

## Defeitos encontrados

| Caso | Defeito | Correção |
|---|---|---|
| CT25 | O token de um usuário removido continuava valendo até expirar (2 h) | A cada requisição, a API confere se a conta do token ainda existe e está ativa |
| CT26 | Salvar a unidade pelo app apagava o telefone, porque a tela não enviava o campo | A tela passou a carregar e enviar o telefone, com validação |
| CT27 | O "← Voltar" ficava por baixo da barra de status do Android e não respondia ao toque | As telas passaram a reservar o espaço das barras do sistema (`safeDrawingPadding`) |
| CT28 | O plugin do Android recusa compilar em pasta com acento, comum no Windows ("Área de Trabalho") | `android.overridePathCheck=true` no `mobile/gradle.properties` |
| CT29 | A aba Alertas só carregava ao abrir: um alerta novo não aparecia sem sair e voltar | "Puxar para atualizar" na aba Alertas, que funciona também com a lista vazia |

**Observação ainda em aberto**, que não impede o uso:
- No modo de configuração do admin, o botão flutuante cobre a ponta do botão "Criar nova unidade" quando a lista enche a tela (teste 21).
