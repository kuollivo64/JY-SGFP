# JY-SGFP — Sistema de Gestión Financiera Personal

API REST para registrar ingresos, consultar transacciones y obtener balances en bolivianos o dólares. Utiliza un proveedor externo de tipo de cambio y un histórico local como contingencia.

**Tecnologías:** .NET 10, C#, ASP.NET Core, Entity Framework Core, LINQ, PostgreSQL 18, Swagger, Docker, xUnit, NSubstitute, Testcontainers y GitHub Actions.

## 1. Levantar el proyecto con Docker

Requisitos: Docker Desktop iniciado y Docker Compose v2. Para ejecutar las pruebas fuera de Docker se necesita también el SDK .NET 10.

Desde la raíz del repositorio, donde se encuentra `docker-compose.yml`, abrir una terminal normal. En Windows se puede utilizar CMD. No se requieren permisos de administrador para los comandos de Docker, .NET o Postman si Docker Desktop ya está instalado y el usuario tiene acceso. Si la instalación de Docker Desktop, WSL o la habilitación de características de Windows solicita elevación, realizar únicamente esa operación como administrador.

Copiar `.env.example` como `.env` desde el explorador de archivos y abrirlo con un editor de texto. Si ya existe `.env`, no sobrescribirlo. Revisar las variables de la plantilla. Ejemplo de configuración local (contraseña de ejemplo, reemplazar antes de usar):

```dotenv
POSTGRES_DB=jy_sgfp
POSTGRES_USER=jy_sgfp_user
POSTGRES_PASSWORD=CAMBIAR_PASSWORD_LOCAL
POSTGRES_PORT=5433
API_PORT=8080
ExchangeRateProvider__BaseUrl=https://hexarate.paikama.co/
ExchangeRateProvider__TimeoutSeconds=5
ExchangeRateProvider__DailyRefreshTime=00:30
ExchangeRateProvider__TimeZoneId=America/La_Paz
OpenTelemetry__Exporter=None
```

Conservar las demás variables requeridas por la plantilla. Docker Compose construye la cadena de conexión interna usando el servicio `postgres` y el puerto 5432. El puerto 5433 es para conexiones desde el equipo local. No subir `.env` a Git.

```bash
docker compose up -d --build
docker compose ps
docker compose logs --tail=50 postgres
docker compose logs --tail=50 api
```

Se espera que PostgreSQL esté saludable y la API en ejecución.

| Recurso | Local | Producción |
|---|---|---|
| API | http://localhost:8080 | https://jy-sgfp.onrender.com |
| Swagger | http://localhost:8080/swagger | https://jy-sgfp.onrender.com/swagger |
| OpenAPI | http://localhost:8080/openapi/v1.json | https://jy-sgfp.onrender.com/openapi/v1.json |

Verificar en el navegador o en Postman con el método GET:

- http://localhost:8080/health/live
- http://localhost:8080/health/ready
- http://localhost:8080/health

El readiness comprueba la conexión a PostgreSQL, no la existencia de todas las tablas. El indicador del proveedor externo puede aparecer como `Degraded` porque su comprobación es provisional.

### Verificar la base de datos dentro de Docker

Entrar a PostgreSQL sin escribir la contraseña ni el usuario en el comando (se utilizan las variables del contenedor):

```bash
docker compose exec postgres psql -U jy_sgfp_user -d jy_sgfp
```

Si se cambiaron `POSTGRES_USER` o `POSTGRES_DB` en `.env`, sustituir los valores del comando por los configurados.

Dentro de `psql`, ejecutar:

```sql
\conninfo
\dt public.*
\d public.sgper
\d public.sgcon
\d public.sgtrn
\d public.sgtca
\di public.*
```

Consultar todas las columnas y sus tipos:

```sql
SELECT table_name, column_name, data_type, is_nullable,
       character_maximum_length, numeric_precision, numeric_scale
FROM information_schema.columns
WHERE table_schema = 'public'
  AND table_name IN ('sgper','sgcon','sgtrn','sgtca')
ORDER BY table_name, ordinal_position;
```

Verificar registros iniciales:

