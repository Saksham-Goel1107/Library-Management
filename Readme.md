# Library Management Web API

A RESTful Web API built with ASP.NET Core and Entity Framework Core for managing library books, registered members, and book borrowing workflows.

## Architecture & Design Decisions

The application follows a layered architecture to separate HTTP transport concerns from domain logic and data persistence:

- **Controllers (`Controllers/`)**: Handle HTTP routing, request binding, and status code responses (`200`, `201`, `204`, `400`, `404`).
- **Services (`Services/`)**: Encapsulate all business rules and database operations behind interfaces (`IBookService`, `IMemberService`, `ILoanService`) injected via ASP.NET Core's Dependency Injection container (`AddScoped`).
- **Data Transfer Objects (`DTOs/`)**: Decouple API request/response contracts from internal database entities and enforce input validation using Data Annotations (`[Required]`, `[EmailAddress]`, `[Range]`, `[MaxLength]`).
- **Persistence (`Data/`)**: Uses `AppDbContext` with SQLite (`library.db`), unique indexes on `Book.ISBN` and `Member.Email`, and `DeleteBehavior.Restrict` foreign keys to preserve loan audit history.
- **Error Handling & Logging (`Middleware/`)**: Uses `GlobalExceptionHandler` (`IExceptionHandler`) to return standardized RFC 7807 `ProblemDetails` JSON on unhandled exceptions, alongside structured `ILogger` events for loan operations.

### Environment & Implementation Notes
- **Target Framework**: Built on **.NET 10 SDK** using controller-based routing (`AddControllers`).
- **Swagger UI**: Configured with `Swashbuckle.AspNetCore` at `/swagger` (replacing the default `Microsoft.AspNetCore.OpenApi` package to avoid `NU1107` dependency conflicts).
- **Package Pinning**: Entity Framework Core packages (`Sqlite`, `Design`, and `InMemory`) are pinned to `10.0.*` to match `net10.0`.

## Project Structure

```text
├── LibraryApi/
│   ├── Controllers/        # BooksController, MembersController, LoansController
│   ├── Data/               # AppDbContext and EF Core configuration
│   ├── DTOs/               # Request/response contracts and PagedResult<T>
│   ├── Middleware/         # GlobalExceptionHandler (ProblemDetails)
│   ├── Migrations/         # EF Core SQLite database migrations
│   ├── Models/             # Book, Member, and Loan entities
│   ├── Services/           # Service interfaces and implementations
│   ├── appsettings.json    # SQLite connection string and logging config
│   └── Program.cs          # DI registration and middleware pipeline
└── LibraryApi.Tests/
    └── LoanServiceTests.cs # xUnit + Moq unit test suite (9 tests)