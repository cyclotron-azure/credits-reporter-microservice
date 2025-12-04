# Build stage
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build

WORKDIR /src

# Copy solution and project files
COPY ["Credits.Reporter/src/Domain/Credits.Reporter.Domain.csproj", "src/Domain/"]
COPY ["Credits.Reporter/src/Application/Credits.Reporter.Application.csproj", "src/Application/"]
COPY ["Credits.Reporter/src/Infrastructure/Credits.Reporter.Infrastructure.csproj", "src/Infrastructure/"]
COPY ["Credits.Reporter/src/Observability/Credits.Reporter.Observability.csproj", "src/Observability/"]
COPY ["Credits.Reporter/src/Api/Credits.Reporter.Api.csproj", "src/Api/"]

# Restore dependencies
RUN dotnet restore "src/Api/Credits.Reporter.Api.csproj"

# Copy source code
COPY ["Credits.Reporter/src/", "src/"]

# Build
WORKDIR "/src/src/Api"
RUN dotnet build "Credits.Reporter.Api.csproj" -c Release -o /app/build

# Publish stage
FROM build AS publish
RUN dotnet publish "Credits.Reporter.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime

WORKDIR /app

# Install curl for health checks
RUN apt-get update && apt-get install -y curl && rm -rf /var/lib/apt/lists/*

COPY --from=publish /app/publish .

EXPOSE 8080

HEALTHCHECK --interval=30s --timeout=3s --start-period=5s --retries=3 \
    CMD curl -f http://localhost:8080/api/v1/health || exit 1

ENTRYPOINT ["dotnet", "Credits.Reporter.Api.dll"]