```sql
SELECT 'sgper' AS tabla, COUNT(*) AS registros FROM sgper
UNION ALL SELECT 'sgcon', COUNT(*) FROM sgcon
UNION ALL SELECT 'sgtrn', COUNT(*) FROM sgtrn
UNION ALL SELECT 'sgtca', COUNT(*) FROM sgtca;

SELECT * FROM sgper ORDER BY percodcli;
SELECT * FROM sgcon ORDER BY conprefij, concorrel;
SELECT * FROM sgtrn ORDER BY trnidtran DESC;
SELECT * FROM sgtca ORDER BY tcafeccam DESC;
```

En una base nueva con los cuatro scripts iniciales se esperan 2 personas, 8 conceptos, 8 transacciones y 0 tipos de cambio. Los conteos cambian al utilizar la API. El histórico de tipos de cambio puede permanecer vacío hasta que se ejecute la tarea de respaldo.

### Registrar una persona de prueba

Si no existe una persona activa para probar los endpoints, registrarla directamente en PostgreSQL. El sistema no dispone de un endpoint de registro de personas.

Dentro de `psql`, consultar primero las personas activas:

```sql
SELECT percodcli, pernombre, perapeuno, perapedos
FROM sgper
WHERE permarbaj = 0
ORDER BY percodcli;
```

Si se necesita una nueva persona de prueba:

```sql
INSERT INTO sgper (
    pernombre, perapeuno, perapedos,
    perfecnac, pergenero, permarbaj
)
VALUES (
    'Pedro', 'Lopez', 'Garcia',
    '1995-05-15', 1, 0
)
RETURNING percodcli;
```

El identificador se genera automáticamente. Usar el valor devuelto como `personId` en los endpoints. El código de género 1 corresponde a Masculino y la marca 0 indica una persona activa.

Por ejemplo, si el identificador devuelto es 3, enviar desde Postman `POST http://localhost:8080/api/v1/incomes` con el cuerpo JSON:

```json
{
    "personId": 3,
    "amount": 6500.00,
    "description": "Sueldo mensual",
    "receivedDate": "2026-12-02",
    "origin": "Sueldo",
    "currency": 1
}
```

Verificar el ingreso en `psql`:

```sql
SELECT * FROM sgtrn
WHERE trncodcli = 3
ORDER BY trnidtran DESC;
```

Reemplazar 3 en ambos ejemplos por el identificador real. Ejecutar estos ejemplos únicamente con datos de prueba en la base local.

Consultar ingresos activos con su persona y moneda:

```sql
SELECT t.trnidtran, p.pernombre, t.trnmonval,
       c.condescri AS moneda, t.trnfecing
FROM sgtrn t
JOIN sgper p ON p.percodcli = t.trncodcli
LEFT JOIN sgcon c ON c.conprefij = 1 AND c.concorrel = t.trnmoneda
WHERE t.trnmarbaj = 0 AND t.trntiptra = 1
ORDER BY t.trnfecing DESC, t.trnidtran DESC;
```

Consultar índices y confirmar ausencia de claves foráneas físicas:

```sql
SELECT tablename, indexname, indexdef
FROM pg_indexes WHERE schemaname = 'public'
ORDER BY tablename, indexname;

SELECT table_name, constraint_name
FROM information_schema.table_constraints
WHERE table_schema = 'public' AND constraint_type = 'FOREIGN KEY';
```

Salir con `\q`.

### Reiniciar o detener

```bash
docker compose up -d --build api
docker compose restart api
docker compose down
```

Usar el primer comando cuando cambie el código. `down` conserva el volumen. No usar `down -v` salvo que se quiera borrar toda la base local. Los scripts de inicialización se ejecutan únicamente al crear un volumen de datos vacío; los cambios posteriores de esquema se aplican mediante SQL manual.

## 2. Endpoints

Los ejemplos utilizan Docker local. Para producción, reemplazar la URL base por `https://jy-sgfp.onrender.com`. La colección Postman original utiliza producción; cambiar su URL antes de probar localmente.

| CU | Método | Ruta | Resultado |
|---|---|---|---|
| CU1 | POST | `/api/v1/incomes` | Registrar ingreso (201). |
| CU2 | GET | `/api/v1/transactions?personId=1` | Historial de ingresos (200). |
| CU3 | GET | `/api/v1/transactions/1` | Detalle de transacción (200). |
| CU4 | GET | `/api/v1/exchange-rates/latest` | Tipo de cambio USD a BOB (200). |
| CU5 | GET | `/api/v1/reports/balance?personId=1&startDate=2025-12-01&endDate=2026-12-31&currency=1` | Balance de ingresos (200). |

