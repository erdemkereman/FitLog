# FitLog API

FitLog is a fitness tracking and workout management
backend application built with ASP.NET Core Web API.

It enables users to create personalized workout plans,
manage exercises, record training sessions, track sets,
and review historical exercise performance.

The project focuses on backend architecture, RESTful API
development, security, data isolation, and automated testing.

## Project Overview

- 28 REST API endpoints
- 6 API controllers
- JWT-based authentication
- Role-based authorization
- Resource ownership validation
- User data isolation
- Unit and integration testing
- Interactive Swagger documentation

## Technologies

| Technology | Purpose |
|---|---|
| C# | Programming language |
| .NET 10 | Application framework |
| ASP.NET Core Web API | REST API development |
| Entity Framework Core | Object-relational mapping |
| SQL Server | Relational database |
| SQLite In-Memory | Integration test database |
| JWT | Authentication |
| MSTest | Automated testing |
| Moq | Dependency mocking |
| OpenAPI / Swagger | API documentation |
| Git & GitHub | Version control |
| Jira | Project and sprint management |

## Architecture

FitLog follows a layered architecture with a clear
separation of responsibilities.

    HTTP Request
         |
    Controller
         |
    Service
         |
    Repository
         |
    Entity Framework Core
         |
    SQL Server

### Controller Layer

Handles HTTP requests, routing, authentication
requirements and HTTP responses.

### Service Layer

Contains business logic, validation, resource ownership
checks and application workflows.

### Repository Layer

Manages database queries and persistence operations.

### DTO Layer

Defines request and response contracts between
the API and its clients.

### Entity Layer

Represents the database domain models and relationships.

## Core Features

### Authentication

- User registration
- Login with username or email
- JWT access token generation
- Current user information
- Password hashing
- Token expiration validation

### Exercise Catalog

- Create exercises
- Retrieve exercises
- Update exercises
- Delete exercises
- Administrator-only write operations

### Workout Management

- Create personalized workout plans
- Retrieve user-specific workouts
- Update and delete workouts
- Assign exercises to workouts
- Configure weights, repetitions and sets

### Workout Sessions

- Start workout sessions
- Record session exercises
- Record exercise sets
- Complete workout sessions
- View workout history
- Retrieve detailed session information
- Track previous exercise performance

## Domain Model

    User
     |
     +-- Workout
          |
          +-- WorkoutExercise
          |    |
          |    +-- WorkoutSet
          |
          +-- WorkoutSession
               |
               +-- SessionExercise
                    |
                    +-- SessionSet

Exercise is a shared catalog entity referenced by
WorkoutExercise and SessionExercise.

## API Endpoints

### Authentication

| Method | Endpoint | Access |
|---|---|---|
| POST | /api/Auth/register | Public |
| POST | /api/Auth/login | Public |
| GET | /api/Auth/me | Authenticated |

### Exercises

| Method | Endpoint | Access |
|---|---|---|
| GET | /api/Exercises | Authenticated |
| GET | /api/Exercises/{id} | Authenticated |
| POST | /api/Exercises | Admin |
| PUT | /api/Exercises/{id} | Admin |
| DELETE | /api/Exercises/{id} | Admin |

### Workouts

| Method | Endpoint |
|---|---|
| POST | /api/Workout |
| GET | /api/Workout |
| GET | /api/Workout/{id} |
| PUT | /api/Workout/{id} |
| DELETE | /api/Workout/{id} |
| POST | /api/Workout/{workoutId}/exercises |
| GET | /api/Workout/{workoutId}/exercises |
| PUT | /api/Workout/{workoutId}/exercises/{exerciseId} |
| DELETE | /api/Workout/{workoutId}/exercises/{exerciseId} |
| POST | /api/Workout/{workoutId}/exercises/{exerciseId}/sets |
| GET | /api/Workout/{workoutId}/exercises/{exerciseId}/sets |
| PUT | /api/Workout/{workoutId}/exercises/{exerciseId}/sets/{setId} |
| DELETE | /api/Workout/{workoutId}/exercises/{exerciseId}/sets/{setId} |

### Workout Sessions

| Method | Endpoint |
|---|---|
| POST | /api/WorkoutSession |
| PATCH | /api/WorkoutSession/{id}/complete |
| GET | /api/WorkoutSession/history |
| GET | /api/WorkoutSession/{id} |
| GET | /api/WorkoutSession/exercises/{exerciseId}/previous-performance |

### Session Exercises and Sets

| Method | Endpoint |
|---|---|
| POST | /api/WorkoutSession/{sessionId}/exercises |
| POST | /api/SessionExercise/{sessionExerciseId}/sets |

All workout and session endpoints require authentication
and enforce resource ownership.

## Security

### JWT Authentication

FitLog uses JWT Bearer authentication to identify
authenticated users.

Token validation includes:

- Signature validation
- Issuer validation
- Audience validation
- Expiration validation
- HMAC-SHA256 signing

