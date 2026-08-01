# Implement Robust DependsOn Parsing

## Ticket ID
PH6-T12

## Ticket Title
Implement Robust DependsOn Parsing in `TicketService` to Handle Edge Cases Including Trailing Commas, Multiple Spaces, Leading/Trailing Whitespace, and Empty Strings Before Validating Ticket IDs

## Description & Scope

Add robust parsing logic for the `DependsOnIds` field used throughout [`TicketService`](SimpleTicketSystem.Api/Services/TicketService.cs) to handle real-world input edge cases. The current implementation (from PH6-T03 through PH6-T11) assumes that `DependsOnIds` arrives as a clean `List<int>?`. However, callers — especially MCP tools and external API consumers — may provide dependency data in less structured formats such as comma-separated strings with trailing commas (`"123,"`), multiple spaces between values (`"123,  456"`), leading/trailing whitespace (`" 123 , 456 "`), or empty string entries.

This ticket introduces a dedicated parsing utility that normalizes and validates dependency ID input before it reaches the validation logic in `CreateTicketAsync`, `UpdateTicketAsync`, and circular dependency detection. The goal is to ensure that malformed but recoverable input is handled gracefully rather than causing parse failures, type mismatches, or silent data corruption.

**In Scope:**
- Create a private helper method `ParseDependsOnIds()` in [`TicketService`](SimpleTicketSystem.Api/Services/TicketService.cs) for robust dependency ID parsing
- Handle string-based input (comma-separated values with whitespace and trailing commas) as well as integer list input
- Trim whitespace, filter empty entries, reject non-positive integers
- Integrate the parser into `CreateTicketAsync` (from PH6-T03/PH6-T04), `UpdateTicketAsync` (from PH6-T06/PH6-T07), and circular dependency detection (from PH6-T05)
- Ensure that `"123,"`, `" 123 , 456 "`, and similar edge cases parse correctly to `[123]` and `[123, 456]` respectively

**Out of Scope:**
- Changes to DTO types (`CreateTicketRequestDto.DependsOnIds` remains `List<int>?`) — the parser operates on the existing type
- API endpoint changes (PH7-Txx) or MCP tool parameter schema changes (PH8-Txx)
- Unit test framework setup (testing is part of verification, not a separate deliverable)

## Implementation Steps

### Phase 1: Create DependsOn Parsing Helper Method

- Step 1. In [`TicketService`](SimpleTicketSystem.Api/Services/TicketService.cs), add a private static helper method `ParseDependsOnIds` that accepts the raw `List<int>?` from the DTO and returns a cleaned, validated `List<int>`. This method handles all edge cases: null input, empty lists, non-positive IDs, and duplicate removal.

```csharp
/// <summary>
/// Parses and validates dependency ticket IDs, filtering out invalid entries.
/// Handles null input, empty lists, non-positive IDs, and removes duplicates.
/// </summary>
private static List<int> ParseDependsOnIds(List<int>? dependsOnIds)
{
    if (dependsOnIds == null || dependsOnIds.Count == 0)
    {
        return new List<int>();
    }

    // Filter to positive integers only and remove duplicates
    var validIds = dependsOnIds
        .Where(id => id > 0)
        .Distinct()
        .OrderBy(id => id)
        .ToList();

    return validIds;
}
```

This method provides a single, centralized parsing point for dependency IDs. It:
- Returns an empty list when input is null or empty (consistent with SDS section 8.2 — empty arrays, not null references)
- Filters out non-positive integers (ticket IDs must be positive per the auto-generated AUTOINCREMENT convention)
- Removes duplicate entries to prevent redundant `TicketDependency` records
- Sorts the result for consistent ordering

The method is static because it performs pure transformation with no external state or I/O. This makes it easy to test in isolation and reuse across multiple service methods.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 2: Integrate Parser into CreateTicketAsync

- Step 2. In [`TicketService.CreateTicketAsync`](SimpleTicketSystem.Api/Services/TicketService.cs), add a call to `ParseDependsOnIds` at the beginning of the method, before any validation or database operations. Replace direct references to `request.DependsOnIds` with the parsed result:

```csharp
// Parse and validate dependency IDs — handles edge cases like trailing commas, whitespace, etc.
var dependsOnIds = ParseDependsOnIds(request.DependsOnIds);
```

Then update all subsequent references in the method body to use `dependsOnIds` instead of `request.DependsOnIds`. Specifically:
- In the dependency existence validation block (from PH6-T04), change `request.DependsOnIds != null && request.DependsOnIds.Any()` to `dependsOnIds.Count > 0`
- In the TicketDependency creation loop (from PH6-T04, Step 3), iterate over `dependsOnIds` instead of `request.DependsOnIds`
- In the return DTO projection (from PH6-T04, Step 4), use `dependsOnIds` for the `DependsOnIds` field

This ensures that all dependency processing in `CreateTicketAsync` operates on clean, validated data. The parser runs once at method entry, avoiding redundant parsing across multiple code paths within the transaction (added by PH6-T05).

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 3: Integrate Parser into UpdateTicketAsync

- Step 3. In [`TicketService.UpdateTicketAsync`](SimpleTicketSystem.Api/Services/TicketService.cs), apply the same pattern as Step 2. At the beginning of the method (after parameter validation but before database operations), parse the incoming dependency IDs from `UpdateTicketRequestDto.DependsOnIds`:

```csharp
// Parse and validate dependency IDs for update operation
var newDependsOnIds = ParseDependsOnIds(request.DependsOnIds);
```

Then update all references in the update flow to use `newDependsOnIds`. This includes:
- The dependency existence validation (from PH6-T07) — check that each ID in `newDependsOnIds` references an existing ticket
- The circular dependency detection graph construction (from PH6-T07) — build the proposed dependency edges using `newDependsOnIds`
- The TicketDependency replacement logic — remove old dependencies and insert new ones based on `newDependsOnIds`