Importar `JY-SGFP.postman_collection.json` en Postman mediante **Import**, o crear las solicitudes copiando los siguientes ejemplos. Seleccionar el método HTTP indicado, pegar la URL y presionar **Send**. Para los GET no se necesita Body.

### CU1 — Registrar ingreso

**POST**

```text
http://localhost:8080/api/v1/incomes
```

En Postman seleccionar **Body → raw → JSON** (`Content-Type: application/json`) y pegar:

```json
{
    "personId": 1,
    "amount": 6500.0,
    "description": "Sueldo mensual de diciembre",
    "receivedDate": "2026-12-02",
    "origin": "Sueldo",
    "currency": 1
}
```

Moneda: 1 = BOB, 2 = USD. La persona debe existir y estar activa. El importe debe ser positivo, con hasta cinco decimales. Cada solicitud válida registra un nuevo ingreso. Resultado esperado: HTTP 201.

### CU2 — Historial de ingresos

**GET**

```text
http://localhost:8080/api/v1/transactions?personId=1
```

Devuelve el historial completo de ingresos activos de la persona; `transactionType` permite seleccionar el tipo (1 por defecto, 2 egreso).

### CU3 — Detalle de transacción

**GET**

```text
http://localhost:8080/api/v1/transactions/1
```

Reemplazar el último `1` por el identificador de la transacción. Devuelve el detalle de una transacción activa por ID.

### CU4 — Tipo de cambio

**GET**

```text
http://localhost:8080/api/v1/exchange-rates/latest
```

Consulta HexaRate; ante un fallo utiliza el respaldo disponible del día UTC actual. Si no existe respaldo, devuelve 503. La consulta exitosa al proveedor no implica guardar un registro histórico.

Para consultar directamente el proveedor externo desde Postman (GET):

```text
https://hexarate.paikama.co/api/rates/USD/BOB/latest
```

### CU5 — Balance de ingresos

**GET**

```text
http://localhost:8080/api/v1/reports/balance?personId=1&startDate=2025-12-01&endDate=2026-12-31&currency=1
```

En **Params** se pueden modificar `personId`, `startDate`, `endDate` y `currency`. Suma ingresos activos del periodo inclusivo y los convierte a la moneda solicitada usando el tipo de cambio actual cuando hace falta. USD a BOB multiplica; BOB a USD divide. No es un balance de ingresos menos egresos.

Las respuestas exitosas incluyen `success`, `status`, `code`, `message`, `data` y `metadata`. Los errores utilizan ProblemDetails con código y datos de trazabilidad. Swagger permite consultar los contratos completos. La API de demostración no incorpora autenticación: utilizar solamente datos ficticios.

## 3. Arquitectura

Se utiliza Clean Architecture para separar las reglas de negocio, la API y el acceso a datos. Esto permite modificar cada responsabilidad sin mezclar SQL o HTTP con la lógica de negocio.

```mermaid
flowchart TD
    API[API] --> APP[Application]
    API --> INF[Infrastructure]
    INF --> APP
    APP --> DOM[Domain]
```

Las flechas representan referencias entre proyectos, no el orden de ejecución. API configura la inyección de dependencias; Infrastructure implementa los contratos definidos por Application.

| Proyecto dentro de `src/` | Responsabilidad |
|---|---|
| `JY-SGFP.Api` | Controllers, contratos HTTP, configuración, Swagger, errores y health checks. |
| `JY-SGFP.Application` | Servicios de negocio, DTOs e interfaces de acceso a datos y servicios externos. |
| `JY-SGFP.Domain` | Entidades, constantes y reglas del dominio. No depende de otros proyectos. |
| `JY-SGFP.Infrastructure` | Repositorios EF Core, configuración de persistencia, proveedor HexaRate y tarea de respaldo. |

## 4. Guía para modificar un endpoint

Los nombres de clases permiten localizar los archivos con la búsqueda de Visual Studio (`Ctrl+T`). Las rutas de Controllers y Services se muestran desde la raíz; para repositorios y entidades se indica el proyecto y la clase, evitando asumir subcarpetas no verificadas.

