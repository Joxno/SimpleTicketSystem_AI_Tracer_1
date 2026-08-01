# Dockerise the API Project

## Ticket ID
PH16-T02

## Ticket Title
Dockerise SimpleTicketSystem.Api for containerized deployment

## Description & Scope
Create a production-ready Dockerfile and supporting configuration to containerize the `SimpleTicketSystem.Api` project. The API is a .NET 10.0 ASP.NET Core Web API that uses SQLite for data storage, MCP (Model Context Protocol) tools, OpenTelemetry telemetry via ServiceDefaults, and health checks.

The Dockerfile will use a multi-stage build to produce a minimal runtime image. The container must expose the correct HTTP port, handle SQLite database persistence via volume mounts, and be compatible with Azure Aspire's container hosting model.

Out of scope: Creating docker-compose files, Kubernetes manifests, or CI/CD pipeline integration. This ticket focuses solely on making the API buildable and runnable as a Docker image.

## Implementation Steps

### Phase 1: Create Dockerfile with Multi-Stage Build

- Step 1. Create file `SimpleTicketSystem.Api/Dockerfile` in the root of the API project directory.
- Relevant Skills: setup-dotnet-project, csharp-code-style

- Step 2. Define the first stage (base) using the ASP.NET Core runtime image for .NET 10.0:
  ```dockerfile
  # syntax=docker/dockerfile:1
  # Stage 1: Base runtime image
  FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
  WORKDIR /app
  EXPOSE 8080
  EXPOSE 8081
  ```
  Use ports 8080 (HTTP) and 8081 (HTTPS) as these are the default non-privileged ports in .NET container images. The `EXPOSE` directive documents intended ports for documentation and tooling.

- Step 3. Add an environment variable for the ASP.NET Core URLs to bind to both HTTP ports:
  ```dockerfile
  ENV ASPNETCORE_URLS=http://+:8080;https://+:8081
  ```

- Step 4. Define the second stage (build) using the .NET SDK image:
  ```dockerfile
  # Stage 2: Build stage with full SDK
  FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
  WORKDIR /src
  ```

- Step 5. Add copy instructions for project files and restore dependencies (in order of least volatile first for layer caching):
  ```dockerfile
  COPY ["SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj", "SimpleTicketSystem.Api/"]
  COPY ["SimpleTicketSystem.ServiceDefaults/SimpleTicketSystem.ServiceDefaults.csproj", "SimpleTicketSystem.ServiceDefaults/"]
  RUN dotnet restore "SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj"
  ```

- Step 6. Copy all source files and publish the application in Release mode:
  ```dockerfile
  COPY . .
  WORKDIR "/src/SimpleTicketSystem.Api"
  RUN dotnet build "SimpleTicketSystem.Api.csproj" -c Release --output /app/build
  RUN dotnet publish "SimpleTicketSystem.Api.csproj" -c Release --output /app/publish /p:UseAppHost=false
  ```

- Step 7. Define the final runtime stage copying only published artifacts:
  ```dockerfile
  # Stage 3: Final runtime image
  FROM base AS final
  WORKDIR /app
  COPY --from=build /app/publish .
  ```

- Step 8. Set the entrypoint to run the application:
  ```dockerfile
  ENTRYPOINT ["dotnet", "SimpleTicketSystem.Api.dll"]
  ```

### Phase 2: Create Docker Ignore File

- Step 9. Create file `SimpleTicketSystem.Api/.dockerignore` to exclude unnecessary files from the build context, reducing image size and build time. Include the following patterns:
  ```
  bin/
  obj/
  .git/
  .vs/
  *.md
  .vscode/
  AppData/
  ```
  The `AppData/` directory must be excluded because SQLite database files should not be baked into the image; they will be provided via volume mounts at runtime.

### Phase 3: Update Launch Settings for Docker Development

- Step 10. In `SimpleTicketSystem.Api/Properties/launchSettings.json`, add a Docker launch profile alongside the existing HTTP and HTTPS profiles:
  ```json
  "Docker": {
    "commandName": "Docker",
    "launchBrowser": true,
    "launchUrl": "{Scheme}://{ServiceHost}:{ServicePort}",
    "environmentVariables": {
      "ASPNETCORE_ENVIRONMENT": "Development"
    }
  }
  ```

### Phase 4: Verify Docker Build and Runtime

- Step 11. From the solution root directory, build the Docker image using:
  ```bash
  docker build -f SimpleTicketSystem.Api/Dockerfile -t simpleticket-api:latest .
  ```

- Step 12. Run the container with a volume mount for SQLite data persistence and verify it starts correctly:
  ```bash
  docker run -d --name ticket-api -p 8080:8080 -v ticket-data:/app/AppData simpleticket-api:latest
  ```

- Step 13. Verify the health check endpoint responds by hitting `http://localhost:8080/health` and confirming a healthy response.

## Verification

- Verification Step 1. Confirm that `SimpleTicketSystem.Api/Dockerfile` exists with a valid multi-stage build structure (base, build, final stages).
- Verification Step 2. Run `docker build -f SimpleTicketSystem.Api/Dockerfile -t simpleticket-api:test .` from the solution root and confirm zero build errors.
- Verification Step 3. Check image size with `docker images simpleticket-api:test` and verify it is under 300MB (runtime-only image without SDK).
- Verification Step 4. Run the container with `docker run -d --name ticket-api-test -p 8080:8080 simpleticket-api:test` and confirm the process starts without errors via `docker logs ticket-api-test`.
- Verification Step 5. Hit the health check endpoint at `http://localhost:8080/health` and verify a successful HTTP 200 response.
- Verification Step 6. Verify that the SQLite database is created inside the container at `/app/AppData/tickets.db` by executing `docker exec ticket-api-test ls /app/AppData`.

## Depends On
None

## References
- [Microsoft: Containerize a .NET app](https://learn.microsoft.com/dotnet/core/docker/build-container) - Official tutorial for creating Dockerfiles for .NET applications
- [Microsoft: Building Docker Images for ASP.NET Core Applications](https://learn.microsoft.com/aspnet/core/host-and-deploy/docker/building-net-docker-images) - Best practices for ASP.NET Core container images
- [Docker multi-stage builds](https://docs.docker.com/build/building/multi-stage/) - Documentation on optimizing image size with multi-stage builds
- Consideration: The API uses SQLite with `AppData` directory relative to `AppDomain.CurrentDomain.BaseDirectory`. In the container, this resolves to `/app/AppData`. Data persistence requires a volume mount at runtime; do not bake database files into the image.
- Consideration: The MCP endpoint is mapped at `/mcp`. Ensure this route remains accessible on the exposed HTTP port in the container.
- Evaluation: Using `mcr.microsoft.com/dotnet/aspnet:10.0` as the base image rather than `dotnet/runtime:10.0` because the ASP.NET image includes Kestrel and additional web server optimizations preconfigured for port 80 binding.

## Technology
C#, .NET 10, ASP.NET Core, Docker, Multi-stage Build, SQLite, Azure Aspire
