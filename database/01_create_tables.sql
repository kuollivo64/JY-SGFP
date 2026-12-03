BEGIN;

-- =============================================
-- TABLA DE PERSONAS
-- =============================================

CREATE TABLE IF NOT EXISTS public.sgper (
    percodcli BIGINT GENERATED ALWAYS AS IDENTITY,
    pernombre VARCHAR(100) NOT NULL,
    perapeuno VARCHAR(50) NOT NULL,
    perapedos VARCHAR(50),
    perapecas VARCHAR(50),
    perfecnac DATE NOT NULL,
    perdircli VARCHAR(500),
    pergenero SMALLINT NOT NULL,
    permarbaj SMALLINT NOT NULL DEFAULT 0,
    perfecreg TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    perfecact TIMESTAMPTZ,

    CONSTRAINT pk_sgper PRIMARY KEY (percodcli),
    CONSTRAINT ck_sgper_marbaj CHECK (permarbaj IN (0, 9))
);

-- =============================================
-- TABLA DE CONCEPTOS
-- =============================================

CREATE TABLE IF NOT EXISTS public.sgcon (
    conprefij SMALLINT NOT NULL,
    concorrel SMALLINT NOT NULL,
    convalnum SMALLINT NOT NULL,
    condescri VARCHAR(50) NOT NULL,
    conmarbaj SMALLINT NOT NULL DEFAULT 0,
    confecreg TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    confecact TIMESTAMPTZ,

    CONSTRAINT pk_sgcon PRIMARY KEY (conprefij, concorrel),
    CONSTRAINT ck_sgcon_prefij CHECK (conprefij BETWEEN 1 AND 999),
    CONSTRAINT ck_sgcon_correl CHECK (concorrel BETWEEN 0 AND 999),
    CONSTRAINT ck_sgcon_valnum CHECK (convalnum BETWEEN 0 AND 999),
    CONSTRAINT ck_sgcon_marbaj CHECK (conmarbaj IN (0, 9))
);

-- =============================================
-- TABLA DE TRANSACCIONES
-- =============================================

CREATE TABLE IF NOT EXISTS public.sgtrn (
    trnidtran BIGINT GENERATED ALWAYS AS IDENTITY,
    trncodcli BIGINT NOT NULL,
    trnmonval NUMERIC(14, 5) NOT NULL,
    trnmoneda SMALLINT NOT NULL,
    trntiptra SMALLINT NOT NULL,
    trndescri VARCHAR(100) NOT NULL,
    trnorigen VARCHAR(100) NOT NULL,
    trnmarbaj SMALLINT NOT NULL DEFAULT 0,
    trnfecing DATE NOT NULL,
    trnfecreg TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    trnfecact TIMESTAMPTZ,

    CONSTRAINT pk_sgtrn PRIMARY KEY (trnidtran),
    CONSTRAINT ck_sgtrn_codcli CHECK (trncodcli > 0),
    CONSTRAINT ck_sgtrn_monval CHECK (trnmonval > 0),
    CONSTRAINT ck_sgtrn_moneda CHECK (trnmoneda IN (1, 2)),
    CONSTRAINT ck_sgtrn_tiptra CHECK (trntiptra IN (1, 2)),
    CONSTRAINT ck_sgtrn_marbaj CHECK (trnmarbaj IN (0, 9))
);

-- =============================================
-- TABLA DE TIPOS DE CAMBIO
-- =============================================

CREATE TABLE IF NOT EXISTS public.sgtca (
    tcaidtipo BIGINT GENERATED ALWAYS AS IDENTITY,
    tcamonori SMALLINT NOT NULL,
    tcamondes SMALLINT NOT NULL,
    tcavalcam NUMERIC(14, 5) NOT NULL,
    tcafeccam DATE NOT NULL,
    tcamarbaj SMALLINT NOT NULL DEFAULT 0,
    tcafecreg TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    tcafecact TIMESTAMPTZ,

    CONSTRAINT pk_sgtca PRIMARY KEY (tcaidtipo),
    CONSTRAINT ck_sgtca_monori CHECK (tcamonori IN (1, 2)),
    CONSTRAINT ck_sgtca_mondes CHECK (tcamondes IN (1, 2)),
    CONSTRAINT ck_sgtca_monedas CHECK (tcamonori <> tcamondes),
    CONSTRAINT ck_sgtca_valcam CHECK (tcavalcam > 0),
    CONSTRAINT ck_sgtca_marbaj CHECK (tcamarbaj IN (0, 9))
);

COMMIT;