# Generative AI exercise — Task Management API

## 1. Scope and AI tool

I used Anthropic Claude (Claude.ai) to generate a separate .NET 10 REST API example. The exact model version was not recorded here. Claude produced a ZIP containing Domain, Application, Infrastructure and API projects, SQL scripts, and Application/API test projects. The exercise is documented here rather than integrated into the Product Management application.

The prompt below reflects the final prompt prepared for the exercise. The additional architecture, persistence, configuration and security constraints were deliberate engineering choices, beyond the basic CRUD requirements.

## 2. Prompt

```text
Act as a Senior .NET Software Engineer.

Generate a RESTful API for a Task Management System using C# and .NET 10.

The system should be based on two entities: User and TaskItem. Assume that a basic User entity already exists.

Use the name TaskItem instead of Task to avoid naming conflicts.

Functional requirements:

- Create, read, update, and delete tasks.
- Each task must have a unique identifier, title, description, status, and due date.
- Title: required and must not be empty.
- Description: required and must not be empty.
- Status: required. Allowed values are Pending, InProgress, and Completed.
- Due date: required and must contain a valid date.
- Each task must be associated with an existing user.
- Missing or invalid required input fields must result in HTTP 400 (Bad Request).

Architecture and technical requirements:

- Follow Clean Architecture and SOLID principles.
- Implement separation of concerns and dependency injection.
- Use asynchronous operations.
- Do not use Entity Framework, Dapper, or Mediator.
- Use appropriate HTTP methods and status codes.

Security requirements:

- Implement JWT authentication and authorization.
- Ensure users can only access and modify their own tasks.
- Obtain the UserId from the authenticated user's JWT claims instead of accepting it from the client.
- Validate incoming requests.
- Prevent unauthorized access and exposure of sensitive information.

Quality requirements:

- Handle exceptions and edge cases.
- Include representative unit tests.
- Prioritize readability, maintainability, and testability.
- Explain relevant technical assumptions and design decisions.

Database and persistence requirements:

- Use Microsoft SQL Server as the relational database.
- Use ADO.NET (Microsoft.Data.SqlClient) for data access.
- Use parameterized SQL queries to prevent SQL injection.
- Define the database schema for the User and TaskItem entities.
- Establish a one-to-many relationship between User and TaskItem using a foreign key.
- Ensure database integrity through appropriate constraints.

Configuration requirements:

- Avoid hardcoded configuration values and magic numbers.
- Store configurable application settings in appsettings.json.
- Use environment-specific configuration files when appropriate.
- Use the Options Pattern (IOptions<T>) for strongly typed configuration.
- Store connection strings in external configuration.
- Store sensitive information, such as database credentials and JWT signing keys, in environment variables or User Secrets.
- Never commit sensitive information to source control.

Expected output:

- Proposed project structure.
- Database schema and SQL scripts.
- Representative implementation code organized by architectural layer.
- API endpoints with their corresponding HTTP methods and status codes.
- Dependency injection and application configuration.
- Representative unit tests.
- Explanation of architectural and technical decisions.
```

## 3. Representative original generated code

These excerpts are from the original Claude ZIP, before the dependency correction. They are excerpts, not a second deployable application.

### 3.1 Request contract (`SaveTaskRequest.cs`)

```csharp
namespace TaskManagement.Application.Tasks.Dtos;

/// <summary>
/// Body of POST /api/tasks and PUT /api/tasks/{id}. PUT is a full replacement,
/// so both operations share the same shape.
///
/// All members are nullable on purpose: a missing field must be reported as a 400,
/// not silently defaulted (a non-nullable DateOnly would become 0001-01-01).
/// There is deliberately no UserId member: the owner comes from the JWT.
/// </summary>
public sealed record SaveTaskRequest(
    string? Title,
    string? Description,
    string? Status,
    DateOnly? DueDate);
```

Nullable request properties allow the application to distinguish omitted values from defaults. There is deliberately no owner ID in the body. The date-only type fits a calendar due date without imposing a time zone.

### 3.2 API controller (`TasksController.cs`)

