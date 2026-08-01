using Microsoft.Extensions.DependencyInjection;
using Scalar.Aspire;
using SimpleTicketSystem.AppHost.Config;
using SimpleTicketSystem.AppHost.Services;

var t_Builder = DistributedApplication.CreateBuilder(args);

var t_DatabasePathParam = t_Builder.AddParameter("DatabasePath");

var t_Api = t_Builder.AddProject<Projects.SimpleTicketSystem_Api>("api")
    .WithHttpEndpoint(name: "https", port: null)
    .WithOtlpExporter(OtlpProtocol.HttpProtobuf)
    .WithHttpHealthCheck("/health")
    .WithEnvironment("DatabasePath", t_DatabasePathParam);

var t_Scalar = t_Builder.AddScalarApiReference(Options =>
{
    Options
        .PreferHttpsEndpoint()
        .AllowSelfSignedCertificates();
});

t_Scalar.WithApiReference(t_Api);

var t_Frontend = t_Builder.AddBlazorWasmProject<Projects.SimpleTicketSystem_Frontend>("frontend")
    .WithReference(t_Api);

t_Builder.AddBlazorGateway("gateway")
    .WithExternalHttpEndpoints()
    .WithOtlpExporter(OtlpProtocol.HttpProtobuf)
    .WithBlazorClientApp(t_Frontend);

t_Builder.Services.Configure<BackupConfig>(t_Builder.Configuration.GetSection("Backup"));
t_Builder.Services.AddHostedService<BackupService>();

t_Builder.Build().Run();
