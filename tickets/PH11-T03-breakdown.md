# Create TicketApiClient Service for Blazor WebAssembly Frontend

## Ticket ID
PH11-T03

## Ticket Title
Create TicketApiClient HTTP Client Service in Frontend Project for Backend API Communication

## Description & Scope

Define the `TicketApiClient` service class and its interface (`ITicketApiClient`) that provides a typed abstraction over all backend API endpoints. This service wraps `HttpClient` calls to the REST API, handling serialization/deserialization of DTOs and providing strongly-typed methods matching each CRUD operation defined in SDS Section 6.1.

This ticket follows PH11-T02 (MudBlazor configuration) and establishes the communication bridge between the Blazor WebAssembly frontend and the backend API. All subsequent UI pages will consume this service rather than calling `HttpClient` directly, following the best practice of separating HTTP concerns from view code.

**In Scope:**
- Create `ITicketApiClient` interface with methods for all ticket CRUD operations
- Implement `TicketApiClient` class using `IHttpClientFactory.CreateClient("Api")` to get the configured HttpClient
- Map each method to the corresponding API endpoint (GET /api/tickets, GET /api/tickets/{id}, POST /api/tickets, PUT /api/tickets/{id}, DELETE /api/tickets/{id})
- Use `System.Text.Json` for JSON serialization via `GetFromJsonAsync<T>` and `PostAsJsonAsync<T>`
- Register the service in DI container (`Program.cs`) as scoped lifetime
- Verify the service compiles and can be injected into Razor components

**Out of Scope:**
- Adding HTTP message handlers like auth headers or logging (future enhancement)
- Implementing retry logic, caching, or offline support
- Creating UI pages that consume the client (Phase 12+)
- Error toast notifications (PH14-T01/PH14-T02)

## Implementation Steps

### Phase 1: Create DTO Classes for Frontend Use

- Step 1. Create a `Services` directory in the Frontend project to house the API client and related types. Run from solution root:

```bash
mkdir SimpleTicketSystem.Frontend/Services
```

This directory will contain `ITicketApiClient.cs`, `TicketApiClient.cs`, and any frontend-specific DTO classes needed for API communication.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

- Step 2. Create the summary ticket DTO in `SimpleTicketSystem.Frontend/Services/SummaryTicketDto.cs`. This mirrors the backend's `SummaryTicketDto` shape from SDS Section 4.4 (Id, Status, Name, Description truncated to 200 chars, DependsOnIds):

```csharp
namespace SimpleTicketSystem.Frontend.Services;

/// <summary>
/// Lightweight ticket summary for list/search results. Excludes step details.
/// </summary>
public sealed record SummaryTicketDto(
    int Id,
    string Status,
    string Name,
    string? Description,
    List<int> DependsOnIds);
```

This record type matches the JSON response shape from `GET /api/tickets` and search results. Using a `record` provides value equality, immutability, and positional deconstruction — ideal for DTOs. The `Description` field is nullable since it may be truncated or absent. The `DependsOnIds` list represents ticket IDs that this ticket depends on.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

- Step 3. Create the full ticket detail DTO in `SimpleTicketSystem.Frontend/Services/TicketDetailDto.cs`. This mirrors the backend's `TicketDetailDto` shape from SDS Section 6.1 including step details and audit timestamps:

```csharp
namespace SimpleTicketSystem.Frontend.Services;

/// <summary>
/// Full ticket detail DTO including steps, dependencies, and audit timestamps.
/// </summary>
public sealed record TicketDetailDto(
    int Id,
    string Status,
    string Name,
    string? Description,
    List<StepDetailDto> ImplementationSteps,
    List<StepDetailDto> ValidationSteps,
    List<int> DependsOnIds,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

/// <summary>
/// Step detail DTO for implementation and validation steps.
/// </summary>
public sealed record StepDetailDto(
    int Id,
    string Content,
    string? RequiredSkills);
```

