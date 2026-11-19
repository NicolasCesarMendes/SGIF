/*
    Massa de dados para ambiente de desenvolvimento do SGIF.

    Pré-requisito: execute depois de criar as tabelas do banco SGIFBancoDados.
    Segurança: o script só roda se as tabelas principais estiverem vazias; assim
    ele não mistura dados de demonstração com dados já cadastrados.

    Credenciais das três contas criadas:
      administrador@sgif.local / SGIF@2026
      manutencao@sgif.local   / SGIF@2026
      operacao@sgif.local     / SGIF@2026
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;

IF EXISTS (SELECT 1 FROM dbo.Usuarios)
   OR EXISTS (SELECT 1 FROM dbo.Trens)
   OR EXISTS (SELECT 1 FROM dbo.Locomotivas)
   OR EXISTS (SELECT 1 FROM dbo.Vagoes)
   OR EXISTS (SELECT 1 FROM dbo.Sensores)
   OR EXISTS (SELECT 1 FROM dbo.Leituras)
   OR EXISTS (SELECT 1 FROM dbo.Alertas)
BEGIN
    THROW 51000, 'A massa de dados só pode ser executada em um banco vazio.', 1;
END;
GO

BEGIN TRANSACTION;

-- Hash ASP.NET Core Identity da senha SGIF@2026.
DECLARE @senhaHash nvarchar(256) =
    'AQAAAAIAAYagAAAAEAZdQLXbfyk1LXDLzEn2BMkOIMOeJbftKuxSgOncoYUDiGGJ/94o1KQoi0jaR996bQ==';

INSERT INTO dbo.Usuarios (nome, email, senha, nivel_acesso, ativo)
VALUES
    ('Ana Martins', 'administrador@sgif.local', @senhaHash, 1, 1),
    ('Bruno Ribeiro', 'manutencao@sgif.local', @senhaHash, 2, 1),
    ('Carla Nunes', 'operacao@sgif.local', @senhaHash, 3, 1),
    ('Conta Inativa (QA)', 'inativo@sgif.local', @senhaHash, 3, 0);

INSERT INTO dbo.Trens (identificacao)
VALUES ('EXP-101'), ('CARGA-204'), ('CARGA-310');

DECLARE @trem101 int = (SELECT id_trem FROM dbo.Trens WHERE identificacao = 'EXP-101');
DECLARE @trem204 int = (SELECT id_trem FROM dbo.Trens WHERE identificacao = 'CARGA-204');
DECLARE @trem310 int = (SELECT id_trem FROM dbo.Trens WHERE identificacao = 'CARGA-310');

INSERT INTO dbo.Locomotivas
    (numero_identificacao, modelo, fabricante, ano_fabricacao, status, id_trem)
VALUES
    ('L-1001', 'GE ES44AC', 'Wabtec', 2018, 'Ativo', @trem101),
    ('L-1002', 'EMD SD70ACe', 'Progress Rail', 2016, 'Em manutencao', @trem204),
    ('L-1003', 'GE AC4400CW', 'Wabtec', 2014, 'Ativo', @trem310),
    ('L-1004', 'Siemens Vectron', 'Siemens Mobility', 2021, 'Inativo', NULL);

INSERT INTO dbo.Vagoes
    (numero_identificacao, tipo, capacidade, status, id_trem)
VALUES
    ('V-2001', 'Graneleiro', 78.50, 'Ativo', @trem101),
    ('V-2002', 'Tanque', 92.00, 'Ativo', @trem101),
    ('V-2003', 'Plataforma', 65.75, 'Em manutencao', @trem204),
    ('V-2004', 'Hopper', 81.25, 'Ativo', @trem204),
    ('V-2005', 'Gôndola', 70.00, 'Inativo', NULL),
    ('V-2006', 'Refrigerado', 54.50, 'Ativo', @trem310);

DECLARE @l1001 int = (SELECT id_locomotiva FROM dbo.Locomotivas WHERE numero_identificacao = 'L-1001');
DECLARE @l1002 int = (SELECT id_locomotiva FROM dbo.Locomotivas WHERE numero_identificacao = 'L-1002');
DECLARE @l1003 int = (SELECT id_locomotiva FROM dbo.Locomotivas WHERE numero_identificacao = 'L-1003');
DECLARE @l1004 int = (SELECT id_locomotiva FROM dbo.Locomotivas WHERE numero_identificacao = 'L-1004');
DECLARE @v2001 int = (SELECT id_vagao FROM dbo.Vagoes WHERE numero_identificacao = 'V-2001');
DECLARE @v2002 int = (SELECT id_vagao FROM dbo.Vagoes WHERE numero_identificacao = 'V-2002');
DECLARE @v2003 int = (SELECT id_vagao FROM dbo.Vagoes WHERE numero_identificacao = 'V-2003');
DECLARE @v2004 int = (SELECT id_vagao FROM dbo.Vagoes WHERE numero_identificacao = 'V-2004');
DECLARE @v2005 int = (SELECT id_vagao FROM dbo.Vagoes WHERE numero_identificacao = 'V-2005');
DECLARE @v2006 int = (SELECT id_vagao FROM dbo.Vagoes WHERE numero_identificacao = 'V-2006');

-- Dois sensores por ativo: temperatura e vibração. Há um sensor inativo para testar o histórico preservado.
INSERT INTO dbo.Sensores
    (tipo, modelo, valor_minimo, valor_maximo, limite_atencao, limite_critico, id_locomotiva, id_vagao, ativo)
VALUES
    ('Temperatura', 'TMP-900', 0, 150, 85, 100, @l1001, NULL, 1),
    ('Vibracao',    'VIB-400', 0, 20, 8, 10, @l1001, NULL, 1),
    ('Temperatura', 'TMP-900', 0, 150, 85, 100, @l1002, NULL, 1),
    ('Vibracao',    'VIB-400', 0, 20, 8, 10, @l1002, NULL, 1),
    ('Temperatura', 'TMP-750', 0, 150, 85, 100, @l1003, NULL, 1),
    ('Vibracao',    'VIB-300', 0, 20, 8, 10, @l1003, NULL, 1),
    ('Temperatura', 'TMP-750', 0, 150, 85, 100, @l1004, NULL, 0),
    ('Vibracao',    'VIB-300', 0, 20, 8, 10, @l1004, NULL, 0),
    ('Temperatura', 'TMP-900', 0, 150, 85, 100, NULL, @v2001, 1),
    ('Vibracao',    'VIB-400', 0, 20, 8, 10, NULL, @v2001, 1),
    ('Temperatura', 'TMP-750', 0, 150, 85, 100, NULL, @v2002, 1),
    ('Vibracao',    'VIB-300', 0, 20, 8, 10, NULL, @v2002, 1),
    ('Temperatura', 'TMP-900', 0, 150, 85, 100, NULL, @v2003, 1),
    ('Vibracao',    'VIB-400', 0, 20, 8, 10, NULL, @v2003, 1),
    ('Temperatura', 'TMP-750', 0, 150, 85, 100, NULL, @v2004, 1),
    ('Vibracao',    'VIB-300', 0, 20, 8, 10, NULL, @v2004, 1),
    ('Temperatura', 'TMP-750', 0, 150, 85, 100, NULL, @v2005, 0),
    ('Vibracao',    'VIB-300', 0, 20, 8, 10, NULL, @v2005, 0),
    ('Temperatura', 'TMP-900', 0, 150, 85, 100, NULL, @v2006, 1),
    ('Vibracao',    'VIB-400', 0, 20, 8, 10, NULL, @v2006, 1);

DECLARE @agora datetime2 = SYSDATETIME();

-- Histórico normal dos últimos sete dias, com pontos suficientes para gráficos e análises.
;WITH HorasAtras AS
(
    SELECT horas FROM (VALUES (168), (156), (144), (132), (120), (108), (96), (84),
                              (72), (60), (48), (36), (24), (12), (6)) AS h(horas)
)
INSERT INTO dbo.Leituras (id_sensor, valor, data_hora)
SELECT s.id_sensor,
       CAST(CASE s.tipo
                WHEN 'Temperatura' THEN 55.00 + (ABS(CHECKSUM(NEWID())) % 1800) / 100.0
                ELSE 3.00 + (ABS(CHECKSUM(NEWID())) % 250) / 100.0
            END AS decimal(10, 2)),
       DATEADD(HOUR, -h.horas, @agora)
FROM dbo.Sensores s
CROSS JOIN HorasAtras h;

DECLARE @leiturasDeAlerta TABLE (id_leitura int NOT NULL, id_sensor int NOT NULL, codigo varchar(20) NOT NULL);

-- Leituras propositalmente fora do limite para demonstrar a fila de alertas.
INSERT INTO dbo.Leituras (id_sensor, valor, data_hora)
OUTPUT inserted.id_leitura, inserted.id_sensor, 'CRITICO_ABERTO' INTO @leiturasDeAlerta
SELECT id_sensor, 108.50, DATEADD(MINUTE, -15, @agora) FROM dbo.Sensores WHERE id_locomotiva = @l1001 AND tipo = 'Temperatura';

INSERT INTO dbo.Leituras (id_sensor, valor, data_hora)
OUTPUT inserted.id_leitura, inserted.id_sensor, 'ATENCAO_ANALISE' INTO @leiturasDeAlerta
SELECT id_sensor, 8.70, DATEADD(HOUR, -2, @agora) FROM dbo.Sensores WHERE id_locomotiva = @l1002 AND tipo = 'Vibracao';

INSERT INTO dbo.Leituras (id_sensor, valor, data_hora)
OUTPUT inserted.id_leitura, inserted.id_sensor, 'CRITICO_RESOLVIDO' INTO @leiturasDeAlerta
SELECT id_sensor, 104.20, DATEADD(DAY, -2, @agora) FROM dbo.Sensores WHERE id_vagao = @v2003 AND tipo = 'Temperatura';

INSERT INTO dbo.Leituras (id_sensor, valor, data_hora)
OUTPUT inserted.id_leitura, inserted.id_sensor, 'ATENCAO_RESOLVIDO' INTO @leiturasDeAlerta
SELECT id_sensor, 8.35, DATEADD(DAY, -4, @agora) FROM dbo.Sensores WHERE id_vagao = @v2006 AND tipo = 'Vibracao';

DECLARE @responsavelManutencao int = (SELECT id_usuario FROM dbo.Usuarios WHERE email = 'manutencao@sgif.local');
DECLARE @responsavelAdmin int = (SELECT id_usuario FROM dbo.Usuarios WHERE email = 'administrador@sgif.local');

INSERT INTO dbo.Alertas
    (id_leitura, nivel, descricao, data_hora, status, id_usuario_responsavel, data_resolucao)
SELECT id_leitura,
       CASE WHEN codigo LIKE 'CRITICO%' THEN 'Critico' ELSE 'Atencao' END,
       CASE codigo
           WHEN 'CRITICO_ABERTO' THEN 'Temperatura em 108,5 °C: atingiu o limite crítico (100 °C).'
           WHEN 'ATENCAO_ANALISE' THEN 'Vibração em 8,7 mm/s: atingiu o limite de atenção (8 mm/s).'
           WHEN 'CRITICO_RESOLVIDO' THEN 'Temperatura em 104,2 °C: atingiu o limite crítico (100 °C).'
           ELSE 'Vibração em 8,35 mm/s: atingiu o limite de atenção (8 mm/s).'
       END,
       CASE codigo
           WHEN 'CRITICO_ABERTO' THEN DATEADD(MINUTE, -15, @agora)
           WHEN 'ATENCAO_ANALISE' THEN DATEADD(HOUR, -2, @agora)
           WHEN 'CRITICO_RESOLVIDO' THEN DATEADD(DAY, -2, @agora)
           ELSE DATEADD(DAY, -4, @agora)
       END,
       CASE codigo
           WHEN 'CRITICO_ABERTO' THEN 'Aberto'
           WHEN 'ATENCAO_ANALISE' THEN 'Em analise'
           ELSE 'Resolvido'
       END,
       CASE codigo
           WHEN 'ATENCAO_ANALISE' THEN @responsavelManutencao
           WHEN 'CRITICO_RESOLVIDO' THEN @responsavelAdmin
           WHEN 'ATENCAO_RESOLVIDO' THEN @responsavelManutencao
           ELSE NULL
       END,
       CASE codigo
           WHEN 'CRITICO_RESOLVIDO' THEN DATEADD(HOUR, -30, @agora)
           WHEN 'ATENCAO_RESOLVIDO' THEN DATEADD(DAY, -3, @agora)
           ELSE NULL
       END
FROM @leiturasDeAlerta;

COMMIT TRANSACTION;

SELECT
    (SELECT COUNT(*) FROM dbo.Usuarios) AS usuarios,
    (SELECT COUNT(*) FROM dbo.Trens) AS trens,
    (SELECT COUNT(*) FROM dbo.Locomotivas) AS locomotivas,
    (SELECT COUNT(*) FROM dbo.Vagoes) AS vagoes,
    (SELECT COUNT(*) FROM dbo.Sensores) AS sensores,
    (SELECT COUNT(*) FROM dbo.Leituras) AS leituras,
    (SELECT COUNT(*) FROM dbo.Alertas) AS alertas;
