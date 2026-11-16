# FinTrack — Finanzas personales (React + TypeScript + .NET 8)

[![CI](https://github.com/JimAcosta123/fintrack/actions/workflows/ci.yml/badge.svg)](https://github.com/JimAcosta123/fintrack/actions)

Aplicacion full stack para registrar ingresos y gastos, organizarlos por categorias y ver un resumen mensual con graficos. **Frontend en React + TypeScript** (Vite, Recharts) y **backend en ASP.NET Core 8** con Entity Framework Core, migraciones y pruebas de integracion.

## Funcionalidades

- Registro e inicio de sesion con JWT; cada usuario nuevo recibe categorias predeterminadas.
- Movimientos (ingresos/gastos) con categoria, fecha y descripcion; listado **paginado** con filtros por mes y tipo; edicion y eliminacion con confirmacion.
- Categorias propias por usuario (no se pueden borrar si tienen movimientos).
- **Resumen mensual**: totales, balance, gasto por categoria (grafico de dona) y tendencia de los ultimos 6 meses (barras).
- Aislamiento estricto de datos: un usuario nunca ve ni puede usar categorias o movimientos de otro.
- Errores uniformes `{ status, message }`, validacion con DataAnnotations, Swagger con JWT.
- Tema claro/oscuro automatico, diseno responsive.

## Stack tecnico

| Capa      | Tecnologias |
|-----------|-------------|
| Frontend  | React 18, TypeScript, Vite, React Router, Axios, Recharts, Vitest + Testing Library |
| Backend   | C# / ASP.NET Core 8 Web API, EF Core 8 (SQLite, migraciones), JWT Bearer, BCrypt, Swashbuckle |
| Pruebas   | xUnit + WebApplicationFactory + SQLite en memoria (11 pruebas de integracion), Vitest (5 pruebas) |
| DevOps    | GitHub Actions (jobs backend y frontend), Dockerfiles, docker-compose |

## Estructura

```
backend/
├── FinTrack.Api/
│   ├── Common/        # ApiException, middleware de errores, extension de claims
│   ├── Controllers/   # Auth, Categories, Transactions, Summary
│   ├── Data/          # AppDbContext (indices, relaciones, reglas de borrado)
│   ├── DTOs/          # records de request/response
│   ├── Migrations/    # migraciones EF Core
│   ├── Models/        # User, Category, Transaction
│   └── Services/      # Auth, Category, Transaction, Summary, Token
└── FinTrack.Tests/    # factory de pruebas + AuthTests + TransactionsTests
frontend/
└── src/
    ├── api/           # cliente axios tipado + interceptores JWT
    ├── components/    # Layout, SummaryCards, Charts, TransactionForm, TransactionTable, ...
    ├── context/       # AuthContext
    ├── pages/         # Login, Register, Dashboard, Transactions
    └── utils/         # formato de moneda/fechas (+ tests)
```

## Como correrlo en local

### Requisitos
- .NET SDK 8.0
- Node.js 20+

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
docker compose up --build     # web en http://localhost:8080, API en :5100
```

### Pruebas
```bash
dotnet test FinTrack.sln                 # backend
cd frontend && npm test                  # frontend
```

## Endpoints

| Metodo | Ruta | Descripcion |
|--------|------|-------------|
| POST | /api/auth/register | Crea cuenta (+ categorias por defecto) |
| POST | /api/auth/login | Devuelve JWT |
| GET/POST | /api/categories | Lista / crea categorias |
| PUT/DELETE | /api/categories/{id} | Edita / elimina (409 si tiene movimientos) |
| GET | /api/transactions?month=yyyy-MM&type=&categoryId=&page=&pageSize= | Lista paginada |
| POST | /api/transactions | Crea movimiento |
| PUT/DELETE | /api/transactions/{id} | Edita / elimina |
| GET | /api/summary?month=yyyy-MM | Totales, balance, por categoria y ultimos 6 meses |

## Decisiones de diseno

- **Migraciones EF Core** (`dotnet ef migrations add`) en lugar de `EnsureCreated`, para versionar el esquema.
- Las pruebas levantan la API completa con `WebApplicationFactory` sobre SQLite en memoria: prueban rutas, autenticacion, validacion y consultas reales, no mocks.
- El frontend separa el cliente HTTP tipado (`api/client.ts`) de los componentes; `AuthContext` persiste la sesion y el interceptor cierra sesion ante un 401.
- Los montos se formatean con `Intl.NumberFormat` (soles peruanos) desde una sola utilidad probada.

## Posibles mejoras

- Presupuestos mensuales por categoria con alertas.
- Exportar movimientos a CSV/Excel.
- Movimientos recurrentes.

---
Proyecto de portafolio de Jim Kleber Acosta Acosta, Desarrollador de Software (SENATI).
