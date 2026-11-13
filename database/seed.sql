-- =============================================================================
-- Saúde & Insumos — Carga inicial de demonstração
-- Executar depois do schema.sql, em um banco recém-criado.
--
-- Os ids são gerados na ordem dos INSERTs (1, 2, 3...), por isso as chaves
-- estrangeiras abaixo usam esses números. Leituras e alertas são relativos a
-- now(), assim a demonstração sempre mostra dados das últimas 24 horas.
--
-- Senha de todos os usuários de demonstração: Senha@123
-- Chave de cada sensor (usada pelo simulador IoT): dev-<codigo do sensor>
-- =============================================================================

-- Os scripts estão em UTF-8. Isto evita acentos trocados quando o terminal
-- (comum no Windows) usa outra codificação.
SET client_encoding = 'UTF8';

BEGIN;

-- -----------------------------------------------------------------------------
-- Unidades (ids 1 a 4)
-- -----------------------------------------------------------------------------
INSERT INTO unidade (nome, tipo, endereco, bairro, cidade, uf, telefone, horario_funcionamento) VALUES
('UBS Vila Esperança',            'POSTO_SAUDE', 'Rua das Acácias, 120',          'Vila Esperança',   'São Paulo', 'SP', '(11) 3000-1001', 'Seg a sex, 7h às 19h'),
('UBS Jardim das Flores',         'POSTO_SAUDE', 'Av. das Hortênsias, 455',       'Jardim das Flores', 'São Paulo', 'SP', '(11) 3000-1002', 'Seg a sex, 7h às 17h'),
('ONG Mesa Solidária',            'ONG',         'Rua do Mercado, 78',            'Parque Novo Mundo', 'São Paulo', 'SP', '(11) 3000-2001', 'Ter e qui, 9h às 16h; sáb, 8h às 12h'),
('Associação Mãos que Ajudam',    'ONG',         'Travessa São Benedito, 15',     'Cidade Tiradentes', 'São Paulo', 'SP', '(11) 3000-2002', 'Seg, qua e sex, 13h às 18h');

-- -----------------------------------------------------------------------------
-- Itens (ids 1 a 10)
-- -----------------------------------------------------------------------------
INSERT INTO item (nome, categoria, unidade_medida, descricao, requer_refrigeracao) VALUES
('Dipirona 500 mg',           'MEDICAMENTO',  'caixa',   'Analgésico e antitérmico, caixa com 10 comprimidos', FALSE),
('Paracetamol 750 mg',        'MEDICAMENTO',  'caixa',   'Analgésico e antitérmico, caixa com 20 comprimidos', FALSE),
('Losartana 50 mg',           'MEDICAMENTO',  'caixa',   'Anti-hipertensivo de uso contínuo, caixa com 30 comprimidos', FALSE),
('Metformina 850 mg',         'MEDICAMENTO',  'caixa',   'Antidiabético de uso contínuo, caixa com 30 comprimidos', FALSE),
('Insulina NPH 100 UI/ml',    'MEDICAMENTO',  'frasco',  'Frasco de 10 ml; conservar entre 2 °C e 8 °C', TRUE),
('Vacina Influenza',          'MEDICAMENTO',  'dose',    'Vacina contra a gripe; conservar entre 2 °C e 8 °C', TRUE),
('Cesta básica',              'CESTA_BASICA', 'unidade', 'Arroz, feijão, óleo, açúcar, café, macarrão e farinha', FALSE),
('Leite em pó integral 400 g','ALIMENTO',     'lata',    'Prioridade para famílias com crianças pequenas', FALSE),
('Kit de higiene pessoal',    'HIGIENE',      'kit',     'Sabonete, creme dental, escova e absorventes', FALSE),
('Fralda geriátrica G',       'HIGIENE',      'pacote',  'Pacote com 8 unidades', FALSE);

-- -----------------------------------------------------------------------------
-- Usuários (ids 1 a 5) — senha Senha@123 com hash BCrypt (custo 10)
-- -----------------------------------------------------------------------------
INSERT INTO usuario (nome, email, senha_hash, perfil, unidade_id) VALUES
('Administrador do Sistema', 'admin@saudeinsumos.org',      crypt('Senha@123', gen_salt('bf', 10)), 'ADMIN',   NULL),
('Carla Mendes',             'gestor.ubs@saudeinsumos.org', crypt('Senha@123', gen_salt('bf', 10)), 'GESTOR',  1),
('Roberto Alves',            'gestor.ong@saudeinsumos.org', crypt('Senha@123', gen_salt('bf', 10)), 'GESTOR',  3),
('Maria da Silva',           'maria@email.com',             crypt('Senha@123', gen_salt('bf', 10)), 'CIDADAO', NULL),
('José Pereira',             'jose@email.com',              crypt('Senha@123', gen_salt('bf', 10)), 'CIDADAO', NULL);