```csharp
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskManagement.Application.Abstractions;
using TaskManagement.Application.Common.Models;
using TaskManagement.Application.Tasks.Dtos;
using TaskManagement.Application.Tasks.Services;

namespace TaskManagement.Api.Controllers;

/// <summary>
/// CRUD endpoints for the authenticated user's tasks. The controller is deliberately thin:
/// it resolves the caller from the JWT, delegates to the service and picks the status code.
/// Errors are thrown as exceptions and turned into Problem Details by GlobalExceptionHandler.
/// </summary>
[ApiController]
[Authorize]
[Route("api/tasks")]
[Produces("application/json")]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
public sealed class TasksController(ITaskService taskService, ICurrentUser currentUser) : ControllerBase
{
    private const string GetTaskRouteName = "GetTaskById";

    /// <summary>Lists the caller's tasks ordered by due date.</summary>
    [HttpGet]
    [ProducesResponseType<PagedResult<TaskResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResult<TaskResponse>>> List(
        [FromQuery] int? page, [FromQuery] int? pageSize, CancellationToken cancellationToken) =>
        Ok(await taskService.ListAsync(currentUser.UserId, page, pageSize, cancellationToken));

    /// <summary>Gets one of the caller's tasks.</summary>
    [HttpGet("{id:guid}", Name = GetTaskRouteName)]
    [ProducesResponseType<TaskResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TaskResponse>> GetById(Guid id, CancellationToken cancellationToken) =>
        Ok(await taskService.GetByIdAsync(currentUser.UserId, id, cancellationToken));

    /// <summary>Creates a task owned by the caller.</summary>
    [HttpPost]
    [Consumes("application/json")]
    [ProducesResponseType<TaskResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<TaskResponse>> Create(
        [FromBody] SaveTaskRequest? request, CancellationToken cancellationToken)
    {
        var created = await taskService.CreateAsync(currentUser.UserId, request, cancellationToken);
        return CreatedAtRoute(GetTaskRouteName, new { id = created.Id }, created);
    }

    /// <summary>Replaces one of the caller's tasks.</summary>
    [HttpPut("{id:guid}")]
    [Consumes("application/json")]
    [ProducesResponseType<TaskResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TaskResponse>> Update(
        Guid id, [FromBody] SaveTaskRequest? request, CancellationToken cancellationToken) =>
        Ok(await taskService.UpdateAsync(currentUser.UserId, id, request, cancellationToken));

    /// <summary>Deletes one of the caller's tasks.</summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await taskService.DeleteAsync(currentUser.UserId, id, cancellationToken);
        return NoContent();
    }
}
```

The controller delegates business rules to the service, resolves ownership through `ICurrentUser`, and returns appropriate success codes (200, 201, 204).

### 3.3 Ownership and SQL parameters (`SqlTaskRepository.cs`)

```csharp
    private const string SelectByIdSql =
        $"SELECT {Columns} FROM dbo.TaskItems WHERE Id = @Id AND UserId = @UserId;";

    private const string SelectPageSql =
        "SELECT COUNT_BIG(*) FROM dbo.TaskItems WHERE UserId = @UserId; " +
        $"SELECT {Columns} FROM dbo.TaskItems WHERE UserId = @UserId " +
        "ORDER BY DueDate, Id OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;";

    // OUTPUT returns the values generated by the database (Id, timestamps) in the same round-trip.
    // Note: OUTPUT without INTO is not allowed if a trigger is added to the table later.
    private const string InsertSql =
        "INSERT INTO dbo.TaskItems (UserId, Title, Description, Status, DueDate) " +
        $"OUTPUT {InsertedColumns} " +
        "VALUES (@UserId, @Title, @Description, @Status, @DueDate);";

    private const string UpdateSql =
        "UPDATE dbo.TaskItems " +
        "SET Title = @Title, Description = @Description, Status = @Status, DueDate = @DueDate, " +
        "UpdatedAtUtc = SYSUTCDATETIME() " +
        $"OUTPUT {InsertedColumns} " +
        "WHERE Id = @Id AND UserId = @UserId;";

    private const string DeleteSql =
        "DELETE FROM dbo.TaskItems WHERE Id = @Id AND UserId = @UserId;";

    public async Task<TaskItem?> GetByIdAsync(Guid id, Guid userId, CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
        await using var command = CreateCommand(connection, SelectByIdSql)
            .AddParameter("@Id", SqlDbType.UniqueIdentifier, id)
            .AddParameter("@UserId", SqlDbType.UniqueIdentifier, userId);

        return await ReadSingleOrDefaultAsync(command, cancellationToken);
    }
```

The ownership predicate applies to reads, updates and deletes; listing is scoped to the owner. The repository binds SQL parameters rather than interpolating client values. This is a useful defense against SQL injection and broken object-level authorization.

### 3.4 Status validation (`TaskInputValidator.cs`)

```csharp
    private static bool TryParseStatus(string? value, out TaskItemStatus status)
    {
        status = default;
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        var trimmed = value.Trim();

        // Enum.TryParse also accepts numeric strings ("2", "42") and comma-separated
        // lists ("Pending,Completed"). Only the names are part of the API contract.
        if (!trimmed.All(char.IsLetter))
        {
            return false;
        }

        return Enum.TryParse(trimmed, ignoreCase: true, out status) && Enum.IsDefined(status);
    }
```