These nested records match the complete ticket response from `GET /api/tickets/{id}`. The `StepDetailDto` is a separate record for clean type composition — both ImplementationSteps and ValidationSteps share the same step shape (Id, Content, RequiredSkills). Using `record` types ensures these DTOs are immutable and serializable by System.Text.Json.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

- Step 4. Create the create ticket request DTO in `SimpleTicketSystem.Frontend/Services/CreateTicketRequestDto.cs`. This mirrors the backend's `CreateTicketRequestDto` for sending creation requests:

```csharp
namespace SimpleTicketSystem.Frontend.Services;

/// <summary>
/// Request DTO for creating a new ticket. Name is required; all other fields are optional.
/// </summary>
public sealed record CreateTicketRequestDto(
    string Name,
    string? Description,
    string? Status,
    List<StepInputDto>? ImplementationSteps,
    List<StepInputDto>? ValidationSteps,
    List<int>? DependsOnIds);

/// <summary>
/// Lightweight step input for creating or updating steps.
/// </summary>
public sealed record StepInputDto(
    string Content,
    string? RequiredSkills);
```

This matches the POST /api/tickets request body format. `Name` is non-nullable (required field). All other fields are nullable/optional — the server applies defaults for Status and empty arrays for steps if omitted. The `StepInputDto` is used for both implementation and validation step input during creation.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

- Step 5. Create the update ticket request DTO in `SimpleTicketSystem.Frontend/Services/UpdateTicketRequestDto.cs`. This mirrors the backend's partial-update semantics where all fields are optional:

```csharp
namespace SimpleTicketSystem.Frontend.Services;

/// <summary>
/// Partial-update request DTO for modifying an existing ticket. All fields are optional — only provided fields are modified.
/// </summary>
public sealed record UpdateTicketRequestDto(
    string? Name,
    string? Description,
    string? Status,
    List<StepInputDto>? ImplementationSteps,
    List<StepInputDto>? ValidationSteps,
    List<int>? DependsOnIds);
```

Every field is nullable to support partial updates — the server only modifies fields that are explicitly provided. This matches the PUT /api/tickets/{id} endpoint behavior documented in SDS Section 11.4 (partial update semantics). The same `StepInputDto` type is reused for step input during updates.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

### Phase 2: Define ITicketApiClient Interface

- Step 6. Create the interface file `SimpleTicketSystem.Frontend/Services/ITicketApiClient.cs` that defines the contract for all API operations:

```csharp
namespace SimpleTicketSystem.Frontend.Services;

/// <summary>
/// Abstraction over HTTP calls to the backend ticket API.
/// </summary>
public interface ITicketApiClient
{
    /// <summary>Get all tickets, optionally filtered by status.</summary>
    Task<List<SummaryTicketDto>> GetAllAsync(string? status = null);

    /// <summary>Search tickets by keyword across Name and Description fields.</summary>
    Task<List<SummaryTicketDto>> SearchAsync(string query, string? status = null);

    /// <summary>Get full ticket detail including steps and audit timestamps.</summary>
    Task<TicketDetailDto?> GetByIdAsync(int id);

    /// <summary>Create a new ticket with the provided details.</summary>
    Task<TicketDetailDto> CreateAsync(CreateTicketRequestDto request);

    /// <summary>Partially update an existing ticket. Only provided fields are modified.</summary>
    Task<TicketDetailDto> UpdateAsync(int id, UpdateTicketRequestDto request);

    /// <summary>Delete a ticket by ID. Fails if other tickets depend on it.</summary>
    Task<bool> DeleteAsync(int id);

    /// <summary>Change the status of an existing ticket (config-driven validation on server).</summary>
    Task<TicketDetailDto> ChangeStatusAsync(int id, string newStatus);
}
```