### Mapa de componentes

| CU | Controller (API) | Servicio (Application) | Acceso a datos / integración (Infrastructure) |
|---|---|---|---|
| CU1 | IncomesController | IncomeService.CreateAsync | PersonRepository, ConceptRepository, TransactionRepository.SaveAsync |
| CU2 | TransactionsController | TransactionService.GetHistoryAsync | PersonRepository, ConceptRepository, TransactionRepository.GetTransactionsAsync |
| CU3 | TransactionsController | TransactionService.GetByIdAsync | TransactionRepository.GetByIdAsync |
| CU4 | ExchangeRatesController | ExchangeRateService.GetCurrentRateAsync | ExchangeRateProviderAdapter.GetRateAsync, ExchangeRateRepository.GetByDateAsync |
| CU5 | ReportsController | BalanceReportService.GetBalanceAsync | PersonRepository, ConceptRepository, TransactionRepository.GetIncomeTotalsAsync; ExchangeRateService si requiere conversión |

### CU1 — Registrar ingreso

- `src/JY-SGFP.Api/Controllers/IncomesController.cs`: recibe el JSON y devuelve el resultado HTTP.
- `src/JY-SGFP.Application/Services/IncomeService.cs`: valida persona, moneda e importe; construye `Transaction` (Domain).
- Application: `IPersonRepository`, `IConceptRepository`, `ITransactionRepository` definen el acceso a datos.
- Infrastructure: sus repositorios consultan `sgper` y `sgcon` y guardan el ingreso en `sgtrn`.

### CU2 — Historial

- `src/JY-SGFP.Api/Controllers/TransactionsController.cs`: recibe `personId` y el tipo de transacción.
- `src/JY-SGFP.Application/Services/TransactionService.cs`: método `GetHistoryAsync`, valida persona y tipo.
- Infrastructure: `TransactionRepository.GetTransactionsAsync` filtra y ordena los registros de `sgtrn`, y consulta las descripciones de `sgcon` mediante joins explícitos.

### CU3 — Detalle

- Mismo `TransactionsController.cs` y `TransactionService.cs` del CU2.
- `TransactionService.GetByIdAsync` valida el identificador.
- `TransactionRepository.GetByIdAsync` busca una transacción activa y sus descripciones. Si no existe, el servicio devuelve un error de negocio de recurso no encontrado.

### CU4 — Tipo de cambio

- `src/JY-SGFP.Api/Controllers/ExchangeRatesController.cs`: expone la consulta.
- `src/JY-SGFP.Application/Services/ExchangeRateService.cs`: consulta el proveedor y aplica contingencia.
- `src/JY-SGFP.Application/Ports/IExchangeRateProvider.cs`: contrato del proveedor externo.
- `src/JY-SGFP.Infrastructure/ExchangeRates/ExchangeRateProviderAdapter.cs`: realiza la petición HTTP y valida la respuesta de HexaRate.
- Infrastructure: `ExchangeRateRepository` consulta `sgtca` si falla el proveedor. `ExchangeRateBackgroundService` ejecuta el respaldo diario mediante `ExchangeRateService.RefreshAsync`.

### CU5 — Balance

- `src/JY-SGFP.Api/Controllers/ReportsController.cs`: recibe persona, fechas y moneda.
- `src/JY-SGFP.Application/Services/BalanceReportService.cs`: valida parámetros, solicita totales y calcula la conversión.
- Infrastructure: `TransactionRepository.GetIncomeTotalsAsync` agrupa los ingresos por moneda mediante LINQ/EF Core.
- Application: `ExchangeRateService` obtiene el tipo de cambio cuando se necesita convertir un importe.

### ¿Dónde realizar un cambio?