The validator rejects empty, numeric and undefined status values. The same validator checks required title, description and due date, including whitespace-only input. The global exception handler maps application validation errors to HTTP 400.

## 4. Validation and correction

I inspected the generated project structure, request DTOs, controller, application service, SQL repository and configuration. I then attempted to build the extracted solution separately from Product Management.

The initial `dotnet build` from the outer extraction directory returned MSB1003 because the solution was inside a nested folder. After targeting the actual solution, package restore failed with NU1903 (warnings treated as errors): `System.Security.Cryptography.Pkcs` 9.0.4 had a known high-severity vulnerability.

- Advisory: [GHSA-846f-f764-76mx](https://github.com/advisories/GHSA-846f-f764-76mx).
- Correction: a direct package reference to version 9.0.21 was added to the Infrastructure project to override the vulnerable dependency. Security auditing was not disabled.

Commands used for the correction and subsequent validation, from the inner solution directory:

```powershell
dotnet add src/TaskManagement.Infrastructure/TaskManagement.Infrastructure.csproj package System.Security.Cryptography.Pkcs --version 9.0.21
dotnet build
dotnet test
```

The subsequent tests passed, as confirmed during local validation. The exact test count and complete console output were not retained in this document. No live SQL Server integration or end-to-end HTTP validation of this separate example was performed. Passing unit tests does not establish that all runtime security or persistence requirements work.

For a fuller dependency audit I would also run `dotnet list package --vulnerable --include-transitive` and inspect the dependency graph; that additional check is not claimed as executed.

## 5. Critical review and proposed improvements

### Pagination (proposed, not implemented)

The original `ValidatePage` enforces a minimum page number and maximum page size, but no maximum page number. Very large offsets can lead to expensive queries when the underlying result set is large. The implementation already uses a bigint SQL offset, so this is not presented as a demonstrated integer overflow or a measured performance defect.

Original excerpt from `TaskInputValidator.cs`:

```csharp
        if (resolvedPage < FirstPage)
        {
            AddError(errors, "page", $"Page must be greater than or equal to {FirstPage}.");
        }

        if (resolvedPageSize < MinPageSize || resolvedPageSize > _pagination.MaxPageSize)
        {
            AddError(errors, "pageSize", $"PageSize must be between {MinPageSize} and {_pagination.MaxPageSize}.");
        }
```

I would add a configurable `MaxPageNumber` (for example, 10,000 as an initial policy), validate the options on startup, and reject out-of-range pages through the existing HTTP 400 mechanism. I would test the boundary and the next value, and evaluate cursor-based pagination if the data volume warrants it. The limit is a proposed design choice, not a benchmark-derived threshold. No code change or test result is claimed for this proposal.

### Other considerations

- Domain invariants: `TaskItem` exposes public init properties, so the domain object itself does not enforce all the validation rules. A factory or constructor could enforce invariants even when another entry point bypasses the application validator.
- Database testing: add SQL Server integration tests to verify parameter binding, foreign keys, constraints and owner-scoped operations.
- HTTP testing: add end-to-end tests for authentication, authorization and actual HTTP status codes using a test host.
- User deletion: review whether cascading deletion of associated tasks is an acceptable business policy before using the schema in production.

## 6. Security and edge-case validation plan

The following cases describe intended behavior inferred from the generated code and additional checks I would execute. They are not claims of completed HTTP integration tests.

| Scenario | Expected behavior |
| --- | --- |
| Missing or whitespace-only title or description | HTTP 400 |
| Missing, invalid or numeric status | HTTP 400 |
| Missing or malformed due date | HTTP 400 |
| Missing, invalid or expired JWT | HTTP 401 |
| Authenticated caller requests another user's task | HTTP 404, without exposing the task |
| Authenticated caller updates or deletes another user's task | HTTP 404; no data changes |
| Request contains a client-supplied owner ID | Ownership remains derived from authenticated claims |
| Valid token references a deleted user during creation | HTTP 403 |
| SQL-like text in a task title | Treated as a parameter value, not executable SQL |
| Unexpected database failure | Generic HTTP 500, without SQL or credential details |
| Page number exceeds proposed limit | HTTP 400 after the proposed improvement |

## 7. Conclusion

Claude produced a useful scaffold with clear separation of concerns, ownership-based authorization, parameterized SQL and explicit input validation. However, the initial dependency vulnerability demonstrates why generated code must be treated as untrusted until reviewed and tested. The dependency correction and successful subsequent tests provide concrete validation evidence. The remaining improvements and integration tests are deliberately documented as future work rather than presented as completed changes.
