-- =============================================================================
-- Saúde & Insumos — Consultas de uso real
-- Executar depois do schema.sql e do seed.sql.
--
-- Regra de situação do estoque, usada em várias consultas:
--   quantidade = 0                  -> EM_FALTA
--   quantidade <= quantidade_minima -> BAIXO
--   caso contrário                  -> DISPONIVEL
-- =============================================================================

-- Os scripts estão em UTF-8. Isto evita acentos trocados quando o terminal
-- (comum no Windows) usa outra codificação.
SET client_encoding = 'UTF8';


-- 1) CIDADÃO: "Onde encontro insulina hoje?"
--    Unidades ativas que têm o item, com a situação e quando o estoque foi
--    atualizado. É a consulta que evita a viagem perdida.
SELECT u.nome                                    AS unidade,
       u.bairro,
       u.horario_funcionamento,
       e.quantidade,
       CASE WHEN e.quantidade <= e.quantidade_minima THEN 'BAIXO'
            ELSE 'DISPONIVEL' END                AS situacao,
       to_char(e.atualizado_em, 'DD/MM HH24:MI') AS atualizado_em
FROM estoque e
JOIN unidade u ON u.id = e.unidade_id
JOIN item    i ON i.id = e.item_id
WHERE i.nome ILIKE '%insulina%'
  AND e.quantidade > 0
  AND u.ativo
ORDER BY e.quantidade DESC;


-- 2) GESTOR: panorama do estoque de cada unidade
--    Quantos itens estão disponíveis, baixos ou em falta.
SELECT u.nome AS unidade,
       u.tipo,
       COUNT(*)                                                                   AS itens_cadastrados,
       COUNT(*) FILTER (WHERE e.quantidade > e.quantidade_minima)                 AS disponiveis,
       COUNT(*) FILTER (WHERE e.quantidade > 0 AND e.quantidade <= e.quantidade_minima) AS baixos,
       COUNT(*) FILTER (WHERE e.quantidade = 0)                                   AS em_falta
FROM unidade u
JOIN estoque e ON e.unidade_id = u.id
GROUP BY u.id, u.nome, u.tipo
ORDER BY em_falta DESC, baixos DESC;


-- 3) GESTOR: lista de reposição
--    Itens em falta ou abaixo do mínimo, com quanto falta para o mínimo.
SELECT u.nome                                  AS unidade,
       i.nome                                  AS item,
       i.categoria,
       e.quantidade,
       e.quantidade_minima,
       e.quantidade_minima - e.quantidade      AS deficit,
       CASE WHEN e.quantidade = 0 THEN 'EM_FALTA' ELSE 'BAIXO' END AS situacao
FROM estoque e
JOIN unidade u ON u.id = e.unidade_id
JOIN item    i ON i.id = e.item_id
WHERE e.quantidade <= e.quantidade_minima
ORDER BY (e.quantidade = 0) DESC, deficit DESC;


-- 4) ADMIN: total disponível por categoria de item e tipo de unidade
SELECT i.categoria,
       u.tipo                     AS tipo_unidade,
       COUNT(DISTINCT u.id)       AS unidades_com_item,
       SUM(e.quantidade)          AS quantidade_total
FROM estoque e
JOIN item    i ON i.id = e.item_id
JOIN unidade u ON u.id = e.unidade_id
GROUP BY i.categoria, u.tipo
ORDER BY i.categoria, u.tipo;


-- 5) GESTOR: alertas em aberto, do mais antigo para o mais recente
--    Mostra o valor que disparou o alerta, a faixa segura e há quanto tempo
--    o problema está sem solução.
SELECT u.nome                                        AS unidade,
       s.codigo                                      AS sensor,
       s.tipo,
       s.local,
       l.valor                                       AS valor_lido,
       s.limite_minimo || ' a ' || s.limite_maximo   AS faixa_segura,
       a.tipo                                        AS ocorrencia,
       to_char(a.aberto_em, 'DD/MM HH24:MI')         AS aberto_em,
       date_trunc('minute', now() - a.aberto_em)     AS tempo_em_aberto
FROM alerta  a
JOIN sensor  s ON s.id = a.sensor_id
JOIN unidade u ON u.id = s.unidade_id
JOIN leitura l ON l.id = a.leitura_id
WHERE a.status = 'ABERTO'
ORDER BY a.aberto_em;


-- 6) GESTOR: comportamento de cada sensor nas últimas 24 horas
--    Mínimo, média e máximo, e quantas leituras saíram da faixa segura.
SELECT u.nome                    AS unidade,
       s.codigo                  AS sensor,
       s.tipo,
       COUNT(l.id)               AS leituras,
       MIN(l.valor)              AS minimo,
       ROUND(AVG(l.valor), 2)    AS media,
       MAX(l.valor)              AS maximo,
       COUNT(l.id) FILTER (WHERE l.valor NOT BETWEEN s.limite_minimo AND s.limite_maximo) AS fora_da_faixa,
       ROUND(100.0 * COUNT(l.id) FILTER (WHERE l.valor NOT BETWEEN s.limite_minimo AND s.limite_maximo)
             / NULLIF(COUNT(l.id), 0), 1) AS pct_fora_da_faixa
FROM sensor  s
JOIN unidade u ON u.id = s.unidade_id
LEFT JOIN leitura l ON l.sensor_id = s.id
                   AND l.registrado_em >= now() - interval '24 hours'
GROUP BY u.nome, s.id, s.codigo, s.tipo
ORDER BY fora_da_faixa DESC, u.nome;


-- 7) GESTOR: itens refrigerados em risco agora
--    Itens que precisam de refrigeração e estão em unidades com alerta de
--    temperatura em aberto. É a lista do que precisa ser remanejado já.
SELECT u.nome            AS unidade,
       s.local,
       l.valor           AS temperatura_atual,
       i.nome            AS item_em_risco,
       e.quantidade
FROM alerta  a
JOIN sensor  s ON s.id = a.sensor_id AND s.tipo = 'TEMPERATURA'
JOIN leitura l ON l.id = a.leitura_id
JOIN unidade u ON u.id = s.unidade_id
JOIN estoque e ON e.unidade_id = u.id AND e.quantidade > 0
JOIN item    i ON i.id = e.item_id AND i.requer_refrigeracao
WHERE a.status = 'ABERTO'
ORDER BY e.quantidade DESC;


-- 8) ADMIN: desempenho das unidades no atendimento aos alertas
--    Total de alertas, quantos estão abertos e o tempo médio até a resolução.
SELECT u.nome                                              AS unidade,
       COUNT(a.id)                                         AS total_alertas,
       COUNT(a.id) FILTER (WHERE a.status = 'ABERTO')      AS abertos,
       date_trunc('minute', AVG(a.resolvido_em - a.aberto_em)) AS tempo_medio_resolucao
FROM unidade u
JOIN sensor  s ON s.unidade_id = u.id
LEFT JOIN alerta a ON a.sensor_id = s.id
GROUP BY u.id, u.nome
HAVING COUNT(a.id) > 0
ORDER BY abertos DESC, total_alertas DESC;