-- -----------------------------------------------------------------------------
-- Estoque — mistura de itens disponíveis, abaixo do mínimo e em falta
-- -----------------------------------------------------------------------------
INSERT INTO estoque (unidade_id, item_id, quantidade, quantidade_minima, atualizado_em) VALUES
-- UBS Vila Esperança
(1, 1, 180, 50, now() - interval '2 hours'),
(1, 2,  35, 40, now() - interval '2 hours'),   -- abaixo do mínimo
(1, 3,  90, 30, now() - interval '1 day'),
(1, 4,   0, 30, now() - interval '3 hours'),   -- em falta
(1, 5,  24, 10, now() - interval '40 minutes'),
(1, 6, 120, 50, now() - interval '40 minutes'),
-- UBS Jardim das Flores
(2, 1,  60, 50, now() - interval '5 hours'),
(2, 2, 110, 40, now() - interval '5 hours'),
(2, 3,  12, 30, now() - interval '6 hours'),   -- abaixo do mínimo
(2, 4,  75, 30, now() - interval '6 hours'),
(2, 5,   0, 10, now() - interval '1 hour'),    -- em falta
(2, 6,  45, 50, now() - interval '1 hour'),    -- abaixo do mínimo
-- ONG Mesa Solidária
(3, 7,  42, 20, now() - interval '30 minutes'),
(3, 8,  15, 25, now() - interval '30 minutes'), -- abaixo do mínimo
(3, 9,  60, 20, now() - interval '1 day'),
-- Associação Mãos que Ajudam
(4, 7,   0, 15, now() - interval '4 hours'),   -- em falta
(4, 9,  18, 10, now() - interval '4 hours'),
(4, 10, 25, 10, now() - interval '2 days');

-- -----------------------------------------------------------------------------
-- Sensores (ids 1 a 6) — faixa segura conforme o que fica armazenado no local
-- -----------------------------------------------------------------------------
INSERT INTO sensor (unidade_id, codigo, tipo, local, limite_minimo, limite_maximo, chave_api_hash) VALUES
(1, 'UBS01-GEL-TEMP',  'TEMPERATURA', 'Geladeira de vacinas e insulina',  2.00,  8.00, encode(sha256(convert_to('dev-UBS01-GEL-TEMP',  'UTF8')), 'hex')),
(1, 'UBS01-FARM-UMID', 'UMIDADE',     'Farmácia — prateleiras',          30.00, 65.00, encode(sha256(convert_to('dev-UBS01-FARM-UMID', 'UTF8')), 'hex')),
(2, 'UBS02-GEL-TEMP',  'TEMPERATURA', 'Geladeira de vacinas e insulina',  2.00,  8.00, encode(sha256(convert_to('dev-UBS02-GEL-TEMP',  'UTF8')), 'hex')),
(2, 'UBS02-FARM-TEMP', 'TEMPERATURA', 'Farmácia — ambiente',             15.00, 30.00, encode(sha256(convert_to('dev-UBS02-FARM-TEMP', 'UTF8')), 'hex')),
(3, 'ONG03-DEP-TEMP',  'TEMPERATURA', 'Depósito de alimentos',           10.00, 30.00, encode(sha256(convert_to('dev-ONG03-DEP-TEMP',  'UTF8')), 'hex')),
(3, 'ONG03-DEP-UMID',  'UMIDADE',     'Depósito de alimentos',           30.00, 70.00, encode(sha256(convert_to('dev-ONG03-DEP-UMID',  'UTF8')), 'hex'));

-- -----------------------------------------------------------------------------
-- Leituras normais: uma a cada 15 minutos nas últimas 24 horas, oscilando
-- dentro da faixa segura de cada sensor
-- -----------------------------------------------------------------------------
INSERT INTO leitura (sensor_id, valor, registrado_em)
SELECT s.id,
       round((p.base + p.amplitude * sin(g * pi() / 24))::numeric, 2),
       now() - g * interval '15 minutes'
FROM sensor s
JOIN (VALUES
        ('UBS01-GEL-TEMP',   5.0,  1.5),
        ('UBS01-FARM-UMID', 50.0,  8.0),
        ('UBS02-GEL-TEMP',   5.0,  1.8),
        ('UBS02-FARM-TEMP', 23.0,  3.0),
        ('ONG03-DEP-TEMP',  24.0,  4.0),
        ('ONG03-DEP-UMID',  58.0,  6.0)
     ) AS p (codigo, base, amplitude) ON p.codigo = s.codigo
CROSS JOIN generate_series(4, 96) AS g;

-- -----------------------------------------------------------------------------
-- Leituras fora da faixa (as que geraram alertas)
-- -----------------------------------------------------------------------------
INSERT INTO leitura (sensor_id, valor, registrado_em) VALUES
(1,  9.20, now() - interval '6 hours'),               -- geladeira UBS01: porta mal fechada
(1,  9.80, now() - interval '5 hours 45 minutes'),    -- segue fora da faixa: não duplica o alerta
(1,  6.10, now() - interval '5 hours'),               -- voltou ao normal
(3,  7.40, now() - interval '30 minutes'),
(3,  8.90, now() - interval '10 minutes'),            -- geladeira UBS02 esquentando agora
(6, 66.00, now() - interval '20 minutes'),
(6, 72.50, now() - interval '5 minutes');             -- umidade alta no depósito da ONG

-- -----------------------------------------------------------------------------
-- Alertas: um já resolvido e dois em aberto
-- -----------------------------------------------------------------------------
INSERT INTO alerta (sensor_id, leitura_id, tipo, status, aberto_em, resolvido_em, resolvido_por, observacao)
SELECT 1, l.id, 'ACIMA_DO_LIMITE', 'RESOLVIDO', l.registrado_em, l.registrado_em + interval '40 minutes', 2,
       'Porta da geladeira mal fechada. Insulinas e vacinas conferidas e mantidas.'
FROM leitura l WHERE l.sensor_id = 1 AND l.valor = 9.20;

INSERT INTO alerta (sensor_id, leitura_id, tipo, aberto_em)
SELECT 3, l.id, 'ACIMA_DO_LIMITE', l.registrado_em
FROM leitura l WHERE l.sensor_id = 3 AND l.valor = 8.90;

INSERT INTO alerta (sensor_id, leitura_id, tipo, aberto_em)
SELECT 6, l.id, 'ACIMA_DO_LIMITE', l.registrado_em
FROM leitura l WHERE l.sensor_id = 6 AND l.valor = 72.50;

COMMIT;
