# FinTrack — Finanzas personales (React + TypeScript + .NET 10)

[![CI](https://github.com/JimAcosta123/fintrack/actions/workflows/ci.yml/badge.svg)](https://github.com/JimAcosta123/fintrack/actions)

Aplicacion full stack para registrar ingresos y gastos, organizarlos por categorias y ver un resumen mensual con graficos. **Frontend en React 19 + TypeScript** (Vite, Recharts) y **backend en ASP.NET Core 10 (LTS)** con Entity Framework Core, migraciones y pruebas de integracion.

## Funcionalidades

- Registro e inicio de sesion con JWT; cada usuario nuevo recibe categorias predeterminadas.
- Movimientos (ingresos/gastos) con categoria, fecha y descripcion; listado **paginado** con filtros por mes, tipo, categoria y **busqueda por texto**; edicion y eliminacion con confirmacion.
- **Presupuestos mensuales por categoria** con alertas: barra de progreso, aviso desde el 80% y al superar el limite; la tarjeta del resumen muestra solo los que necesitan atencion.
- **Exportar a CSV y Excel (.xlsx)** desde Movimientos: respeta los filtros activos (mes, tipo, categoria y busqueda) y exporta todos los resultados, no solo la pagina visible. Columnas: fecha, tipo, categoria, descripcion y monto.
- **Gestion de categorias**: crear, renombrar y eliminar (solo si no tienen movimientos). Los nombres no distinguen mayusculas.
- **Resumen mensual**: totales, balance, gasto por categoria (grafico de dona) y tendencia de los ultimos 6 meses (barras).
- Aislamiento estricto de datos: un usuario nunca ve ni puede usar categorias o movimientos de otro.
- Errores uniformes `{ status, message, errors? }` en toda la API (tambien los de validacion), Swagger con JWT.
- Tema claro/oscuro automatico, diseno responsive y accesible (foco visible, dialogos con teclado).

## Stack tecnico

| Capa      | Tecnologias |
|-----------|-------------|
| Frontend  | React 19, TypeScript 5.9, Vite 8, React Router 7, Axios, Recharts 3, ESLint 10 |
| Backend   | C# / ASP.NET Core 10, EF Core 10 (SQLite, migraciones), JWT Bearer, BCrypt, rate limiting, health checks, Swashbuckle, DocumentFormat.OpenXml (Excel, MIT) |
| Pruebas   | xUnit + WebApplicationFactory + SQLite en memoria (73 pruebas), Vitest + Testing Library (31 pruebas) |
| DevOps    | GitHub Actions (backend, frontend, imagenes Docker), Dependabot, Dockerfiles sin root, docker-compose con healthchecks |

## Estructura

```
backend/
├── FinTrack.Api/
│   ├── Common/        # JwtOptions, ApiError, middleware de errores, registro de servicios (auth, rate limit, swagger)
│   ├── Controllers/   # Auth, Budgets, Categories, Transactions, Summary
│   ├── Data/          # AppDbContext (indices, collation NOCASE, reglas de borrado)
│   ├── DTOs/          # records de request/response con validacion
│   ├── Migrations/    # migraciones EF Core
│   ├── Models/        # User, Category, Transaction, Budget
│   └── Services/      # Auth, Budget, Category, Transaction, Summary, Token
└── FinTrack.Tests/    # Auth, Budgets, Categories, Transactions, Infrastructure (health, 401, 429)
frontend/
└── src/
    ├── api/           # cliente axios tipado + interceptores JWT (+ tests)
    ├── components/    # Layout, SummaryCards, Charts, BudgetBar, BudgetAlerts, TransactionForm, ...
    ├── context/       # AuthContext
    ├── hooks/         # useFetch (carga con cancelacion), useDebouncedValue
    ├── pages/         # Login, Register, Dashboard, Transactions, Budgets, Categories (bajo demanda)
    └── utils/         # formato de moneda/fechas (+ tests)
```

## Como correrlo en local

### Requisitos
- .NET SDK 10.0
- Node.js 22+ (recomendado 24 LTS)

### 1. Backend (puerto 5100)
```bash
cd backend/FinTrack.Api
dotnet run
```
Al arrancar aplica las migraciones y crea `fintrack.db` (SQLite). Swagger: http://localhost:5100/swagger

### 2. Frontend (puerto 5173)
```bash
cd frontend
npm install
npm run dev
```
Abre http://localhost:5173, crea una cuenta y empieza a registrar movimientos. Vite redirige `/api` al backend, no hace falta configurar nada mas.

### Con Docker
```bash
cp .env.example .env          # y pon una clave larga en JWT_KEY (openssl rand -base64 48)
docker compose up --build     # web en http://localhost:8080, Swagger en http://localhost:5100/swagger
```

### Pruebas y calidad
```bash
dotnet test FinTrack.sln                          # backend
cd frontend && npm run lint && npm test           # frontend
```

## Configuracion

| Variable | Descripcion | Por defecto |
|----------|-------------|-------------|
| `Jwt__Key` | Clave HMAC del JWT (**obligatoria fuera de Development**, minimo 32 caracteres). La API no arranca si falta. | solo en `appsettings.Development.json` |
| `Jwt__ExpiresInMinutes` | Duracion del token | 1440 |
| `ConnectionStrings__DefaultConnection` | Cadena de conexion SQLite | `Data Source=fintrack.db` |
| `RateLimiting__AuthPermitsPerMinute` | Intentos de login/registro por IP y minuto | 10 |
| `Cors__Origins__0..n` | Origenes permitidos | localhost:5173 / 4173 |
| `ReverseProxy__Enabled` | Confia en `X-Forwarded-For` (detras de nginx) | false |
| `Swagger__Enabled` | Muestra Swagger fuera de Development | false |

## Endpoints

| Metodo | Ruta | Descripcion |
|--------|------|-------------|
| POST | /api/auth/register | Crea cuenta (+ categorias por defecto). Limitado por IP |
| POST | /api/auth/login | Devuelve JWT. Limitado por IP (429 al exceder) |
| GET/POST | /api/categories | Lista (con cantidad de movimientos) / crea categorias |
| PUT/DELETE | /api/categories/{id} | Edita / elimina (409 si tiene movimientos) |
| GET | /api/transactions?month=yyyy-MM&type=&categoryId=&search=&page=&pageSize= | Lista paginada (maximo 100 por pagina) |
| GET | /api/transactions/export?format=csv\|xlsx&month=&type=&categoryId=&search= | Descarga todos los movimientos filtrados (maximo 50.000) |
| POST | /api/transactions | Crea movimiento |
| PUT/DELETE | /api/transactions/{id} | Edita / elimina |
| GET | /api/summary?month=yyyy-MM | Totales, balance, por categoria y ultimos 6 meses |
| GET | /api/budgets?month=yyyy-MM | Presupuestos con gastado, restante, % y estado (Ok / Warning desde 80% / Exceeded) |
| PUT/DELETE | /api/budgets/{categoryId} | Define o cambia / quita el limite mensual de una categoria de gasto |
| GET | /api/health | Estado de la API y de la base de datos |

## Decisiones de diseno

- **Migraciones EF Core** en lugar de `EnsureCreated`, para versionar el esquema; el CI falla si el modelo cambia sin su migracion.
- **Configuracion tipada y validada al arrancar** (`JwtOptions` + `ValidateOnStart`): un despliegue mal configurado falla de inmediato, no en el primer login.
- **Seguridad**: BCrypt, rate limiting en autenticacion, tiempo de login constante (no revela que emails existen), clave JWT fuera del repositorio, contenedores sin root, cabeceras de seguridad en nginx (CSP, X-Frame-Options, nosniff).
- **Unicidad a nivel de base de datos**: indices unicos + manejo de la carrera entre peticiones simultaneas (devuelve 409, nunca 500). Los nombres de categoria usan collation `NOCASE`.
- **Calidad**: warnings como errores, analizadores .NET (`latest-recommended`), auditoria de paquetes vulnerables en cada build, ESLint con las reglas de hooks de React 19, Dependabot.
- Las pruebas levantan la API completa con `WebApplicationFactory` sobre SQLite en memoria: prueban rutas, autenticacion, validacion, rate limiting y consultas reales, no mocks.
- El frontend separa el cliente HTTP tipado (`api/client.ts`) de los componentes; `useFetch` cancela peticiones obsoletas (sin condiciones de carrera al cambiar filtros rapido) y las paginas privadas se cargan bajo demanda (Recharts no se descarga en el login).
- **Presupuestos** como limite mensual recurrente por categoria (relacion 1 a 1, se borra en cascada con la categoria); el calculo de estado es una funcion pura con pruebas de borde (79.9%, 80%, 100%, 100.01%).
- **Exportacion segura**: la consulta es la misma del listado y siempre filtra por el usuario del token. El CSV usa **punto y coma** como separador (el separador de listas de Windows en es-PE, que es el que Excel usa al abrirlo con doble clic), montos con punto decimal y sin separador de miles (Excel los reconoce como numeros) y comillas solo en los textos con punto y coma, comillas o saltos de linea. Lleva BOM UTF-8 para que las tildes y la ñ se vean bien; no se usa la linea `sep=;` porque hace que Excel ignore el BOM. Ademas neutraliza la inyeccion de formulas anteponiendo un apostrofo a los textos que empiezan con =, +, -, @ o tabulador. En el .xlsx los textos se guardan como cadenas (nunca formulas), las fechas como fechas y los montos como numeros. Excel se genera con [DocumentFormat.OpenXml](https://github.com/dotnet/Open-XML-SDK) (MIT, Microsoft), sin dependencias de licencia comercial.
- Los montos se formatean con `Intl.NumberFormat` (soles peruanos) y las fechas usan la hora local (no UTC), desde utilidades probadas.

## Posibles mejoras

- Movimientos recurrentes.
- PostgreSQL como opcion de base de datos para despliegues con varios usuarios concurrentes.
- Refresh tokens en cookie httpOnly (hoy el JWT vive en localStorage).

---
Proyecto de portafolio de Jim Kleber Acosta Acosta, Desarrollador de Software (SENATI).
