# CLAUDE.md – Project Instructions (EliteLeads API + Angular)

## What this repo is

- Full-stack Lead Management system.
- Backend: ASP.NET Core Web API
- Frontend: Angular (latest) with PrimeNG (Sakai template)
- Focus on clean architecture, scalability, and maintainability.

---

## Tech stack

### Backend

- ASP.NET Core Web API
- Entity Framework Core (Code First)
- Microsoft Identity + JWT Authentication
- SQL Server

### Frontend

- Angular (latest)
- PrimeNG (Sakai template)
- RxJS for async handling

---

## Solution Structure

### Backend (.NET)

- `EliteLeads.API` → Controllers (API endpoints)
- `EliteLeads.Application` → Business logic, DTOs, services
- `EliteLeads.Domain` → Entities (Lead, User, etc.)
- `EliteLeads.Infrastructure` → EF Core, Identity, DB access
- `EliteLeads.Common` → Shared utilities

### Frontend (Angular)

- `frontend/eliteleads-ui`
  - `core/` → auth, interceptors, guards, services
  - `shared/` → reusable components
  - `features/`
    - `auth/`
    - `leads/`
    - `companies/`
    - `admin/`

  - `layout/` → Sakai layout customization

---

## Architecture Rules

### Backend

#### API Layer

- Use `[ApiController]` with RESTful conventions.
- Controllers must be thin.
- No business logic in controllers.
- Always return DTOs (never entities).

#### Application Layer

- Contains:
  - Services
  - DTOs
  - Interfaces

- Handles:
  - Business logic
  - Mapping (Entity ↔ DTO)

- No dependency on Web or Angular.

#### Domain Layer

- Contains only:
  - Entities
  - Enums

- No EF Core or framework logic.

#### Infrastructure Layer

- Contains:
  - DbContext
  - Identity setup
  - Repository implementations (if used)

- Handles all database access.

---

## API Design Rules

- Use REST conventions:
  - GET /api/leads
  - GET /api/leads/{id}
  - POST /api/leads
  - PUT /api/leads/{id}
  - DELETE /api/leads/{id}

- Always:
  - Use async/await
  - Return IActionResult or typed results
  - Validate input DTOs

- Use consistent response format:

```json
{
  "success": true,
  "data": {},
  "message": ""
}
```

---

## Authentication (JWT)

- Use Microsoft Identity with JWT tokens.
- Required endpoints:
  - /api/auth/login
  - /api/auth/register
  - /api/auth/refresh

- Store token in Angular (localStorage or memory).
- Use HTTP interceptor to attach token.

---

## Entity Framework Rules

- Use Code First with migrations.
- Define relationships explicitly.
- Use AsNoTracking() for read queries.
- Keep DbContext clean.

---

## DTO Rules

- Never expose entities to frontend.
- Use:
  - CreateLeadDto
  - UpdateLeadDto
  - LeadResponseDto

- Separate request and response DTOs.

---

## Angular Rules

### Structure

- Follow feature-based structure.
- Each feature must contain:
  - components/
  - services/
  - models/

### Components

- Keep components small and reusable.
- Use separate files:
  - .ts
  - .html
  - .scss

### Services

- Handle all API communication.
- No HTTP calls inside components.

---

## PrimeNG Rules

- Use PrimeNG components for:
  - Tables
  - Forms
  - Dialogs

- Customize Sakai template, do not modify core files directly.
- Override styles in custom SCSS.

---

## State Management

- Use Angular services (no NgRx initially).
- Use RxJS for state handling.

---

## Error Handling

### Backend

- Use global exception middleware.

### Frontend

- Use interceptor for:
  - HTTP errors
  - Token expiration

---

## Logging

- Use built-in ASP.NET logging.
- Log:
  - Errors
  - Important actions (Lead creation, updates)

---

## Hard Rules

- Do NOT:
  - Use MVC Views
  - Use jQuery or Bootstrap
  - Put business logic in controllers
  - Expose entities
  - Introduce unnecessary libraries

- Always:
  - Use DTOs
  - Follow layered architecture
  - Keep code simple and readable

---

## Workflow

1. Define API contract (DTOs)
2. Implement Application service
3. Implement API endpoint
4. Test API (Postman/Swagger)
5. Implement Angular UI
6. Connect via service
7. Handle errors

---

## Commands

### Backend

- Run API:
  dotnet run --project EliteLeads.API

- Add migration:
  dotnet ef migrations add Init

- Update DB:
  dotnet ef database update

### Frontend

- Install:
  npm install

- Run:
  ng serve

---

## Future Improvements

- Add:
  - Unit tests (xUnit)
  - Integration tests

- Add:
  - Role-based authorization in Angular

- Optimize:
  - API performance
  - Query efficiency

---

## Notes for AI Assistants

- Always follow existing structure.
- Do not introduce new architecture patterns.
- Prefer extending existing services.
- Ask before major changes.