| Necesidad | Ubicación |
|---|---|
| Cambiar ruta, parámetros o código HTTP | API: Controller correspondiente y contratos HTTP. |
| Cambiar datos de entrada o salida | DTO correspondiente (`CreateIncomeRequest`, `IncomeDto`, `TransactionHistoryDto`, `ExchangeRateDto`, `BalanceReportDto`). |
| Cambiar validaciones o cálculos | Application: Service correspondiente. |
| Cambiar reglas de una entidad | Domain: `Transaction`, `ExchangeRate`, etc. |
| Cambiar filtros, joins o consultas SQL | Infrastructure: Repository correspondiente. |
| Cambiar mapeo de tablas o columnas | Infrastructure: DbContext y configuraciones EF Core. |
| Cambiar proveedor de tipo de cambio | Infrastructure: `ExchangeRateProviderAdapter` y sus opciones. |
| Cambiar inyección de dependencias | API: `Program.cs`; Infrastructure: `DependencyInjection.cs`. |
| Cambiar formato de errores | API: `GlobalExceptionHandler`, `ValidationProblemDetailsFactory`, contratos y fábricas de respuesta. |

## 5. Base de datos

PostgreSQL utiliza cuatro tablas. Los nombres físicos tienen cinco caracteres y los campos nueve. Las relaciones se manejan mediante códigos y joins explícitos, sin claves foráneas físicas ni propiedades de navegación EF Core. `sgtca` es un histórico independiente y no participa en relaciones con las demás tablas.

```mermaid
flowchart LR
    P[sgper - Personas] ---|Código de persona| T[sgtrn - Transacciones]
    C[sgcon - Conceptos] ---|Género| P
    C ---|Moneda y tipo| T
    H[sgtca - Histórico independiente]
```

### sgper — Personas

| Campo | Tipo | Descripción |
|---|---|---|
| percodcli | BIGINT | PK, identidad automática. |
| pernombre | VARCHAR(100) | Nombres. |
| perapeuno | VARCHAR(50) | Primer apellido. |
| perapedos | VARCHAR(50) | Segundo apellido, opcional. |
| perapecas | VARCHAR(50) | Apellido de casada, opcional. |
| perfecnac | DATE | Fecha de nacimiento. |
| perdircli | VARCHAR(500) | Dirección, opcional. |
| pergenero | SMALLINT | Código de género. |
| permarbaj | SMALLINT | Marca de baja: 0 activo, 9 baja. |
| perfecreg | TIMESTAMPTZ | Fecha de registro. |
| perfecact | TIMESTAMPTZ | Fecha de actualización, opcional. |

### sgcon — Conceptos

| Campo | Tipo | Descripción |
|---|---|---|
| conprefij | SMALLINT | Prefijo del catálogo, parte de PK. |
| concorrel | SMALLINT | Correlativo, parte de PK. |
| convalnum | SMALLINT | Valor numérico. |
| condescri | VARCHAR(50) | Descripción. |
| conmarbaj | SMALLINT | Marca de baja: 0 activo, 9 baja. |
| confecreg | TIMESTAMPTZ | Fecha de registro. |
| confecact | TIMESTAMPTZ | Fecha de actualización, opcional. |

| Prefijo | Catálogo | Valores iniciales |
|---|---|---|
| 1 | Moneda | 1 Bolivianos, 2 Dólares |
| 2 | Género | 1 Masculino, 2 Femenino, 3 Otro, 4 Prefiere no indicar |
| 3 | Tipo de transacción | 1 Ingreso, 2 Egreso |

### sgtrn — Transacciones

| Campo | Tipo | Descripción |
|---|---|---|
| trnidtran | BIGINT | PK, identidad automática. |
| trncodcli | BIGINT | Código de persona. |
| trnmonval | NUMERIC(14,5) | Importe positivo. |
| trnmoneda | SMALLINT | Moneda: 1 BOB, 2 USD. |
| trntiptra | SMALLINT | Tipo: 1 ingreso, 2 egreso. |
| trndescri | VARCHAR(100) | Descripción. |
| trnorigen | VARCHAR(100) | Origen. |
| trnmarbaj | SMALLINT | Marca de baja: 0 activo, 9 baja. |
| trnfecing | DATE | Fecha de ingreso. |
| trnfecreg | TIMESTAMPTZ | Fecha de registro. |
| trnfecact | TIMESTAMPTZ | Fecha de actualización, opcional. |

### sgtca — Histórico de tipos de cambio

