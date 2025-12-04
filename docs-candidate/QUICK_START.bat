@echo off
REM Quick Command Reference for Credits Reporter (Windows)

REM =====================================================
REM LOCAL DEVELOPMENT
REM =====================================================

echo === Setup ===
cd Credits.Reporter
copy .env.example .env
REM Edit .env with your credentials

REM Restore dependencies
dotnet restore

REM Run tests
echo.
echo === Testing ===
dotnet test tests/Credits.Reporter.Tests/Credits.Reporter.Tests.csproj -v normal

REM Run API
echo.
echo === Running API ===
cd src/Api
dotnet run

REM =====================================================
REM DOCKER DEVELOPMENT
REM =====================================================

echo.
echo === Docker Setup ===
cd deploy/docker
docker-compose up -d

REM View logs
docker-compose logs -f api

REM Stop services
docker-compose down

REM =====================================================
REM BUILD
REM =====================================================

echo.
echo === Build ===
dotnet build -c Release

echo.
echo === Publish ===
dotnet publish src/Api/Credits.Reporter.Api.csproj -c Release -o ./publish

REM =====================================================
REM DOCKER IMAGE
REM =====================================================

echo.
echo === Docker Image ===
docker build -f deploy/docker/Dockerfile -t credits-reporter:latest .

echo.
echo === Run Docker ===
docker run -p 8080:8080 ^
  -e COSMOS_CONNECTION_STRING="..." ^
  -e AUTH0_DOMAIN="..." ^
  -e AUTH0_CLIENT_ID="..." ^
  -e AUTH0_AUDIENCE="..." ^
  credits-reporter:latest

REM =====================================================
REM API TESTING
REM =====================================================

echo.
echo === API Testing ===

REM Health check
curl http://localhost:8080/api/v1/health

REM Create transaction (requires Bearer token)
curl -X POST http://localhost:8080/api/v1/transactions ^
  -H "Authorization: Bearer YOUR_TOKEN" ^
  -H "Content-Type: application/json" ^
  -d "{\"tenantId\": \"acme-corp\", \"credits\": 150.50, \"operation\": \"API_CALL\"}"

REM Get daily report
curl "http://localhost:8080/api/v1/reports/daily?tenantId=acme-corp^&date=2024-12-04" ^
  -H "Authorization: Bearer YOUR_TOKEN"

REM =====================================================
REM DEBUGGING
REM =====================================================

echo.
echo === Debugging ===

set LOGGING__LOGLEVEL__DEFAULT=Debug
dotnet run

REM Run specific test
dotnet test tests/Credits.Reporter.Tests/Credits.Reporter.Tests.csproj ^
  --filter "MethodName=Handle_WithPositiveCredits_AggregatesCorrectly"

REM =====================================================
REM CLEANUP
REM =====================================================

echo.
echo === Cleanup ===

docker-compose down -v
docker rmi credits-reporter:latest
rmdir /s /q bin obj publish

echo.
echo Done!