### Role-Based Authorization

The application supports two roles:

- User
- Admin

Authenticated users can manage their own workouts
and training sessions.

Administrators can additionally manage the shared
exercise catalog.

Administrator privileges do not bypass personal
workout ownership restrictions.

### Resource Ownership

Users can only access resources that belong to them.

Ownership validation is enforced through user-based
database filtering and parent-child relationship checks.

These mechanisms help prevent IDOR and Broken Object
Level Authorization (BOLA) vulnerabilities.

### Rate Limiting

Authentication endpoints use IP-based fixed-window
rate limiting.

| Endpoint | Request Limit |
|---|---|
| Login | 5 requests per minute |
| Register | 3 requests per minute |

Requests exceeding these limits receive HTTP 429.

### Additional Security Measures

- Password hashing
- Request DTO validation
- Global exception handling
- Generic unexpected error responses
- NuGet dependency vulnerability auditing
- HTTPS redirection

## Authentication Usage

### 1. Register

POST /api/Auth/register

```json
{
  "username": "fitloguser",
  "email": "user@example.com",
  "password": "ExamplePassword123!"
}
```

### 2. Login

POST /api/Auth/login

```json
{
  "identifier": "fitloguser",
  "password": "ExamplePassword123!"
}
```

Example response:

```json
{
  "accessToken": "your-jwt-access-token"
}
```

### 3. Access Protected Endpoints

Include the access token in the HTTP request header:

```http
Authorization: Bearer your-jwt-access-token
```

The token can also be configured through the
Authorize button in Swagger UI.

## HTTP Status Codes

| Code | Description |
|---|---|
| 200 | Successful request |
| 201 | Resource created |
| 204 | Successful request without response body |
| 400 | Invalid request data |
| 401 | Authentication required or invalid credentials |
| 403 | Insufficient permissions |
| 404 | Resource not found or inaccessible |
| 409 | Resource conflict or invalid resource state |
| 429 | Rate limit exceeded |
| 500 | Unexpected server error |

## Automated Testing

FitLog includes unit and integration tests covering
business logic, API behavior and security mechanisms.

### Unit Testing

- MSTest
- Moq
- Service-layer testing
- Business rule validation
- Repository dependency mocking
- Edge case handling

### Integration Testing

- WebApplicationFactory
- ASP.NET Core TestServer
- SQLite In-Memory Database
- Test dependency injection configuration
- JWT authentication testing
- Role-based authorization testing
- Resource ownership testing
- Parent-child relationship validation
- Rate limiting testing
- Test isolation

### Test Results

Last verified test suite before API documentation changes:

| Test Category | Tests |
|---|---:|
| Unit Tests | 59 |
| Integration Tests | 47 |
| Total | 106 |

Run all tests:

```bash
dotnet test
```

## Getting Started

### Prerequisites

- .NET 10 SDK
- SQL Server
- Entity Framework Core CLI tools
- Git

### Restore Dependencies

```bash
dotnet restore
```

### Configure Application Secrets

Navigate to the API project:

```bash
cd src/FitLog.Api
```

Initialize User Secrets if not already configured:

```bash
dotnet user-secrets init
```

Configure the database connection and JWT settings:

```bash
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "YOUR_CONNECTION_STRING"
dotnet user-secrets set "Jwt:Key" "YOUR_BASE64_ENCODED_KEY"
dotnet user-secrets set "Jwt:Issuer" "FitLog"
dotnet user-secrets set "Jwt:Audience" "FitLog.Client"
dotnet user-secrets set "Jwt:ExpireMinutes" "60"
```

The JWT signing key must contain at least 32 random
bytes before Base64 encoding.

Never commit database credentials or JWT signing keys
to version control.

### Apply Database Migrations

```bash
dotnet ef database update
```

### Run the Application

```bash
dotnet run
```

## API Documentation

Interactive API documentation is available in the
development environment through Swagger UI.

    /swagger

The OpenAPI specification is available at:

    /openapi/v1.json

The documentation includes endpoint descriptions,
request schemas, response schemas, HTTP status codes
and authentication requirements.

## Development Workflow

The project follows a sprint-based development workflow.

- Jira task management
- Feature branches
- Incremental commits
- Code review and refactoring
- Automated regression testing
- Security reviews
- API documentation

## Roadmap

- [x] Backend architecture
- [x] Exercise management
- [x] Workout management
- [x] Workout session tracking
- [x] Exercise performance history
- [x] JWT authentication
- [x] Role-based authorization
- [x] Resource ownership validation
- [x] Unit testing
- [x] Integration testing
- [x] Security hardening
- [x] API documentation
- [ ] Production configuration
- [ ] Docker containerization
- [ ] CI/CD pipeline
- [ ] Production deployment
- [ ] Mobile application development
- [ ] Mobile application testing and release

## Author

Erdem Kereman

Developed as a personal software engineering project
focused on backend development, secure API design,
automated testing and production-ready application
development practices.