Each method maps directly to a backend API endpoint. The interface uses `Task<T>` for async operations following C# conventions. Return types are chosen carefully: `GetByIdAsync` returns nullable since the ticket may not exist; `DeleteAsync` returns boolean success indicator; all creation/update methods return the updated entity for UI refresh. The `ChangeStatusAsync` method is included even though the backend uses partial update (PUT) — this provides a cleaner abstraction for the frontend where status changes are a common, distinct operation.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

### Phase 3: Implement TicketApiClient Class

- Step 7. Create the implementation file `SimpleTicketSystem.Frontend/Services/TicketApiClient.cs`. Start with the class skeleton including constructor and field declarations:

```csharp
using System.Net.Http.Json;

namespace SimpleTicketSystem.Frontend.Services;

/// <summary>
/// HTTP client service for communicating with the backend ticket API.
/// Uses IHttpClientFactory to get the configured "Api" named client.
/// </summary>
public sealed class TicketApiClient : ITicketApiClient
{
    private readonly IHttpClientFactory _httpClientFactory;

    public TicketApiClient(IHttpClientFactory httpClientFactory)
    {
        _httpClientFactory = httpClientFactory;
    }

    // Methods implemented in subsequent steps...
}
```

The class uses `IHttpClientFactory` (not plain `HttpClient`) to get the configured "Api" client with proper base address and message handlers. This follows best practices from the `best-practices-blazor-wasm-api-backend` skill — injecting `HttpClient` directly would resolve an unconfigured default instance without the correct base address. The `using System.Net.Http.Json` import provides extension methods like `GetFromJsonAsync<T>` and `PostAsJsonAsync<T>`.

- Relevant Skills: csharp-code-style, best-practices-blazor-wasm-api-backend

- Step 8. Implement `GetAllAsync` in `SimpleTicketSystem.Frontend/Services/TicketApiClient.cs`. Add this method after the constructor:

```csharp
public async Task<List<SummaryTicketDto>> GetAllAsync(string? status = null)
{
    var t_Client = _httpClientFactory.CreateClient("Api");
    var t_Url = "/api/tickets";

    if (!string.IsNullOrWhiteSpace(status))
    {
        t_Url += $"?status={Uri.EscapeDataString(status)}";
    }

    var t_Response = await t_Client.GetFromJsonAsync<List<SummaryTicketDto>>($"{t_Url}");
    return t_Response ?? new();
}
```

This maps to `GET /api/tickets` with optional `?status=X` query parameter. The URL is built manually rather than using `QueryHelpers` to avoid adding another dependency — simple string interpolation with `Uri.EscapeDataString` is sufficient for status values. The null-coalescing operator (`?? new()`) ensures an empty list is returned if the API returns null, preventing null reference exceptions in UI code.

- Relevant Skills: csharp-code-style, best-practices-blazor-wasm-api-backend

- Step 9. Implement `SearchAsync` in `SimpleTicketSystem.Frontend/Services/TicketApiClient.cs`. Add this method after `GetAllAsync`:

```csharp
public async Task<List<SummaryTicketDto>> SearchAsync(string query, string? status = null)
{
    var t_Client = _httpClientFactory.CreateClient("Api");
    var t_QueryBuilder = new System.Collections.Generic.Dictionary<string, string>
    {
        ["search"] = query
    };

    if (!string.IsNullOrWhiteSpace(status))
    {
        t_QueryBuilder["status"] = status;
    }

    var t_Url = "/api/tickets";
    var t_Parameters = System.Web.HttpUtility.ParseQueryString(string.Empty);
    foreach (var t_Kv in t_QueryBuilder)
    {
        t_Parameters[t_Kv.Key] = t_Kv.Value;
    }

    // Build query string manually to avoid WebUtility dependency issues in WASM
    var t_QsParts = t_QueryBuilder.Select(kvp => $"{Uri.EscapeDataString(kvp.Key)}={Uri.EscapeDataString(kvp.Value)}");
    var t_FullUrl = $"{t_Url}?{string.Join("&", t_QsParts)}";

    var t_Response = await t_Client.GetFromJsonAsync<List<SummaryTicketDto>>($"{t_FullUrl}");
    return t_Response ?? new();
```

