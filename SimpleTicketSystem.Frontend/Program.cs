using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using MudBlazor.Services;
using SimpleTicketSystem.Frontend;
using SimpleTicketSystem.Frontend.Services;

var t_Builder = WebAssemblyHostBuilder.CreateDefault(args);

// Required on .NET 10 for environment variable injection from Aspire gateway
t_Builder.Configuration.AddEnvironmentVariables();

t_Builder.RootComponents.Add<App>("#app");
t_Builder.RootComponents.Add<HeadOutlet>("head::after");

// Register service discovery so https+http:// URIs are resolved at runtime by the Blazor Gateway
t_Builder.Services.AddServiceDiscovery();

t_Builder.Services.AddScoped<ApiErrorInterceptor>();

t_Builder.Services.AddHttpClient("Api", Client =>
{
    var t_ApiUrl = Environment.GetEnvironmentVariable("ApiBaseUrl")
        ?? t_Builder.Configuration["ApiBaseUrl"]
        ?? throw new InvalidOperationException("ApiBaseUrl is not configured.");
    Client.BaseAddress = new Uri(t_ApiUrl);
})
.AddServiceDiscovery()
.AddHttpMessageHandler<ApiErrorInterceptor>();

t_Builder.Services.AddScoped<ITicketApiClient, TicketApiClient>();
t_Builder.Services.AddSingleton<IAppStateService, AppStateService>();

t_Builder.Services.AddMudServices();
t_Builder.Services.AddScoped<NotificationHelper>();
t_Builder.Services.AddScoped<LoadingStateService>();

await t_Builder.Build().RunAsync();
