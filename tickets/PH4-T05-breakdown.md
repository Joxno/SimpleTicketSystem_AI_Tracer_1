# Configure Value Generators for Audit Fields

## Ticket ID
PH4-T05

## Ticket Title
Configure EF Core Value Generators for CreatedAt and UpdatedAt Audit Timestamps

## Description & Scope

Add automatic timestamp management to the `AppDbContext` so that `CreatedAt` is set when a new ticket is inserted, and `UpdatedAt` is refreshed on every modification. This ensures audit fields are always populated correctly without requiring manual assignment in service-layer code. The implementation uses EF Core's `SaveChanges`/`SaveChangesAsync` override pattern combined with value generator configuration for `CreatedAt`.

**In Scope:**
- Override `SaveChanges` and `SaveChangesAsync` in `AppDbContext` to auto-populate audit timestamps
- Configure `CreatedAt` value generation using EF Core fluent API (`HasDefaultValueSql`) as a database-level fallback
- Set `CreatedAt = DateTimeOffset.UtcNow` for entities in the `Added` state
- Set `UpdatedAt = DateTimeOffset.UtcNow` for entities in both `Added` and `Modified` states
- Verify that new tickets receive both timestamps and updates refresh `UpdatedAt`

**Out of Scope:**
- Configuring TPH discriminator for steps (covered by PH4-T03)
- Configuring ticket relationships via fluent API (covered by PH4-T04)
- Configuring indexes via fluent API (covered by PH4-T06)
- Creating initial EF Core migration (covered by PH4-T07)
- Registering DbContext in Program.cs (covered by PH4-T08)

## Implementation Steps

### Phase 1: Configure CreatedAt Value Generator in OnModelCreating

- Step 1. Open the file `SimpleTicketSystem.Api/Data/AppDbContext.cs` and locate the `OnModelCreating` override method where relationship configuration was added in PH4-T03 and PH4-T04.
- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

- Step 2. Inside `OnModelCreating` in `SimpleTicketSystem.Api/Data/AppDbContext.cs`, add fluent API configuration for the `CreatedAt` property to use a database default value. This provides a fallback so that even if the SaveChanges override is bypassed (e.g., raw SQL), SQLite will still populate the column:
  ```csharp
  modelBuilder.Entity<Ticket>()
      .Property(t => t.CreatedAt)
      .HasDefaultValueSql("CURRENT_TIMESTAMP");
  ```
  This configures SQLite to use its `CURRENT_TIMESTAMP` function as the default when no explicit value is provided for `CreatedAt`.
- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 2: Override SaveChanges for Audit Timestamp Management

- Step 3. In `SimpleTicketSystem.Api/Data/AppDbContext.cs`, add a `SaveChanges` override that intercepts entity entries before they are persisted. For each entry of type `Ticket`, check the entity state and set the appropriate timestamps:
  ```csharp
  public override int SaveChanges()
  {
      UpdateAuditTimestamps();
      return base.SaveChanges();
  }
  ```
- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

- Step 4. In `SimpleTicketSystem.Api/Data/AppDbContext.cs`, add a `SaveChangesAsync` override that mirrors the synchronous version for async compatibility:
  ```csharp
  public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
  {
      UpdateAuditTimestamps();
      return base.SaveChangesAsync(cancellationToken);
  }
  ```
- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 3: Implement the UpdateAuditTimestamps Helper Method

- Step 5. In `SimpleTicketSystem.Api/Data/AppDbContext.cs`, add a private helper method `UpdateAuditTimestamps()` that iterates over all changed entity entries and sets timestamps for `Ticket` entities based on their state:
  ```csharp
  private void UpdateAuditTimestamps()
  {
      var now = DateTimeOffset.UtcNow;
      var entries = ChangeTracker.Entries<Ticket>()
          .Where(e => e.State == EntityState.Added || e.State == EntityState.Modified);

      foreach (var entry in entries)
      {
          entry.Entity.UpdatedAt = now;

          if (entry.State == EntityState.Added)
          {
              entry.Entity.CreatedAt = now;
          }
      }
  }
  ```
  This method ensures `CreatedAt` is only set once on insert, while `UpdatedAt` is refreshed on both insert and update operations. Using `DateTimeOffset.UtcNow` provides consistent UTC timestamps across the application.
- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 4: Verify OnModelCreating Method Structure

- Step 6. Review the complete `OnModelCreating` method in `SimpleTicketSystem.Api/Data/AppDbContext.cs` to confirm it contains all configuration added so far: (a) TPH discriminator for steps from PH4-T03, (b) relationship configuration from PH4-T04, and (c) CreatedAt default value configuration from this ticket. Ensure the method is well-organized with clear separation between each configuration block.
- Relevant Skills: csharp-code-style

### Phase 5: Build Verification

- Step 7. Run the command `dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` from the project root directory and confirm zero compilation errors. The updated AppDbContext with SaveChanges overrides and value generator configuration should compile cleanly against the existing model classes in `SimpleTicketSystem.Api/Models/`.
- Relevant Skills: csharp-code-style, setup-dotnet-project

## Verification

- Verification Step 1. Run `dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` and confirm zero compilation errors and zero warnings related to missing references or unresolved types in the SaveChanges overrides and value generator configuration.
- Verification Step 2. Inspect the file `SimpleTicketSystem.Api/Data/AppDbContext.cs` and verify it contains: (a) `SaveChanges` override calling `UpdateAuditTimestamps()` before `base.SaveChanges()`, (b) `SaveChangesAsync` override with identical logic, (c) private `UpdateAuditTimestamps()` method that sets `CreatedAt` for Added entities and `UpdatedAt` for both Added and Modified entities, and (d) `HasDefaultValueSql("CURRENT_TIMESTAMP")` configuration on the CreatedAt property in OnModelCreating.
- Verification Step 3. Verify that the `Ticket` entity class in `SimpleTicketSystem.Api/Models/Ticket.cs` has both `CreatedAt` and `UpdatedAt` properties of type `DateTimeOffset`, confirming they are compatible with the timestamp assignment logic in the SaveChanges override.

## Depends On
PH4-T04 (Configure Ticket Relationships — relationship configuration must be in place before adding value generator configuration to the same `OnModelCreating` method)

## References
- [Microsoft Learn - Generated Values](https://learn.microsoft.com/ef/core/modeling/generated-properties#date-time-value-generation) - Official documentation for configuring date/time value generation including creation timestamps and update timestamps using default values, triggers, or SaveChanges overrides.
- [Microsoft Learn - Basic SaveChanges](https://learn.microsoft.com/ef/core/saving/basic) - Documentation on overriding SaveChanges for custom behavior like audit field management.
- [System Design Specification - Section 4.1: Ticket Entity](system_design_specification.md#ticket-entity) - Defines CreatedAt and UpdatedAt as required audit timestamp fields on the Ticket entity.
- Consideration: The SaveChanges override approach is preferred over EF Core value generators alone for `UpdatedAt` because value generators typically only fire on insert, not update. A SaveChanges override can handle both insert and update scenarios in a single, centralized location. The database default (`CURRENT_TIMESTAMP`) on CreatedAt serves as a safety net in case the context is bypassed.
- Consideration: Using `DateTimeOffset.UtcNow` ensures all timestamps are stored in UTC, which is important for consistency across time zones and avoids issues with daylight saving time transitions. Storing local time would create ambiguity when reading data from different environments.
- Evaluation: Two approaches were considered for audit timestamp management: (1) EF Core value generators configured via fluent API, and (2) SaveChanges override. Value generators alone cannot reliably update `UpdatedAt` on every modification because they only apply during insert operations. The SaveChanges override approach handles both CreatedAt and UpdatedAt correctly across all CRUD operations in a single location, making it the preferred choice for this use case.

## Technology
C#, .NET 10, Entity Framework Core, SQLite, ASP.NET Core Minimal API