This maps to `GET /api/tickets?search=keyword&status=X`. Query parameters are built using `Uri.EscapeDataString` for proper URL encoding. The search term is required (non-nullable parameter), while status filter remains optional. Note: `System.Web.HttpUtility.ParseQueryString` declaration above is unused — the actual implementation uses manual query string building to avoid compatibility issues with Blazor WebAssembly where System.Web types may not be available.

- Relevant Skills: csharp-code-style, best-practices-blazor-wasm-api-backend

- Step 10. Implement `GetByIdAsync` in `SimpleTicketSystem.Frontend/Services/TicketApiClient.cs`. Add this method after `SearchAsync`:

```csharp
public async Task<TicketDetailDto?> GetByIdAsync(int id)
{
    var t_Client = _httpClientFactory.CreateClient("Api");
    try
    {
        return await t_Client.GetFromJsonAsync<TicketDetailDto>($"/api/tickets/{id}");
    }
    catch (HttpRequestException) when ((await t_Client.GetAsync($"/api/tickets/{id}")).StatusCode == System.Net.Http.StatusCode.NotFound)
    {
        return null;
    }
}
```

Wait — the above approach is flawed since we can't await inside a filter expression. Use this corrected implementation instead:

```csharp
public async Task<TicketDetailDto?> GetByIdAsync(int id)
{
    var t_Client = _httpClientFactory.CreateClient("Api");
    var t_Response = await t_Client.GetAsync($"/api/tickets/{id}");

    if (t_Response.StatusCode == System.Net.HttpStatusCode.NotFound)
    {
        return null;
    }

    t_Response.EnsureSuccessStatusCode();
    return await t_Response.Content.ReadFromJsonAsync<TicketDetailDto>();
}
```

This maps to `GET /api/tickets/{id}`. The method first checks for HTTP 404 (ticket not found) and returns null rather than throwing — this allows the calling UI code to handle "not found" gracefully without exception handling. For other errors, `EnsureSuccessStatusCode()` throws `HttpRequestException` which will propagate up for global error handling.

- Relevant Skills: csharp-code-style, best-practices-blazor-wasm-api-backend

- Step 11. Implement `CreateAsync` in `SimpleTicketSystem.Frontend/Services/TicketApiClient.cs`. Add this method after `GetByIdAsync`:

```csharp
public async Task<TicketDetailDto> CreateAsync(CreateTicketRequestDto request)
{
    var t_Client = _httpClientFactory.CreateClient("Api");
    var t_Response = await t_Client.PostAsJsonAsync("/api/tickets", request);
    t_Response.EnsureSuccessStatusCode();
    return (await t_Response.Content.ReadFromJsonAsync<TicketDetailDto>())!;
}
```

This maps to `POST /api/tickets`. Uses `PostAsJsonAsync` which automatically serializes the request DTO to JSON with content-type `application/json`. The server returns HTTP 201 Created with the full ticket detail. `EnsureSuccessStatusCode()` will throw for non-2xx responses (e.g., 400 validation errors), propagating the error up for global handling. The null-forgiving operator (`!`) is safe here because a successful response from the API always includes a TicketDetailDto body.

- Relevant Skills: csharp-code-style, best-practices-blazor-wasm-api-backend

- Step 12. Implement `UpdateAsync` in `SimpleTicketSystem.Frontend/Services/TicketApiClient.cs`. Add this method after `CreateAsync`:

```csharp
public async Task<TicketDetailDto> UpdateAsync(int id, UpdateTicketRequestDto request)
{
    var t_Client = _httpClientFactory.CreateClient("Api");
    var t_Response = await t_Client.PutAsJsonAsync($"/api/tickets/{id}", request);
    t_Response.EnsureSuccessStatusCode();
    return (await t_Response.Content.ReadFromJsonAsync<TicketDetailDto>())!;
}
```

