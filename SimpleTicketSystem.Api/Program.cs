using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using ModelContextProtocol.AspNetCore;
using Microsoft.AspNetCore.Routing;
using SimpleTicketSystem.Api.Config;
using SimpleTicketSystem.Api.Data;
using SimpleTicketSystem.Api.Services;
using SimpleTicketSystem.ServiceDefaults;
using SimpleTicketSystem.Api.Helpers;

var t_Builder = WebApplication.CreateBuilder(args);

// Configure ServiceDefaults (OpenTelemetry, health checks, resilience)
t_Builder.AddServiceDefaults();

// Resolve absolute path for SQLite database to work regardless of working directory
string t_DbPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "AppData", "tickets.db");
t_Builder.Configuration.GetSection("ConnectionStrings:DefaultConnection").Value = $"Data Source={t_DbPath}";

// Ensure AppData directory exists before any database access
string t_AppDataPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "AppData");
Directory.CreateDirectory(t_AppDataPath);

// Add services to the container.
t_Builder.Services.AddControllers();

// Register global ProblemDetails support for consistent error responses
t_Builder.Services.AddProblemDetails(Options =>
{
    // Customize auto-generated problem details to include trace ID for debugging
    Options.CustomizeProblemDetails = Context =>
    {
        Context.ProblemDetails.Extensions["traceId"] = System.Diagnostics.Activity.Current?.TraceId.ToString();
    };
});

// Register CORS services with permissive policy for cross-origin frontend access
t_Builder.Services.AddCors(Options =>
{
    Options.AddPolicy("AllowAllOrigins", Policy =>
    {
        Policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

t_Builder.Services.AddOpenApi();

// Register MCP Server with streamable HTTP transport and auto-discover tools from this assembly
t_Builder.Services.AddMcpServer()
    .WithHttpTransport()
    .WithToolsFromAssembly();

// Configure Swagger/OpenAPI documentation
string t_XmlCommentFilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "SimpleTicketSystem.Api.xml");

t_Builder.Services.AddSwaggerGen(C =>
{
    C.IncludeXmlComments(t_XmlCommentFilePath);
});
t_Builder.Services.Configure<TicketWorkflowConfig>(t_Builder.Configuration.GetSection("TicketWorkflow"));
t_Builder.Services.Configure<BackupConfig>(t_Builder.Configuration.GetSection("Backup"));

string t_ConnectionString = t_Builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

t_Builder.Services.AddDbContext<AppDbContext>(Options =>
    Options.UseSqlite(t_ConnectionString));

// Register TicketService with scoped lifetime (one instance per HTTP request)
t_Builder.Services.AddScoped<ITicketService, TicketService>();

var t_App = t_Builder.Build();

// Security check: warn if bound to public addresses (no auth in this system)
var t_SecurityLogger = t_App.Services.GetRequiredService<ILogger<Program>>();
SecurityCheckHelper.CheckBindingSecurity(t_Builder.Configuration, t_SecurityLogger);

// Configure the HTTP request pipeline.
// Note: UseHttpsRedirection removed to allow MCP clients (Roo Code) to connect via plain HTTP
// without self-signed certificate issues during local development.

// Global exception handler: converts unhandled exceptions to ProblemDetails JSON
if (!t_App.Environment.IsDevelopment())
{
    t_App.UseExceptionHandler();
}
else
{
    // In development, show detailed error page for debugging
    t_App.UseDeveloperExceptionPage();
    t_App.MapOpenApi();
    t_App.UseSwagger();
    t_App.UseSwaggerUI();
}

// Enable CORS — must be after routing/exception handling but before endpoint mapping
t_App.UseCors("AllowAllOrigins");

// Map MCP endpoint at /mcp with explicit route name for isolation from REST API routes
t_App.MapMcp("/mcp").WithMetadata(new RouteNameMetadata("MCP"));

t_App.MapControllers();

using (var t_ServiceScope = t_App.Services.CreateScope())
{
    var t_Context = t_ServiceScope.ServiceProvider.GetRequiredService<AppDbContext>();
    t_Context.Database.EnsureCreated();
}

// Map health check and aliveness endpoints for Aspire monitoring
t_App.MapDefaultEndpoints();

t_App.Run();
