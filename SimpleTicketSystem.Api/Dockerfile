FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ["SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj", "SimpleTicketSystem.Api/"]
COPY ["SimpleTicketSystem.ServiceDefaults/SimpleTicketSystem.ServiceDefaults.csproj", "SimpleTicketSystem.ServiceDefaults/"]
RUN dotnet restore "SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj"
COPY . .
WORKDIR "/src/SimpleTicketSystem.Api"
RUN dotnet build "SimpleTicketSystem.Api.csproj" -c Release --output /app/build
RUN dotnet publish "SimpleTicketSystem.Api.csproj" -c Release --output /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "SimpleTicketSystem.Api.dll"]
