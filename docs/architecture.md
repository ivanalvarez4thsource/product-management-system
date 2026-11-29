# Technical Architecture

## System overview

The Product Management System is a .NET 10 full-stack application with a separate Identity API, Products API, Angular 22 frontend, and SQL Server 2022 database. The two APIs share Domain and Application abstractions and the Infrastructure implementation, but remain independently startable HTTP services.

```mermaid
flowchart TB
    Browser[Angular 22 Browser Application]

    subgraph APIs[ASP.NET Core APIs]
        Identity[Identity API\n/api/auth]
        Products[Products API\n/api/products]
    end

    subgraph Application[Application Layer]
        AuthService[AuthenticationService]
        ProductService[ProductService]
        DTOs[DTOs and abstractions]
    end

    subgraph Domain[Domain Layer]
        Entities[User and Product entities]
    end

    subgraph Infrastructure[Infrastructure Layer]
        Repositories[ADO.NET repositories]
        Security[JWT and password services]
    end

    SQL[(SQL Server 2022\nUsers and Products)]

    Browser -->|Login and registration| Identity
    Browser -->|JWT bearer product operations| Products
    Identity --> AuthService
    Products --> ProductService
    AuthService --> DTOs
    ProductService --> DTOs
    AuthService --> Entities
    ProductService --> Entities
    AuthService --> Repositories
    ProductService --> Repositories
    AuthService --> Security
    Repositories --> SQL
    Security --> SQL
```

## Project responsibilities

### Domain

`ProductManagement.Domain` contains business entities and invariants:

- `User` identifies a user and validates name, email, and password-hash state.
- `Product` validates name length, optional description length, positive price, and non-negative stock.
- Domain objects are independent of ASP.NET, SQL Server, Angular, and Infrastructure details.

### Application

`ProductManagement.Application` contains use cases and contracts:

- `AuthenticationService` validates registration and login requests, normalizes email addresses, invokes password hashing, and creates access tokens.
- `ProductService` creates, lists, reads, updates, and deletes products.
- DTO records define API request/response shapes.
- Repository, password-hasher, and token-service interfaces preserve the dependency boundary.
- Application exceptions express expected not-found and invalid-credential outcomes.

### Infrastructure

`ProductManagement.Infrastructure` implements application abstractions:

- `UserRepository` and `ProductRepository` execute asynchronous ADO.NET operations.
- `SqlConnectionFactory` centralizes SQL connection creation.
- `MicrosoftPasswordHasher` wraps ASP.NET Core's `PasswordHasher<object>`.
- `JwtTokenService` issues signed HMAC-SHA256 access tokens.
- `DependencyInjection` registers services and validates the SQL connection string.

### API projects

The Identity API exposes anonymous registration and login endpoints plus an authorized `/api/auth/me` endpoint. The Products API exposes `/api/products` CRUD endpoints and requires a valid bearer token for every operation.

Both APIs configure CORS for local Angular origins, JWT validation, Swagger in Development, problem details, status-code handling, and controller routing.

### Angular frontend

The Angular application provides guarded login and registration routes, an authenticated product catalog/detail experience, reactive-form validation, JWT session storage, and an HTTP bearer interceptor. It calls HTTP endpoints on `localhost:5102` and `localhost:5101` as configured in `api.config.ts`.

## Dependency direction

```text
Angular -> Identity API -> Application -> Domain
                     \-> Infrastructure implementations -> SQL Server

Angular -> Products API -> Application -> Domain
                     \-> Infrastructure implementations -> SQL Server
```

The Domain project has no external application dependency. The Application project depends on Domain and defines interfaces for external operations. Infrastructure depends on Application and Domain implementations. API projects compose controllers with Application and Infrastructure services. This direction keeps business rules testable without a web host or database.

## Design patterns and SOLID principles

- **Clean Architecture:** separates entities, use cases, interface abstractions, frameworks, and infrastructure.
- **Repository pattern:** isolates persistence behind `IUserRepository` and `IProductRepository`.
- **Dependency injection:** ASP.NET Core composes services and scopes repositories per request.
- **Application service pattern:** authentication and product workflows belong in `AuthenticationService` and `ProductService`.
- **DTO pattern:** API-bound input and output records prevent direct exposure of entities.
- **Strategy-like implementation:** interfaces allow `MicrosoftPasswordHasher` and SQL repositories to be replaced independently.
- **Single responsibility:** controllers translate HTTP, services coordinate workflows, repositories execute SQL, and entities enforce invariants.
- **Open/closed and interface segregation:** stable small abstractions permit implementations to evolve without changing consumers.
- **Dependency inversion:** Application use cases depend on abstractions rather than ADO.NET or ASP.NET implementation types.

## Technical decisions and trade-offs

