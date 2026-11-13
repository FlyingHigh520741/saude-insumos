# Modelo de dados

Parte 1 da entrega · Banco de dados (PostgreSQL)

![Diagrama ER](diagrama-er.png)

Fonte do diagrama: [`diagrama-er.mmd`](diagrama-er.mmd) (Mermaid). Scripts: [`schema.sql`](../../database/schema.sql), [`seed.sql`](../../database/seed.sql) e [`consultas.sql`](../../database/consultas.sql).

## Entidades

| Entidade | O que representa | Regras de negócio no banco |
|---|---|---|
| `unidade` | Posto de saúde ou ONG onde o cidadão retira os itens | Tipo é `POSTO_SAUDE` ou `ONG`; nome único por cidade |
| `item` | O que o cidadão procura: medicamento, cesta básica, alimento ou item de higiene | Nome único; `requer_refrigeracao` indica os itens sensíveis à temperatura |
| `usuario` | Quem acessa o sistema | Perfil `CIDADAO`, `GESTOR` ou `ADMIN`; e-mail único e em minúsculas; senha guardada só como hash BCrypt; gestor sempre vinculado a uma unidade, cidadão e admin nunca |
| `estoque` | Quantidade de cada item em cada unidade | Um registro por par unidade × item; quantidade e mínimo nunca negativos |
| `sensor` | Dispositivo IoT que monitora um local de armazenamento | Tipo `TEMPERATURA` ou `UMIDADE`; faixa segura com mínimo menor que o máximo; umidade entre 0 e 100%; a chave do dispositivo é guardada só como hash SHA-256 |
| `leitura` | Cada medição enviada por um sensor | Índice por sensor e data para as consultas de histórico |
| `alerta` | Ocorrência aberta quando uma leitura sai da faixa segura | No máximo um alerta `ABERTO` por sensor (índice único parcial); alerta resolvido sempre tem data de resolução |

## Relacionamentos e cardinalidades

| Relacionamento | Cardinalidade | Leitura |
|---|---|---|
| unidade → estoque | 1 : N | Uma unidade mantém vários registros de estoque |
| item → estoque | 1 : N | Um item está no estoque de várias unidades |
| unidade ↔ item (via estoque) | N : N | O estoque é a tabela associativa, com atributos próprios (quantidade, mínimo, atualização) |
| unidade → sensor | 1 : N | Uma unidade possui vários sensores |
| unidade → usuario | 0..1 : N | Um gestor pertence a uma unidade; cidadão e admin não pertencem a nenhuma |
| sensor → leitura | 1 : N | Um sensor registra várias leituras |
| sensor → alerta | 1 : N | Um sensor gera vários alertas ao longo do tempo |
| leitura → alerta | 1 : 0..1 | Uma leitura dispara no máximo um alerta |
| usuario → alerta | 0..1 : N | Um gestor resolve vários alertas; um alerta aberto ainda não tem quem o resolveu |

## Normalização

O modelo está na terceira forma normal:

- **1FN:** todos os atributos são atômicos; não há listas nem grupos repetidos em uma coluna.
- **2FN:** todas as tabelas têm chave primária simples (`id`), então não há dependência parcial. Na tabela associativa `estoque`, a chave natural (`unidade_id`, `item_id`) é garantida por `UNIQUE`, e quantidade, mínimo e data de atualização dependem do par inteiro.
- **3FN:** não há dependência transitiva. Dados da unidade não se repetem no estoque, no sensor ou no usuário; dados do sensor não se repetem na leitura. O alerta não copia o valor lido: ele aponta para a leitura que o disparou.

Duas decisões conscientes:

- **A situação do estoque não é gravada.** "Disponível", "baixo" e "em falta" são calculados a partir de `quantidade` e `quantidade_minima`, assim nunca ficam desatualizados.
- **O tipo do alerta é gravado.** "Acima" ou "abaixo do limite" poderia ser deduzido da leitura e da faixa, mas a faixa do sensor pode mudar depois; gravar o tipo preserva o que aconteceu no momento.

## Consultas de uso

As consultas em [`consultas.sql`](../../database/consultas.sql) simulam o uso real de cada perfil:

| # | Quem usa | Pergunta que responde | Recursos de SQL |
|---|---|---|---|
| 1 | Cidadão | Onde encontro insulina hoje? | JOIN de 3 tabelas, CASE, ILIKE |
| 2 | Gestor | Como está o estoque de cada unidade? | JOIN, GROUP BY, COUNT com FILTER |
| 3 | Gestor | O que precisa ser reposto e quanto falta? | JOIN de 3 tabelas, expressão calculada |
| 4 | Admin | Quanto há de cada categoria por tipo de unidade? | JOIN, GROUP BY, SUM, COUNT DISTINCT |
| 5 | Gestor | Quais alertas estão em aberto e há quanto tempo? | JOIN de 4 tabelas, cálculo de intervalo |
| 6 | Gestor | Como os sensores se comportaram nas últimas 24 h? | LEFT JOIN, MIN, AVG, MAX, percentual |
| 7 | Gestor | Quais itens refrigerados estão em risco agora? | JOIN de 5 tabelas |
| 8 | Admin | Qual unidade demora mais para resolver alertas? | LEFT JOIN, AVG de intervalo, HAVING |
