# ── Build Stage ─────────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /app

# Copy project files for optimal layer caching
COPY src/FixMyCampus.Domain/FixMyCampus.Domain.csproj src/FixMyCampus.Domain/
COPY src/FixMyCampus.Application/FixMyCampus.Application.csproj src/FixMyCampus.Application/
COPY src/FixMyCampus.Infrastructure/FixMyCampus.Infrastructure.csproj src/FixMyCampus.Infrastructure/
COPY src/FixMyCampus.Api/FixMyCampus.Api.csproj src/FixMyCampus.Api/

RUN dotnet restore src/FixMyCampus.Api/FixMyCampus.Api.csproj

# Copy application source code and publish
COPY src/ src/
RUN dotnet publish src/FixMyCampus.Api/FixMyCampus.Api.csproj -c Release -o /out /p:UseSharedCompilation=false

# ── Runtime Stage ───────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /out ./

# Render dynamically binds port 10000 by default
ENV ASPNETCORE_HTTP_PORTS=10000
EXPOSE 10000

ENTRYPOINT ["dotnet", "FixMyCampus.Api.dll"]