- **Separate APIs:** registration/login and product management have independent HTTP roots and process boundaries. This improves ownership and makes Swagger and deployment boundaries clear, while requiring shared JWT configuration and coordinated local startup.
- **Direct ADO.NET:** SQL text is explicit and easy to audit, and no ORM mapping or migrations system is introduced. The trade-off is repeated SQL and manual result mapping.
- **SQL Server Docker container:** local setup is reproducible and uses a persistent named volume. The container is for development only and requires Docker resources.
- **Schema SQL at startup:** `database/schema.sql` initializes the database and makes key constraints visible. It does not provide an ordered migration framework or automatic rollback.
- **JWT bearer tokens:** the frontend needs no server-side session store and each API can validate the same token. Secret distribution and rotation must be managed; the implementation has no refresh-token endpoint or token revocation store.
- **Angular route guards:** UI routes avoid showing protected views to unauthenticated users. API authorization remains independently enforced by JWT middleware.
- **No role system:** all authenticated users can perform product operations; there is no implemented administrator role or ownership rule.

## ADO.NET and parameterized SQL

The repositories open `SqlConnection` instances asynchronously and execute `SqlCommand` objects against SQL Server. Queries use named parameters such as `@Id`, `@Email`, and `@Name`; values are not concatenated into SQL strings. Typed `SqlParameter` instances are used where precision or length matters, including decimal prices and nvarchar fields.

The schema provides database-level constraints for non-empty names and emails, unique email values, positive prices, and non-negative stock. Entity constructors and update methods provide the same validation in application code. The demo seeder also uses parameterized statements.

## JWT authentication and authorization

Successful login returns a signed JWT containing `sub`, `name`, `email`, and `jti` claims, an issuer, an audience, and an expiration. The issuer, audience, signing key, and expiration are read from `Jwt` configuration.

Both APIs validate issuer, audience, signing key, and lifetime. Their middleware rejects missing or invalid bearer tokens with `401 Unauthorized`. Registration and login are anonymous; `/api/auth/me` and all `/api/products` endpoints require authorization.

The Angular auth service stores the access token and expiration in browser storage. The auth interceptor adds `Authorization: Bearer <token>` to HTTP requests, and route guards check session presence and expiration. The frontend does not introduce a separate authorization policy.

## Password hashing

User registration hashes the supplied password through `Microsoft.AspNetCore.Identity.PasswordHasher<object>`. Password hashes, never plaintext passwords, are persisted in `dbo.Users.PasswordHash`. Login verifies the submitted password against the stored hash and accepts successful rehash results. Registration requires at least eight characters; login requires non-empty email and password values.

The demo seeder uses the same password hasher for `demo@example.com`.

## Configuration and secrets management

The application reads standard ASP.NET Core configuration sources. Environment variables use double underscores for nested keys, for example `Jwt__SigningKey` and `ConnectionStrings__ProductManagement`.

- `.env.example` documents the local variables.
- `.env` is local and ignored by Git.
- Docker Compose reads `MSSQL_SA_PASSWORD`, `MSSQL_PORT`, and `MSSQL_PID`.
- API startup validates required SQL connection-string and JWT values.
- `Jwt:SigningKey` is intentionally empty in checked-in JSON files and must be supplied externally.

For a real deployment, secrets should be supplied by an external secret store or deployment platform rather than committed into source control. HTTPS is enabled in the middleware pipeline, but local HTTP launch profiles are intentionally used for development.

## TDD and testing strategy

Tests are organized with the implementation:

- Domain tests verify entity invariants and update behavior.
- Application tests verify authentication and product use cases with test doubles.
- Identity and Products API tests verify controller status codes and HTTP response behavior.
- Infrastructure tests verify password hashing and SQL persistence, retrieval, update, deletion, duplicate-email handling, and cleanup.
- Angular tests verify guards, auth state, interceptor behavior, services, validation, and components.

This gives fast unit coverage close to each layer and limited live-SQL coverage at the infrastructure boundary. Infrastructure tests must receive `ConnectionStrings__ProductManagement` and an initialized database.

The latest confirmed result is 68 passing tests: 18 Domain, 22 Application, 6 Identity API, 6 Products API, 4 Infrastructure, and 12 Angular.

## Known limitations and future improvements

- No refresh-token, logout-revocation, password-reset, email-verification, or account-role implementation exists.
- Product API authorization has no ownership or role policy; every valid bearer token can manage every product.
- Angular stores its session in browser storage, with no HttpOnly refresh-token or server-side session store.
- SQL Server is initialized by an imperative SQL script rather than a versioned migration tool.
- Docker Compose provides local infrastructure only; it does not publish or deploy the APIs or Angular application.
- The frontend API URLs are compile-time constants and require source changes for different environments.
- There is no paging, sorting, searching, or filtering for products.
- The system has no audit log, soft deletion, optimistic concurrency, or API rate limiting.
- Future work could add migrations, environment-based frontend configuration, refresh/revocation, role policies, product paging/search, observability, and deployment automation.
