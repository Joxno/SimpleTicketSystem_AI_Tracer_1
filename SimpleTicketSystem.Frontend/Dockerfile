# Build stage
FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:10.0-noble AS build
WORKDIR /source

RUN apt update \
    && apt install -y python3 \
    && dotnet workload install wasm-tools

COPY . .
RUN dotnet publish SimpleTicketSystem.Frontend.csproj --output /app

# Runtime stage
FROM nginx:latest
ARG ApiBaseUrl=http://localhost:8080
COPY --from=build /app/wwwroot/ /usr/share/nginx/html/
COPY nginx.conf /etc/nginx/nginx.conf

# Override appsettings files with Docker-specific API URL, since Blazor WASM runs in the browser and cannot read container environment variables. Also remove pre-compressed variants that nginx would serve instead.
RUN echo "{\"ApiBaseUrl\":\"${ApiBaseUrl}\"}" > /usr/share/nginx/html/appsettings.json \
    && echo "{\"ApiBaseUrl\":\"${ApiBaseUrl}\"}" > /usr/share/nginx/html/appsettings.Development.json \
    && rm -f /usr/share/nginx/html/appsettings.json.br /usr/share/nginx/html/appsettings.json.gz \
    && rm -f /usr/share/nginx/html/appsettings.Development.json.br /usr/share/nginx/html/appsettings.Development.json.gz
