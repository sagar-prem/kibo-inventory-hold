# Multi-stage Dockerfile for the InventoryHold WebApi
# Build context expected: the repository root (so that /src is accessible).

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY src/InventoryHold.Contracts/InventoryHold.Contracts.csproj      InventoryHold.Contracts/
COPY src/InventoryHold.Domain/InventoryHold.Domain.csproj            InventoryHold.Domain/
COPY src/InventoryHold.Infrastructure/InventoryHold.Infrastructure.csproj InventoryHold.Infrastructure/
COPY src/InventoryHold.WebApi/InventoryHold.WebApi.csproj            InventoryHold.WebApi/

RUN dotnet restore InventoryHold.WebApi/InventoryHold.WebApi.csproj

COPY src/InventoryHold.Contracts/      InventoryHold.Contracts/
COPY src/InventoryHold.Domain/         InventoryHold.Domain/
COPY src/InventoryHold.Infrastructure/ InventoryHold.Infrastructure/
COPY src/InventoryHold.WebApi/         InventoryHold.WebApi/

RUN dotnet publish InventoryHold.WebApi/InventoryHold.WebApi.csproj \
    -c Release \
    -o /app/publish \
    --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish ./

ENV ASPNETCORE_URLS=http://+:8080 \
    ASPNETCORE_ENVIRONMENT=Production \
    DOTNET_RUNNING_IN_CONTAINER=true

EXPOSE 8080

ENTRYPOINT ["dotnet", "InventoryHold.WebApi.dll"]
