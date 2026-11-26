# ERP Platform

**A multi-tenant ERP platform for distributors**

Built with ASP.NET Core, Dapper, Azure SQL and Angular.

---

## Overview

A cloud-ready ERP platform designed to help distributors manage product catalogues, customers, batch-wise inventory and billing through a shared, tenant-isolated system.

## Architecture

```mermaid
flowchart TB
    ERP["Angular ERP Application"]
    CAT["Angular Customer Catalogue"]

    API["ASP.NET Core Web API<br/>Controllers → Services → Repositories"]
    DB[("Azure SQL Database")]

    ERP -->|"HTTPS / REST"| API
    CAT -->|"HTTPS / REST"| API
    API -->|"Dapper · Parameterised SQL"| DB

    API -.-> BLOB["Azure Blob Storage"]
    API -.-> AI["AI / Speech Services"]
    API -.-> OBS["Key Vault · Monitoring"]
```

Only the Business API connects to the database. Both Angular applications communicate through the API.

## Technology Stack

| Component | Technology |
|---|---|
| Frontend | Angular |
| Backend | ASP.NET Core Web API · .NET 10 |
| Architecture | Controllers → Services → Repositories |
| Data access | Dapper |
| Database | SQL Server / Azure SQL |
| Migrations | DbUp · SQL scripts |
| Cloud platform | Microsoft Azure |

## Core Design Principles

- **Multi-tenancy:** Shared database with tenant-scoped business data.
- **Data isolation:** Tenant context is resolved server-side from the authenticated user.
- **Integrity:** Tenant-aware relationships, foreign keys and SQL constraints.
- **Performance:** Dapper and parameterised SQL.
- **Transactions:** Used for multi-step operations such as inventory and billing updates.
- **Migrations:** Versioned SQL scripts managed through DbUp.

## Database Foundation

| Table | Responsibility |
|---|---|
| `Tenants` | Distributor accounts |
| `Users` | Global user records |
| `TenantUsers` | Tenant membership, role and credit details |
| `Categories` | Tenant product categories |
| `Products` | Product catalogue and supported metrics |
| `Batches` | Batch-level purchase, cost and expiry details |
| `Stocks` | Available quantity by product and batch |

## Project Structure

```text
ErpIntegerationApi/
├── Controllers/
├── Services/
├── Repositories/
├── Models/
├── Infrastructure/
└── Database/
    └── Scripts/

ErpIntegerationApi.DatabaseMigrator/
└── Program.cs
```

## Local Development

**Prerequisites:** Visual Studio 2022, .NET 10 SDK and SQL Server LocalDB or SQL Server.

1. Open the solution in Visual Studio.
2. Restore NuGet packages.
3. Create the local database: `ErpIntegrationDb`.
4. Configure `ConnectionStrings:DefaultConnection` in Development settings.
5. Run the separate DbUp migrator.
6. Start the API project.

Example LocalDB connection string:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Data Source=(localdb)\\ProjectModels;Initial Catalog=ErpIntegrationDb;Integrated Security=True;TrustServerCertificate=True;"
  }
}
```

## Database Migrations

- SQL scripts are stored in `Database/Scripts/`.
- Set migration files to **Embedded Resource**.
- Apply migrations through the separate database migrator.
- Do not edit migrations that have already been applied; create a new numbered script.
- Run migrations as a deployment step, not on every API startup.

---

*Project status: Foundation and database schema are under development. Features are being implemented incrementally.*
