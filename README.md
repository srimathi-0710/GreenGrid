<<<<<<< HEAD
# GreenGrid Solar — Rooftop Subsidy & Inspection Tracker

Full-stack rooftop solar management platform built with **ASP.NET Core 8 (Clean Architecture)**, **Entity Framework Core & SQL Server**, **Angular 19**, and a **Gemini RAG Solar Assistant**.

## Architecture

- `backend/GreenGrid.Domain` — Entities, enums, workflow transition rules, repository interfaces, and business delegates (`SolarRebateCalculatorDelegate`, `PostApprovalActionDelegate`).
- `backend/GreenGrid.Application` — Validated DTOs (Data Annotations + custom attributes), pagination, `RebateCalculationService` (`Func<>` + custom delegate), `PostApprovalPipeline` (multicast delegate + `Action<>`), `SolarSavingsService`, and workflow services.
- `backend/GreenGrid.Infrastructure` — `GreenGridDbContext`, Fluent API + SQL Server `CHECK` constraints, EF Core migrations, SQL scalar function (`dbo.fn_CalculateGreenRebate`), ADO.NET stored procedure reader (`dbo.sp_GetSolarApplicationFullReport`), JWT & BCrypt security, SMTP background email worker, `DummyPaymentGateway`, `QRCoder`, and Gemini RAG chunking/embeddings.
- `backend/GreenGrid.API` — REST controllers, JWT role policies (`Admin`, `OfficeStaff`, `Engineer`, `Customer`), global exception middleware, and Swagger/OpenAPI.
- `backend/GreenGrid.Tests` — 22 xUnit tests covering delegates, validation, workflow transitions, JWT/ownership, engineer allocation, inspection conflicts, payments, and RAG retrieval.
- `frontend/` — Standalone Angular 19 app with reactive forms, route guards, HTTP interceptor, role dashboards, Solar Savings Predictor, QR verification viewer, and floating AI Chat Assistant.

## Prerequisites

- .NET 8 / .NET 10 SDK
- SQL Server LocalDB (`(localdb)\MSSQLLocalDB`) or SQL Server
- Node.js 20+ and npm

## Setup & Running Locally

### 1. Configure Secrets (Do Not Commit Secrets)
```powershell
dotnet user-secrets set "JwtSettings:SecretKey" "Your-Strong-32-Plus-Char-JWT-Secret-Key!" --project "backend/GreenGrid.API/GreenGrid.API.csproj"
```
Optional for live Gemini LLM & embeddings (without it, the AI assistant uses deterministic local embeddings and grounded RAG fallback):
```powershell
$env:GEMINI_API_KEY="your-gemini-api-key"
```

### 2. Apply Database Migrations
```powershell
cd backend
dotnet tool restore
dotnet tool run dotnet-ef database update --project GreenGrid.Infrastructure --startup-project GreenGrid.API
```

### 3. Run Backend (Visual Studio or CLI)
- **Visual Studio:** Open `backend/GreenGridSolar.sln`, ensure `GreenGrid.API` is the startup project, select the `https` profile, and press **F5**.
- **CLI:**
  ```powershell
  dotnet run --project "backend/GreenGrid.API/GreenGrid.API.csproj" --launch-profile https
  ```
- Swagger UI: `https://localhost:7001/swagger` | HTTP API: `http://localhost:5142/api`

### 4. Run Angular Frontend
```powershell
cd frontend
npm install
npm start
```
- App URL: `http://localhost:4200`

### 5. Run Tests
```powershell
dotnet test backend/GreenGrid.Tests/GreenGrid.Tests.csproj
cd frontend && npm test -- --watch=false
```

## Seeded Demo Accounts (Development)

| Role | Email | Password |
| :--- | :--- | :--- |
| Customer | `customer@greengrid.solar` | `Customer@1234` |
| Engineer | `engineer1@greengrid.solar` | `Engineer@1234` |
| Office Staff | `staff@greengrid.solar` | `Staff@1234` |
| Admin | `admin@greengrid.solar` | `Admin@1234` |
=======
# GreenGrid
>>>>>>> 014982c1dc6c380ea2f0a487cbc7ad6cfdafbaa1