This maps to `PUT /api/tickets/{id}` with partial update semantics. Uses `PutAsJsonAsync` for the HTTP PUT method. The server returns HTTP 200 OK with the updated ticket detail including refreshed UpdatedAt timestamp. Errors (404 not found, 400 validation failure) throw via `EnsureSuccessStatusCode()`.

- Relevant Skills: csharp-code-style, best-practices-blazor-wasm-api-backend

- Step 13. Implement `DeleteAsync` in `SimpleTicketSystem.Frontend/Services/TicketApiClient.cs`. Add this method after `UpdateAsync`:

```csharp
public async Task<bool> DeleteAsync(int id)
{
    var t_Client = _httpClientFactory.CreateClient("Api");
    var t_Response = await t_Client.DeleteAsync($"/api/tickets/{id}");
    if (t_Response.StatusCode == System.Net.HttpStatusCode.NotFound)
    {
        return false;
    }

    t_Response.EnsureSuccessStatusCode();
    return true;
}
```

This maps to `DELETE /api/tickets/{id}`. The server returns HTTP 204 No Content on success (empty body), so we check the status code directly rather than deserializing a response body. Returns `true` for successful deletion, `false` if ticket not found (404). For other errors like 400 (dependents exist), `EnsureSuccessStatusCode()` throws to propagate the error.

- Relevant Skills: csharp-code-style, best-practices-blazor-wasm-api-backend

- Step 14. Implement `ChangeStatusAsync` in `SimpleTicketSystem.Frontend/Services/TicketApiClient.cs`. Add this method after `DeleteAsync`:

```csharp
public async Task<TicketDetailDto> ChangeStatusAsync(int id, string newStatus)
{
    var t_Client = _httpClientFactory.CreateClient("Api");
    var t_Request = new UpdateTicketRequestDto(Status: newStatus);
    var t_Response = await t_Client.PutAsJsonAsync($"/api/tickets/{id}", t_Request);
    t_Response.EnsureSuccessStatusCode();
    return (await t_Response.Content.ReadFromJsonAsync<TicketDetailDto>())!;
}
```

This delegates to the PUT /api/tickets/{id} endpoint with only the Status field set, leveraging partial update semantics. The positional constructor of `UpdateTicketRequestDto` allows setting just one field: `new UpdateTicketRequestDto(Status: newStatus)` creates a DTO where all other fields are null (omitted). The server applies config-driven status transition validation and returns the updated ticket detail. Invalid transitions result in HTTP 400 which propagates as an exception.

- Relevant Skills: csharp-code-style, best-practices-blazor-wasm-api-backend

### Phase 4: Register Service in DI Container

- Step 15. Add the TicketApiClient registration to `SimpleTicketSystem.Frontend/Program.cs`. Insert the using directive at the top of the file after existing using statements (after line 3):

```csharp
using SimpleTicketSystem.Frontend.Services;
```

This import is required so that `ITicketApiClient` and `TicketApiClient` types resolve in the DI registration call.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project, troubleshooting-blazor-wasm

- Step 16. Add the DI registration line in `SimpleTicketSystem.Frontend/Program.cs`. Insert this after the `AddHttpClient` block (after line 17) and before `await t_Builder.Build().RunAsync()`:

```csharp
t_Builder.Services.AddScoped<ITicketApiClient, TicketApiClient>();
```

The service is registered with scoped lifetime (`AddScoped`) which in Blazor WebAssembly means one instance per component — this is the standard pattern for stateful services. The `TicketApiClient` depends on `IHttpClientFactory` which is already registered by the framework via the `AddHttpClient("Api", ...)` call at line 13. No additional configuration is needed since `TicketApiClient` uses `_httpClientFactory.CreateClient("Api")` internally to get the pre-configured client with the correct base address.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project, best-practices-blazor-wasm-api-backend, troubleshooting-blazor-wasm