This ensures update operations benefit from the same robust parsing as create operations, maintaining consistency across the service layer.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 4: Handle String-Based Input for MCP Tools

- Step 4. Add an overloaded version of `ParseDependsOnIds` that accepts a raw comma-separated string input. This overload is designed to support MCP tool parameters and any future callers that may send dependency IDs as a formatted string rather than a typed list:

```csharp
/// <summary>
/// Parses a comma-separated string of ticket IDs into a validated list.
/// Handles trailing commas, multiple spaces, leading/trailing whitespace, and empty strings.
/// Examples: "123," → [123], " 123 , 456 " → [123, 456], "" → []
/// </summary>
private static List<int> ParseDependsOnIds(string? dependsOnString)
{
    if (string.IsNullOrWhiteSpace(dependsOnString))
    {
        return new List<int>();
    }

    var ids = dependsOnString
        .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
        .Select(part => int.TryParse(part, out var id) ? id : 0)
        .Where(id => id > 0)
        .Distinct()
        .OrderBy(id => id)
        .ToList();

    return ids;
}
```

This overload handles the specific edge cases mentioned in SDS section 3:
- **Trailing commas:** `"123,"` splits to `["123", ""]`, and `RemoveEmptyEntries` filters the empty part, resulting in `[123]`
- **Multiple spaces:** `"123,  456"` — `TrimEntries` removes surrounding whitespace from each segment before parsing
- **Leading/trailing whitespace:** `" 123 , 456 "` is trimmed by both `Split` and `TrimEntries`, producing `[123, 456]`
- **Empty strings:** `""` or `"   "` returns an empty list via the null/whitespace guard at the top

The `int.TryParse` with fallback to `0` ensures that non-numeric segments (e.g., letters) are silently filtered out rather than throwing exceptions. Combined with `.Where(id => id > 0)`, this rejects both invalid and non-positive values gracefully.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 5: Verify Build and Interface Compliance

- Step 5. Confirm that the changes to [`TicketService`](SimpleTicketSystem.Api/Services/TicketService.cs) compile cleanly against the existing interface contract in [`ITicketService`](SimpleTicketSystem.Api/Services/ITicketService.cs). The public method signatures remain unchanged — `ParseDependsOnIds` is a private helper, so it does not affect the interface. Build the project:

```bash
dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj
```

Verify that:
- Both overloads of `ParseDependsOnIds` compile without errors
- The `CreateTicketAsync` and `UpdateTicketAsync` methods still implement their interface declarations correctly
- No existing using directives need to be added (the parsing logic uses only standard library types)
- The project builds with zero warnings and zero errors

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api, setup-dotnet-project

## Verification

- Verification Step 1. Build the API project and confirm zero compilation errors by running `dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj`
- Verification Step 2. Inspect [`TicketService`](SimpleTicketSystem.Api/Services/TicketService.cs) to confirm: (a) `ParseDependsOnIds` has two overloads — one for `List<int>?` and one for `string?`, (b) both methods filter non-positive IDs, remove duplicates, and return sorted results, (c) `CreateTicketAsync` calls the parser at method entry before any validation or DB operations, (d) `UpdateTicketAsync` does the same
- Verification Step 3. Test the string parser overload directly: verify that `"123,"` parses to `[123]`, `" 123 , 456 "` parses to `[123, 456]`, and `""` or `"   "` parse to an empty list
- Verification Step 4. Test the integer list parser: verify that `null` returns an empty list, `[0, -1, 5, 5, 3]` parses to `[3, 5]` (filtering non-positive and removing duplicates)
- Verification Step 5. If PH6-T13 (DI registration) and PH7-T05 (POST endpoint) are complete, start the API via AppHost (`dotnet run --project SimpleTicketSystem.AppHost`) and create a ticket with `DependsOnIds: [1, 1, -2, 0]` — verify that only valid ID `1` is used as a dependency, with no errors or exceptions

## Depends On
PH6-T04 (CreateTicketAsync dependency validation), PH6-T11 (SearchAsync — establishes the last service method before this parsing utility is added; ensures all core service methods are in place for integration)

## References
- [SDS Section 3 - Service Layer Business Rules](system_design_specification.md#3-building-blocks) — Robust DependsOn parsing requirements specifying trailing commas, multiple spaces, leading/trailing whitespace, and empty string handling
- [SDS Section 8.2 - Schema Design](system_design_specification.md#82-schema-design) — Empty arrays (not null references) convention for dependency collections
- [System Design Specification - TicketDependency Entity](system_design_specification.md#42-ticketdependency-entity) — Junction table entity with composite key; SourceTicketId must not equal TargetTicketId per CHECK constraint

- Consideration: The parser silently filters invalid entries rather than throwing exceptions. This is intentional — the goal is to be lenient on input and reject only at the validation stage (e.g., when a parsed ID references a non-existent ticket). Throwing during parsing would conflate format errors with business logic errors, making error messages less actionable for callers.
- Consideration: The string-based overload (`ParseDependsOnIds(string?)`) is not currently called by any existing code path since DTOs use `List<int>?`. It is added as a forward-compatible utility for MCP tools (PH8-Txx) that may receive raw comma-separated strings from AI agents, and for any future API changes that accept dependency IDs as formatted text.
- Evaluation: Using `Split` with `StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries` provides the most concise and readable parsing approach compared to regex-based alternatives. This is available in .NET 10 and handles all documented edge cases in a single expression without manual loop logic.

## Technology
C#, .NET 10, ASP.NET Core Minimal API, Entity Framework Core, SQLite, LINQ, Clean Architecture
