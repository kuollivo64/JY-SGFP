BEGIN;

-- =============================================
-- PERSONAS FICTICIAS
-- =============================================

INSERT INTO public.sgper (pernombre,perapeuno,perapedos,perfecnac,perdircli,pergenero)
VALUES
    ('Juan Carlos','Perez','Lopez','1995-05-15','Dirección de prueba 1',1),
    ('Maria Fernanda','Flores','Mamani','1998-08-20','Dirección de prueba 2',2);
-- =============================================
-- TRANSACCIONES DE PRUEBA
-- =============================================

INSERT INTO public.sgtrn (trncodcli,trnmonval,trnmoneda,trntiptra,trndescri,trnorigen,trnfecing)
VALUES
    (1, 6500.50, 1, 1, 'Sueldo mensual', 'Sueldo', '2026-12-01'),
    (1, 100.00, 2, 1, 'Trabajo freelance', 'Freelance', '2026-12-02'),
    (1, 500.00, 1, 1, 'Ingreso adicional', 'Otros', '2026-12-03'),
    (1, 350.00, 1, 2, 'Compra de alimentos', 'Alimentación', '2026-12-03'),
    (1, 50.00, 2, 2, 'Suscripción digital', 'Servicios', '2026-12-03'),
    (2, 4500.00, 1, 1, 'Sueldo mensual', 'Sueldo', '2026-12-01'),
    (2, 200.00, 2, 1, 'Consultoría', 'Freelance', '2026-12-02'),
    (2, 250.00, 1, 2, 'Transporte', 'Transporte', '2026-12-03');

COMMIT;