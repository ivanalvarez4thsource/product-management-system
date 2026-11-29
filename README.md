# Product Management System

The Product Management System is a full-stack application for user authentication and managing a product catalog. It provides registration and login, stores JWT-authenticated sessions in the Angular browser, and supports creating, listing, viewing, updating, and deleting products.

The solution demonstrates Clean Architecture, Test-Driven Development, parameterized SQL data access, and separate API boundaries for identity and product operations.

## Technology stack

- **Backend:** C# and ASP.NET Core on .NET 10
- **Architecture:** Clean Architecture with Domain, Application, Infrastructure, and API layers
- **Database:** Microsoft SQL Server 2022
- **Data access:** ADO.NET with `Microsoft.Data.SqlClient`; no ORM
- **Security:** ASP.NET Core JWT bearer authentication and `Microsoft.AspNetCore.Identity.PasswordHasher<T>`
- **Frontend:** Angular 22, TypeScript 6, RxJS 7, standalone components, and reactive forms
- **Frontend tests:** Angular unit-test builder with Vitest
- **Containers:** Docker Compose
- **API documentation:** Swagger/OpenAPI in Development

## Prerequisites

- Git
- .NET SDK 10.0
- Node.js 22.22.3 or newer (a Node.js 24 or 26 release is also suitable)
- npm 11 or compatible with the Angular project
- Docker Desktop or Docker Engine with Docker Compose
- PowerShell 7 or Windows PowerShell 5.1 for the examples below

## Installation from a fresh Git clone

The following steps assume PowerShell from a Windows workstation.

```powershell
git clone <repository-url>
cd product-management-system

Copy-Item .env.example .env
dotnet restore ProductManagement.slnx

cd src/ProductManagement.Web
npm ci
cd ../..
```

Replace `<repository-url>` with the actual Git repository URL. Open `.env` and replace `ReplaceWithStrongLocalPassword` in both `MSSQL_SA_PASSWORD` and `ConnectionStrings__ProductManagement`. Replace `ReplaceWithASecretKeyAtLeast32Characters` with a secret key of at least 32 characters. Keep the password in the connection string identical to `MSSQL_SA_PASSWORD`.

Example `.env`:

```dotenv
MSSQL_SA_PASSWORD=YourStrongLocalPassword!2026
MSSQL_PORT=1433
MSSQL_PID=Developer
ConnectionStrings__ProductManagement=Server=127.0.0.1,1433;Database=ProductManagement;User Id=sa;Password=YourStrongLocalPassword!2026;Encrypt=True;TrustServerCertificate=True
Jwt__Issuer=ProductManagement.Identity
Jwt__Audience=ProductManagement.Client
Jwt__SigningKey=YourLocalSigningKeyAtLeast32Characters
Jwt__ExpirationMinutes=60
```

## Docker and SQL Server initialization

Start SQL Server and run the checked-in database schema initializer:

```powershell
docker compose up -d
```

Wait until the `sqlserver` health check is healthy and `database-init` exits successfully:

```powershell
docker compose ps
docker compose logs database-init
```

The Compose configuration starts SQL Server 2022 on `127.0.0.1:1433`, creates a persistent `sqlserver_data` volume, and mounts `database/schema.sql` as a read-only initializer. The schema creates the `ProductManagement` database plus `Users` and `Products`, including unique and validation constraints.

Stop the containers while retaining database data:

```powershell
docker compose down
```

Remove the containers and persistent SQL Server volume:

```powershell
docker compose down -v
```

## Environment variables and configuration

ASP.NET Core reads environment variables and maps double underscores to configuration separators. The required configuration is:

| Variable | Purpose |
|---|---|
| `ConnectionStrings__ProductManagement` | SQL Server connection string used by both APIs and integration tests |
| `Jwt__Issuer` | JWT issuer; must match in both APIs |
| `Jwt__Audience` | JWT audience; must match in both APIs |
| `Jwt__SigningKey` | Shared symmetric signing key; use a local secret of at least 32 characters |
| `Jwt__ExpirationMinutes` | Positive access-token lifetime in minutes |
| `MSSQL_SA_PASSWORD` | SQL Server `sa` password used by Docker Compose |
| `MSSQL_PORT` | Optional host port; defaults to `1433` |
| `MSSQL_PID` | Optional SQL Server edition; defaults to `Developer` |

The repository's `.env` file is intended for local development and is ignored by Git. The checked-in `appsettings.json` files contain issuer, audience, and expiration defaults, but their signing key is intentionally blank. `ConnectionStrings__ProductManagement` must be supplied to the API processes and must refer to an initialized database.

Load the `.env` values into the current PowerShell session before starting the APIs, tests, or seeder:

```powershell
Get-Content .env | Where-Object { $_ -match '^([^#][^=]*)=(.*)$' } | ForEach-Object {
    $parts = $_ -split '=', 2
    [Environment]::SetEnvironmentVariable($parts[0].Trim(), $parts[1].Trim(), 'Process')
}
```

Do not commit real signing keys or database passwords.

## Demo data

With Docker SQL Server running and the environment variables loaded, initialize demo data from the repository root:

```powershell
dotnet run --project tools/ProductManagement.DemoSeeder/ProductManagement.DemoSeeder.csproj
```

Demo credentials:

- Email: `demo@example.com`
- Password: `DemoUser!2026`

The seeder adds one demo user and ten sample products. It uses `IF NOT EXISTS` checks and does not overwrite existing rows or delete data, so it is safe to run repeatedly. The demo password is stored using the application's password hasher; it is never stored in plaintext.

## Start the applications

Open separate terminals and load `.env` in each API terminal before running the following commands.

### Identity API

```powershell
dotnet run --project src/ProductManagement.Identity.Api/ProductManagement.Identity.Api.csproj --launch-profile http
```

### Products API

```powershell
dotnet run --project src/ProductManagement.Products.Api/ProductManagement.Products.Api.csproj --launch-profile http
```

### Angular frontend

```powershell
cd src/ProductManagement.Web
npm start
```

Alternatively, use `npm run start`.

## Application URLs

- Angular: http://localhost:4200
- Identity API: http://localhost:5102
- Products API: http://localhost:5101
- Identity Swagger UI: http://localhost:5102/swagger
- Products Swagger UI: http://localhost:5101/swagger

Swagger is enabled only in the Development environment. The Angular application sends login and registration requests to the Identity API and authenticated product requests to the Products API.

## Automated tests

Run the complete .NET solution test set:

```powershell
dotnet test ProductManagement.slnx
```

For the Infrastructure integration tests, SQL Server must be running and `ConnectionStrings__ProductManagement` must be available:

```powershell
dotnet test tests/ProductManagement.Infrastructure.IntegrationTests/ProductManagement.Infrastructure.IntegrationTests.csproj
```

Run Angular tests from the frontend directory:

```powershell
cd src/ProductManagement.Web
npm test
```

Latest confirmed automated test results:

| Suite | Passed |
|---|---:|
| Domain | 18 |
| Application | 22 |
| Identity API | 6 |
| Products API | 6 |
| Infrastructure | 4 |
| Angular | 12 |
| **Total** | **68** |

## Documentation

- [System architecture](docs/architecture.md)
- [User stories and acceptance criteria](docs/user-stories.md)
- [Generative AI exercise](docs/generative-ai-exercise.md)
