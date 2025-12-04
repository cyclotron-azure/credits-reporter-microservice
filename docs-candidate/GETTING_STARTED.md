# Getting Started with Credits Reporter

## Quick Start

### Prerequisites
- .NET 8 SDK
- Docker (for Cosmos DB Emulator, optional)
- OpenSSL (for generating JWT secret)

### 1. Setup Environment

Generate a JWT secret key:
```bash
openssl rand -base64 32
```

Copy `.env.example` to `.env` and update:
```bash
cp .env.example .env
```

Edit `.env` and set:
- `JWT_SECRET_KEY` - Use the generated secret
- `COSMOS_CONNECTION_STRING` - Your Cosmos DB connection string

### 2. Build the Project

```bash
dotnet restore
dotnet build
```

### 3. Run the Application

```bash
dotnet run --project src/Api/
```

The API will be available at `http://localhost:8080`

### 4. Generate a Token

```bash
curl -X POST http://localhost:8080/api/v1/auth/token \
  -H "Content-Type: application/json" \
  -d '{"tenantId":"tenant-123"}'
```

Response:
```json
{
  "token": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "expiresAt": "2024-12-04T12:34:56Z"
}
```

### 5. Use the Token

```bash
export TOKEN="<your-token-here>"

# Create a transaction
curl -X POST http://localhost:8080/api/v1/transactions \
  -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" \
  -d '{
    "tenantId": "tenant-123",
    "operation": "api-call",
    "credits": 10
  }'

# Get daily report
curl -X GET "http://localhost:8080/api/v1/reports/daily?tenantId=tenant-123&date=2024-12-04" \
  -H "Authorization: Bearer $TOKEN"
```

## Using Cosmos DB Emulator (Optional)

Run the Cosmos DB Linux emulator:
```bash
docker run -p 8081:8081 -p 10251:10251 -p 10252:10252 -p 10253:10253 -p 10254:10254 \
  -e AZURE_COSMOS_EMULATOR_PARTITION_COUNT=10 \
  -e AZURE_COSMOS_EMULATOR_ENABLE_DATA_PERSISTENCE=true \
  mcr.microsoft.com/cosmosdb/linux/azure-cosmos-emulator
```

Use this connection string in `.env`:
```
COSMOS_CONNECTION_STRING=AccountEndpoint=https://localhost:8081/;AccountKey=C2y6yDjf5/R+ob0N8A7Cgv30VRDJIWEHLM+4QDU5DE2nQ9nDuVTqobD4b8mGGyPMbIZnqyZLtagL2bNYbUTdHQ==
```

## Running Tests

```bash
dotnet test
```

## API Documentation

Once running, visit:
- Swagger UI: `http://localhost:8080/swagger`
- Health check: `http://localhost:8080/api/v1/health`

## Project Structure

```
Credits.Reporter/
├── src/
│   ├── Api/              # REST API endpoints
│   ├── Application/      # Business logic (CQRS handlers)
│   ├── Domain/           # Core entities and interfaces
│   └── Infrastructure/   # External services (Cosmos DB, JWT)
├── tests/
│   └── Credits.Reporter.Tests/  # Unit tests
└── docs-candidate/       # Documentation
```

## Key Endpoints

| Method | Endpoint | Description | Auth Required |
|--------|----------|-------------|---------------|
| POST | `/api/v1/auth/token` | Generate JWT token | No |
| POST | `/api/v1/transactions` | Create transaction | Yes |
| GET | `/api/v1/reports/daily` | Get daily report | Yes |
| GET | `/api/v1/health` | Health check | No |

## Need Help?

- See [LOCAL_AUTH_GUIDE.md](LOCAL_AUTH_GUIDE.md) for JWT authentication details
- See [ADR-001-CQRS-Pattern.md](ADR-001-CQRS-Pattern.md) for architecture decisions
- See [JWT_QUICK_REFERENCE.txt](JWT_QUICK_REFERENCE.txt) for quick JWT commands
