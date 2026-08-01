# SimpleTicketSystem

> **WARNING — Not a Production System**
>
> This project is strictly a test/learning project. It has not been security audited, load tested, or hardened for production use. Do not deploy this system in any production environment.

## Description

The Simple Ticket System is a lightweight ticket management application designed to integrate with AI agents via the [Model Context Protocol (MCP)](https://modelcontextprotocol.io/). It provides RESTful API endpoints for CRUD operations on tickets, a Blazor WebAssembly frontend for human interaction, and an MCP server for AI agent integration.

Built on .NET 10 with ASP.NET Core Minimal APIs, EF Core + SQLite, and Aspire-compatible hosting, this system demonstrates modern full-stack development practices in C#.

## Features

- **Ticket Management** — Create, read, update, and delete tickets with implementation and validation steps
- **Dependency Tracking** — Define ticket-to-ticket dependencies with circular dependency detection
- **Status Workflow** — Configurable status transitions defined in `appsettings.json`
- **MCP Integration** — AI agents can interact with the system via MCP streamable HTTP transport at `/mcp`
- **Blazor WASM Frontend** — Responsive web UI built with MudBlazor components
- **Telemetry** — OpenTelemetry integration for logs, metrics, and distributed traces via Aspire Dashboard
- **Docker Support** — Containerized deployment with Docker Compose or individual images

## Getting Started

### Prerequisites

- [Docker](https://www.docker.com/) / [Podman](https://podman.io/) installed and running
- At least 2 GB of free disk space for image builds

### Option A: Docker Compose (Recommended)

Build and run the entire system with a single command:

```bash
docker compose up --build -d
```

This starts both services:

| Service    | Local URL                  | Description                |
|------------|----------------------------|----------------------------|
| `frontend` | http://localhost/frontend  | Blazor WebAssembly UI      |
| `api`      | http://localhost:8080      | REST API                   |
|            | http://localhost:8080/mcp  | MCP Server (streamable HTTP) |

### Option B: Individual Docker Images

Build and run each service independently:

```bash
# Build the API image
docker build -f SimpleTicketSystem.Api/Dockerfile -t simpleticket-api .

# Run the API container
docker run -d -p 8080:8080 --name ticket-api simpleticket-api

# Build the Frontend image
docker build -f SimpleTicketSystem.Frontend/Dockerfile \
  --build-arg ApiBaseUrl=http://localhost:8080 \
  -t simpleticket-frontend ./SimpleTicketSystem.Frontend

# Run the Frontend container
docker run -d -p 80:80 --name ticket-frontend --depends-on=ticket-api simpleticket-frontend
```

### Stopping the System

```bash
# Docker Compose
docker compose down

# Individual containers
docker stop ticket-frontend ticket-api && docker rm ticket-frontend ticket-api
```

## Disclaimers

### AI-Generated Code

This project was **entirely written by AI** based on the system design specification. No code was authored manually. The implementation was driven by a local AI model (**Qwen 3.6 27B**) with only minimal human prompting to guide direction and correct course.

### Tracer Bullet Project

This project is intended solely as a tracer bullet — a proof-of-concept to evaluate the capabilities of a custom AI coding agent. It should **NOT** be used in production or relied upon for any real-world workload.

### Code Style

This project follows a personal code style that deviates from conventional C# norms in certain areas (naming conventions, file organization, etc.). These deviations are intentional and reflect the author's preferred workflow when working with AI-assisted development.

## License

[MIT](https://opensource.org/licenses/MIT)
