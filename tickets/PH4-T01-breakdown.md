# Add EF Core SQLite NuGet Packages

## Ticket ID
PH4-T01

## Ticket Title
Add EF Core SQLite Provider and Design-Time Packages to Api Project

## Description & Scope

Add the required Entity Framework Core SQLite database provider package (`Microsoft.EntityFrameworkCore.Sqlite`) and the design-time tools package (`Microsoft.EntityFrameworkCore.Design`) to the `SimpleTicketSystem.Api` project. These packages enable EF Core to interact with a SQLite database and provide the tooling needed for migration generation (`dotnet ef migrations add`).

**In Scope:**
- Add `Microsoft.EntityFrameworkCore.Sqlite` NuGet package to the Api project via CLI
- Add `Microsoft.EntityFrameworkCore.Design` NuGet package (design-time tools) to the Api project via CLI
- Verify packages restore successfully without version conflicts
- Confirm EF Core tooling is available by running a basic `dotnet ef` command

**Out of Scope:**
- Creating AppDbContext (covered by PH4-T02)
- Configuring TPH discriminator for steps (covered by PH4-T03)
- Configuring ticket relationships via fluent API (covered by PH4-T04)
- Creating initial migration (covered by PH4-T07)
- Registering DbContext in Program.cs (covered by PH4-T08)

## Implementation Steps

### Phase 1: Add EF Core SQLite Provider Package

- Step 1. Open a terminal and navigate to the project root directory `g:/AI_Projects/SimpleTicketSystem`. Run the command `dotnet add SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj package Microsoft.EntityFrameworkCore.Sqlite` to add the SQLite database provider package. This package includes EF Core base functionality, relational database support, and the SQLite-specific provider as transitive dependencies.
- Relevant Skills: setup-dotnet-project, dotnet-library-guidelines

### Phase 2: Add Design-Time Tools Package

- Step 2. Run the command `dotnet add SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj package Microsoft.EntityFrameworkCore.Design` to add the design-time tools package required for EF Core CLI commands like `dotnet ef migrations add`. This package is only needed at design time and does not affect runtime behavior.
- Relevant Skills: setup-dotnet-project, dotnet-library-guidelines

### Phase 3: Verify Package Restoration

- Step 3. Run the command `dotnet restore SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` to restore all NuGet package dependencies including the newly added EF Core packages. Confirm that restoration completes without errors or version conflicts.
- Relevant Skills: setup-dotnet-project

### Phase 4: Verify Package References in Project File

- Step 4. Inspect `SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` and confirm that both `<PackageReference Include="Microsoft.EntityFrameworkCore.Sqlite" .../>` and `<PackageReference Include="Microsoft.EntityFrameworkCore.Design" .../>` entries are present in the ItemGroup section of the project file.
- Relevant Skills: setup-dotnet-project

### Phase 5: Verify EF Core CLI Tooling Availability

- Step 5. Run the command `dotnet ef --version` from the directory `SimpleTicketSystem.Api/` to verify that the EF Core CLI tooling is available and functional after adding the design-time package. A valid version number should be printed without errors.
- Relevant Skills: setup-dotnet-project

### Phase 6: Build Verification

- Step 6. Run the command `dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` and confirm zero compilation errors. The project should build successfully with the new packages, even though no EF Core code has been written yet.
- Relevant Skills: setup-dotnet-project, csharp-code-style

## Verification

- Verification Step 1. Run `dotnet list SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj package` and confirm that both `Microsoft.EntityFrameworkCore.Sqlite` and `Microsoft.EntityFrameworkCore.Design` appear in the package reference list with matching version numbers compatible with .NET 10 (EF Core 10.x).
- Verification Step 2. Run `dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` and confirm zero compilation errors and zero warnings related to package conflicts or missing dependencies.
- Verification Step 3. Run `dotnet ef --version` from the `SimpleTicketSystem.Api/` directory and confirm it outputs a valid EF Core version number without errors, proving that design-time tooling is properly installed.

## Depends On
PH3-T09 (Create StepRequestDto — all domain models and DTOs must be defined before adding data access packages)

## References
- [Microsoft Learn - SQLite EF Core Database Provider](https://learn.microsoft.com/ef/core/providers/sqlite/) - Official documentation for the SQLite provider, including installation instructions and limitations.
- [Microsoft Learn - EF Core NuGet Packages](https://learn.microsoft.com/ef/core/what-is-new/nuget-packages) - Complete list of EF Core packages; explains that `Microsoft.EntityFrameworkCore.Sqlite` brings in base and relational packages as dependencies.
- [System Design Specification - Section 8: Data Access Layer](system_design_specification.md#data-access-layer) - Describes SQLite with WAL mode, TPH inheritance for steps, and EF Core usage in the system design.
- Consideration: The `Microsoft.EntityFrameworkCore.Design` package is a design-time only dependency. It should not be required at runtime. If deploying as a published app, consider marking it as `<PrivateAssets="all"` or using a separate tools project to avoid bloating the deployment.
- Evaluation: Using `Microsoft.EntityFrameworkCore.Sqlite` (not the lighter `Microsoft.EntityFrameworkCore.Sqlite.Core`) ensures native SQLite dependencies are included automatically, simplifying cross-platform deployment. The full package is appropriate for this project given the small number of users (< 100 concurrent) and zero operational overhead requirement stated in SDS design decision #2.

## Technology
C#, .NET 10, Entity Framework Core, SQLite, NuGet Packages, ASP.NET Core Minimal API
