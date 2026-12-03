BEGIN;

-- Índice por código de persona.
CREATE INDEX IF NOT EXISTS ix_sgtrn_cli
    ON public.sgtrn (trncodcli);

-- Índice por fecha de ingreso.
CREATE INDEX IF NOT EXISTS ix_sgtrn_fec
    ON public.sgtrn (trnfecing);

-- Índice por moneda.
CREATE INDEX IF NOT EXISTS ix_sgtrn_mon
    ON public.sgtrn (trnmoneda);

-- Una cotización por par de monedas y fecha.
CREATE UNIQUE INDEX IF NOT EXISTS uq_sgtca_mon_fec
    ON public.sgtca (
        tcamonori,
        tcamondes,
        tcafeccam
    );

COMMIT;