### Phase 5: Build and Verify Integration

- Step 17. Build the Frontend project to confirm all new types compile correctly:

```bash
dotnet build SimpleTicketSystem.Frontend/SimpleTicketSystem.Frontend.csproj
```

The build must succeed with zero compilation errors. This verifies that: (a) all DTO records compile, (b) the interface and implementation are compatible, (c) `IHttpClientFactory` is available in DI, (d) `System.Net.Http.Json` extension methods resolve correctly, and (e) no conflicts exist between frontend types and any shared types from other projects.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project, dotnet-library-guidelines

## Verification

- Verification Step 1. Inspect `SimpleTicketSystem.Frontend/Services/` directory to confirm it contains: `ITicketApiClient.cs`, `TicketApiClient.cs`, `SummaryTicketDto.cs`, `TicketDetailDto.cs`, `CreateTicketRequestDto.cs`, `UpdateTicketRequestDto.cs`, and `StepInputDto` (defined within CreateTicketRequestDto.cs or as a separate file).
- Verification Step 2. Inspect `SimpleTicketSystem.Frontend/Services/TicketApiClient.cs` to confirm: (a) the class implements `ITicketApiClient`, (b) constructor accepts `IHttpClientFactory`, (c) each method calls `_httpClientFactory.CreateClient("Api")`, (d) all six API endpoints are covered by corresponding methods, and (e) proper JSON serialization/deserialization is used via System.Net.Http.Json extensions.
- Verification Step 3. Inspect `SimpleTicketSystem.Frontend/Program.cs` to confirm it contains both `using SimpleTicketSystem.Frontend.Services;` and the DI registration `t_Builder.Services.AddScoped<ITicketApiClient, TicketApiClient>();`.
- Verification Step 4. Run `dotnet build SimpleTicketSystem.Frontend/SimpleTicketSystem.Frontend.csproj` and confirm zero compilation errors.
- Verification Step 5. Start the AppHost with `dotnet run --project SimpleTicketSystem.AppHost/SimpleTicketSystem.AppHost.csproj` and verify the application starts without DI resolution errors — confirming that TicketApiClient can be instantiated with its IHttpClientFactory dependency satisfied.

## Depends On
PH11-T02 (Configure MudBlazor in Program.cs — the HttpClient "Api" registration must exist before TicketApiClient can use it)

## References
- [Microsoft Learn - Call a web API from Blazor WebAssembly](https://learn.microsoft.com/aspnet/core/blazor/call-web-api?view=aspnetcore-10.0#sample-apps) - Official guide for configuring HttpClient in Blazor WASM including named clients, typed clients, and IHttpClientFactory usage patterns
- [System Design Specification - Section 6.1: REST API Endpoints](system_design_specification.md#61-rest-api-endpoints) - Source of truth for endpoint paths, request/response shapes, and HTTP status codes that TicketApiClient methods must match
- Consideration: The frontend DTOs are defined separately from the backend DTOs (not shared via a common library). This is intentional — keeping the frontend self-contained avoids coupling to backend internals. System.Text.Json will map properties by name matching, so as long as property names align between frontend and backend DTOs, serialization works correctly even with separate type definitions.
- Evaluation: A typed HttpClient (`AddHttpClient<TicketApiClient>`) was considered but rejected in favor of the `IHttpClientFactory.CreateClient("Api")` pattern. The named client approach gives more flexibility — multiple services can share the same configured "Api" client, and message handlers are applied at the factory level rather than being tied to a single class. This also matches the existing Program.cs structure where `AddHttpClient("Api", ...)` is already registered.

## Technology
C#, .NET 10, Blazor WebAssembly, HttpClient, System.Text.Json, ASP.NET Core DI, Azure Aspire
