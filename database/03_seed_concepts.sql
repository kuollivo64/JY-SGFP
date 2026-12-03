BEGIN;

INSERT INTO sgcon (conprefij,concorrel,convalnum,condescri)
VALUES
  (1,0,0,'Tipos de Monedas'),
  (1,1,1,'BOB'),
  (1,2,2,'USD'),
  (2,0,0,'Tipos de Genero'),
  (2,1,1,'Masculino'),
  (2,2,2,'Femenino'),
  (2,3,3,'Otro'),
  (2,4,4,'Prefiere no indicar'),
  (3,0,0,'Tipo de Transaccion'),
  (3,1,1,'Ingreso'),
  (3,2,2,'Egreso');

COMMIT;