| Campo | Tipo | Descripción |
|---|---|---|
| tcaidtipo | BIGINT | PK, identidad automática. |
| tcamonori | SMALLINT | Código de moneda de origen. |
| tcamondes | SMALLINT | Código de moneda de destino. |
| tcavalcam | NUMERIC(14,5) | Valor positivo del tipo de cambio. |
| tcafeccam | DATE | Fecha del tipo de cambio. |
| tcamarbaj | SMALLINT | Marca de baja: 0 activo, 9 baja. |
| tcafecreg | TIMESTAMPTZ | Fecha de registro. |
| tcafecact | TIMESTAMPTZ | Fecha de actualización, opcional. |

Los códigos de moneda del histórico son valores propios del registro, no relaciones con otras tablas. Existe un índice único por moneda origen, moneda destino y fecha para evitar duplicados.

### Scripts SQL

| Archivo en `database/` | Función |
|---|---|
| `01_create_tables.sql` | Crear las cuatro tablas. |
| `02_create_indexes.sql` | Crear índices de consulta y unicidad. |
| `03_seed_concepts.sql` | Cargar los catálogos iniciales. |
| `04_seed_test_data.sql` | Cargar personas y transacciones ficticias. |

No se utilizan migraciones EF Core. Docker inicializa la base mediante estos scripts cuando el volumen está vacío.

## 6. Pruebas y reportes

Con Docker Desktop iniciado y SDK .NET 10 instalado, ejecutar desde la raíz:

```bash
dotnet test JY-SGFP.slnx -c Release
```

| Proyecto | Pruebas |
|---|---:|
| `tests/JY-SGFP.UnitTests` | 20 |
| `tests/JY-SGFP.IntegrationTests` | 24 |
| Total | 44 |

Las pruebas de integración utilizan PostgreSQL temporal mediante Testcontainers y un proveedor de tipo de cambio simulado. No necesitan Neon ni HexaRate real. Los tres primeros scripts SQL preparan su base temporal.

Generar TRX y cobertura en un directorio nuevo para evitar mezclar ejecuciones:

```bash
dotnet test JY-SGFP.slnx -c Release --logger "trx;LogFilePrefix=test-results" --collect "XPlat Code Coverage" --results-directory TestResults/Run01
```

Cambiar `Run01` por un nombre nuevo en cada ejecución.

Si ReportGenerator no está instalado:

```bash
dotnet tool install --global dotnet-reportgenerator-globaltool
```

Generar reporte consolidado:

```bash
reportgenerator "-reports:TestResults/Run01/**/coverage.cobertura.xml" "-targetdir:TestResults/Run01/CoverageReport" "-reporttypes:Html;TextSummary" "-assemblyfilters:+JY-SGFP.*;-JY-SGFP.UnitTests;-JY-SGFP.IntegrationTests"
```

Abrir `TestResults/Run01/CoverageReport/index.html` desde el explorador de archivos. Usar el mismo nombre de ejecución en ambos comandos.

Resultado local registrado: 44 pruebas exitosas, cobertura de líneas 79.7% y de ramas 54.3%. Estos porcentajes corresponden a la ejecución local documentada y pueden variar en otras ejecuciones.

## 7. CI/CD y despliegue

- GitHub Actions: `.github/workflows/ci.yml` restaura, compila, ejecuta pruebas y genera reportes automáticamente.
- Render: aloja la API mediante Docker, con Auto-Deploy configurado como `After CI Checks Pass`.
- Neon: aloja PostgreSQL en producción. Las credenciales se configuran como variables de entorno, no en Git.

```mermaid
flowchart LR
    G[Push a main] --> CI[GitHub Actions: build y tests]
    CI --> R[Render: despliegue si CI exitoso]
    R --> N[(Neon PostgreSQL)]
    CI --> A[Reportes descargables]
```

Para descargar evidencias: abrir la pestaña Actions del repositorio, seleccionar una ejecución y descargar `test-results`. Descomprimir y abrir `CoverageReport/index.html`. También se incluyen los TRX, XML de cobertura y `CoverageReport/Summary.txt`. Retención: 7 días.

- [GitHub Actions](https://github.com/kuollivo64/JY-SGFP/actions) (requiere acceso al repositorio).
- [Swagger de producción](https://jy-sgfp.onrender.com/swagger).

El servicio gratuito puede tardar en responder tras un periodo de inactividad. El respaldo diario depende de que la aplicación esté en ejecución.
