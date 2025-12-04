#!/bin/bash
# Quick Command Reference for Credits Reporter

# =====================================================
# LOCAL DEVELOPMENT
# =====================================================

# Setup
echo "=== Setup ==="
cd Credits.Reporter
cp .env.example .env
# Edit .env with your credentials

# Restore dependencies
dotnet restore

# Run tests
echo "\n=== Testing ==="
dotnet test tests/Credits.Reporter.Tests/Credits.Reporter.Tests.csproj -v normal

# Run API (localhost:5000 HTTP, localhost:5001 HTTPS)
echo "\n=== Running API ==="
cd src/Api
dotnet run

# =====================================================
# DOCKER DEVELOPMENT
# =====================================================

echo "\n=== Docker Setup ==="
cd deploy/docker
docker-compose up -d

# View logs
docker-compose logs -f api

# Stop services
docker-compose down

# =====================================================
# BUILD & PUBLISH
# =====================================================

echo "\n=== Build ==="
dotnet build -c Release

# Publish single file
echo "\n=== Publish ==="
dotnet publish src/Api/Credits.Reporter.Api.csproj -c Release -o ./publish

# =====================================================
# DOCKER IMAGE
# =====================================================

echo "\n=== Docker Image ==="
docker build -f deploy/docker/Dockerfile -t credits-reporter:latest .

# Run locally
docker run -p 8080:8080 \
  -e COSMOS_CONNECTION_STRING="..." \
  -e AUTH0_DOMAIN="..." \
  -e AUTH0_CLIENT_ID="..." \
  -e AUTH0_AUDIENCE="..." \
  credits-reporter:latest

# =====================================================
# DATABASE SETUP (Azure)
# =====================================================

echo "\n=== Cosmos DB ==="
# Deploy with Bicep
az deployment group create \
  --resource-group my-rg \
  --template-file deploy/bicep/cosmos.bicep \
  --parameters cosmosAccountName=my-cosmos

# =====================================================
# API TESTING
# =====================================================

echo "\n=== API Testing ==="

# Get Auth0 token
TOKEN=$(curl -s -X POST https://<tenant>.auth0.com/oauth/token \
  -H "content-type: application/json" \
  -d '{
    "client_id": "<client-id>",
    "client_secret": "<client-secret>",
    "audience": "<audience>",
    "grant_type": "client_credentials"
  }' | jq -r .access_token)

# Health check
curl http://localhost:8080/api/v1/health

# Create transaction
curl -X POST http://localhost:8080/api/v1/transactions \
  -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" \
  -d '{
    "tenantId": "acme-corp",
    "credits": 150.50,
    "operation": "API_CALL",
    "correlationId": "trace-123"
  }'

# Get daily report
curl "http://localhost:8080/api/v1/reports/daily?tenantId=acme-corp&date=2024-12-04" \
  -H "Authorization: Bearer $TOKEN"

# =====================================================
# DEBUGGING
# =====================================================

echo "\n=== Debugging ==="

# Enable debug logging
export LOGGING__LOGLEVEL__DEFAULT=Debug
dotnet run

# Attach debugger (VS Code)
dotnet run --launch-profile Debug

# Run specific test
dotnet test tests/Credits.Reporter.Tests/Credits.Reporter.Tests.csproj \
  --filter "MethodName=Handle_WithPositiveCredits_AggregatesCorrectly"

# =====================================================
# MONITORING
# =====================================================

echo "\n=== Monitoring ==="

# Check OpenTelemetry collector
curl http://localhost:8888/metrics

# View Docker container logs
docker logs <container-id>

# Check Cosmos DB
# Azure Portal → Cosmos DB Account → Data Explorer

# Check ADX
# Azure Portal → Data Explorer Cluster → Databases → Queries
# SELECT * FROM TransactionsRaw

# =====================================================
# CLEANUP
# =====================================================

echo "\n=== Cleanup ==="

# Stop Docker services
docker-compose down -v  # Include volumes

# Remove Docker image
docker rmi credits-reporter:latest

# Clean build artifacts
rm -rf bin obj publish

# =====================================================
# HELPFUL ALIASES
# =====================================================

# Add to ~/.bashrc or ~/.zshrc
alias cr-test='dotnet test tests/Credits.Reporter.Tests/Credits.Reporter.Tests.csproj'
alias cr-build='dotnet build -c Release'
alias cr-run='cd src/Api && dotnet run'
alias cr-docker-up='cd deploy/docker && docker-compose up -d'
alias cr-docker-down='cd deploy/docker && docker-compose down'
alias cr-logs='cd deploy/docker && docker-compose logs -f api'

# Usage: cr-test, cr-build, etc.
