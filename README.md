# legacy-to-modern-dotnet

A worked example of moving a legacy ASP.NET WebForms / VB6 style line-of-business app to a clean ASP.NET Core 8 Web API with EF Core, tests and CI. The domain is a small, fictional repair-workshop system (**WorkshopDesk**): parts in stock and work orders that use them.

**Live demo:** not deployed (run it locally in two commands, see Quick start)
**Stack:** C# 12, .NET 8, ASP.NET Core, EF Core 8 (SQLite), xUnit, Swagger/OpenAPI, GitHub Actions
**Status:** portfolio sample. The domain is invented and contains no employer or client code.

## Why this exists

Many companies still run business-critical software written 10–20 years ago. The hard part of modernising it is not the new framework. It is finding the business rules buried in event handlers, writing them down, protecting them with tests, and fixing the bugs the old design hides.

This repo shows that process on a small scale:

- `legacy/` is the **before**: the kind of WebForms code-behind and VB6 module you find in the wild, with every problem numbered.
- `src/` is the **after**: the same rules in a layered .NET 8 API.
- The table below maps each legacy problem to the fix, and the tests prove the fixes.

## Before and after

```mermaid
flowchart LR
    subgraph Before["Before: WebForms + VB6"]
        direction TB
        B1[Browser] --> B2["WorkOrderDetail.aspx.cs<br/>UI + rules + SQL in one handler"]
        B2 --> B3[("SQL Server<br/>string-built queries")]
        B4["VB6 modInventory.bas<br/>global connection, On Error Resume Next"] --> B3
        B2 -.-> B5["Session state"]
    end
    subgraph After["After: ASP.NET Core 8"]
        direction TB
        A1["HTTP client / Swagger"] --> A2["Api<br/>controllers, ProblemDetails, OpenAPI"]
        A2 --> A3["Application<br/>services, DTOs, repository interfaces"]
        A3 --> A4["Domain<br/>Part, WorkOrder, rules"]
        A5["Infrastructure<br/>EF Core, migrations, SQLite"] --> A3
        A5 --> A6[("Database")]
    end
    Before ==>|"extract rules, add tests, then replace"| After
```

Dependencies point inwards. `Domain` knows nothing about the web or the database. `Application` defines the repository interfaces; `Infrastructure` implements them. That is why the business rules can be unit-tested with no database and no web server.

## What changed, problem by problem

| # | Legacy problem (`legacy/`) | Modern fix | Proof |
|---|---|---|---|
| 1, 12 | Data access and presentation mixed in the page | Layers: `Domain` → `Application` → `Infrastructure` → `Api` | Project references enforce the direction |
| 2 | State in `Session`, lost on restart | Stateless API; the order id is in the URL | Every endpoint is addressable |
| 3 | Business rules inside click handlers | Rules live in `Part` and `WorkOrder` | 23 unit tests, no web server needed |
| 4 | `int.Parse` on raw text, crashes on bad input | DataAnnotations on request DTOs, automatic `400` validation problem | `Invalid_body_is_a_400_validation_problem` |
| 5 | Connections leaked on early return | `DbContext` scoped per request and disposed by the container | No manual connection handling |
| 6 | SQL built by string concatenation | EF Core parameterised queries | No SQL strings in the code base |
| 7 | Money as `double` (`0.1 * 3 != 0.3`) | Integer cents | `Total_is_the_exact_sum_of_lines` |
| 8 | Status as magic numbers, no transition rules | `WorkOrderStatus` enum and guarded transitions | `Completed_orders_are_final`, `Cannot_complete_an_order_that_was_never_started` |
| 9 | Check-then-update with no transaction, last unit can be sold twice | One `SaveChanges` (one transaction) plus an optimistic concurrency token on `Part.Version` | `Two_orders_racing_for_the_last_unit_cannot_both_win`, `Using_more_than_the_stock_is_a_409_and_nothing_is_saved` |
| 10 | Cancel ignores status and loses the stock | `WorkOrder.Cancel` checks the status and returns every used part | `Cancelling_returns_the_stock`, `Cancelling_twice_does_not_return_stock_twice` |
| 11, 14 | Swallowed exceptions | Domain exceptions mapped to RFC 7807 responses in one filter: `404`, `409`, `422` | `Unknown_part_is_a_404_problem`, `Duplicate_sku_is_a_409_problem` |
| 13 | Global mutable connection | Dependency injection, scoped lifetimes | `DependencyInjection.cs` |
| – | Price edits rewrite history | Lines copy the price and name when the part is used | `Price_changes_do_not_rewrite_existing_lines` |

## Features

- Parts: create, list, read, adjust stock (never below zero), unique SKU
- Work orders: create, list (filter by status), read with lines and exact total
- Use a part on an order: stock removed and line recorded atomically, price snapshot kept
- Lifecycle `Open → InProgress → Completed`, or `Cancelled` from an open or in-progress order (stock returned)
- Uniform error format (`application/problem+json`)
- Health check at `/health`, OpenAPI document and Swagger UI in Development

## Tech stack

- C# 12 on .NET 8, ASP.NET Core controllers
- EF Core 8 with SQLite, code-first migrations applied at startup
- Swashbuckle for OpenAPI, with XML documentation comments
- xUnit; integration tests use `WebApplicationFactory<Program>` against a real temporary SQLite file
- GitHub Actions: restore, build, test, and a check that the EF model matches the migrations

## Screenshots

Swagger UI generated from the running API (sample data is fictional):

![Swagger overview](docs/screenshots/01-swagger-overview.png)

Business rule enforced through the API. Asking for more stock than exists returns a `409` problem and changes nothing:

![Insufficient stock returns 409](docs/screenshots/02-insufficient-stock-409.png)

A work order with its lines and exact total:

![Work order detail](docs/screenshots/03-work-order-detail.png)

## Quick start

Requires the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).

```bash
git clone https://github.com/Alaaodaoud/legacy-to-modern-dotnet.git
cd legacy-to-modern-dotnet
dotnet run --project src/WorkshopDesk.Api
```

Then open <http://localhost:5080/swagger>. In Development the app creates `workshopdesk.db` in `src/WorkshopDesk.Api/`, applies the migrations and loads a few fictional parts and orders.

Try the main rule from a terminal:

```bash
# Use 999 units of a part that has fewer on hand: 409 Conflict, nothing saved
curl -i -X POST http://localhost:5080/api/work-orders/3/parts \
  -H "Content-Type: application/json" -d '{"partId": 5, "quantity": 999}'
```

## Project structure

```
src/
  WorkshopDesk.Domain/          entities, rules, domain exceptions (no dependencies)
  WorkshopDesk.Application/     services, DTOs, repository interfaces
  WorkshopDesk.Infrastructure/  EF Core DbContext, repositories, migrations, seed data
  WorkshopDesk.Api/             controllers, error mapping, OpenAPI, Program.cs
tests/
  WorkshopDesk.UnitTests/         domain rules, no I/O
  WorkshopDesk.IntegrationTests/  HTTP -> EF Core -> SQLite
legacy/                         the illustrative "before" (not compiled)
docs/screenshots/               images used in this README
```

## Decisions and trade-offs

- **Strangler-friendly layering.** In a real migration the old and new apps run side by side. Extracting the rules into `Domain` first (and testing them) is what makes that safe: the tests become the specification the old system is compared against.
- **Money as integer cents.** Exact, simple to store in any database, and no rounding surprises. A real multi-currency system would add a currency code and a `Money` value object.
- **Optimistic concurrency, not locks.** `Part.Version` is an EF Core concurrency token. Conflicts are rare in a workshop, so letting the second writer fail with `409` is cheaper than holding locks, and the client can simply retry.
- **Price snapshot on lines.** A line copies the part's price and name at use time. Order history stays correct when catalogue prices change.
- **Exception filter instead of `IExceptionHandler`.** Business errors are expected, so they should not be logged as unhandled exceptions. The filter handles them inside MVC. Genuine bugs still reach the exception middleware and become a `500`.
- **Repository interfaces owned by `Application`.** EF Core stays in `Infrastructure`. For a project this small a `DbContext` could be used directly in the services; the interfaces are there to show the dependency direction a larger migration needs.
- **SQLite for the sample.** It makes the repo run anywhere with no setup. The EF Core model uses nothing SQLite-specific except the `DateTimeOffset` ordering workaround noted in `WorkOrderRepository`. **A SQL Server provider has not been tested here.**
- **Not included on purpose:** authentication, paging, a UI, and a container image. They are real needs but are not what this sample is about; see the roadmap.

## Tests

```bash
dotnet test
```

42 tests: 23 unit tests for the domain rules and 19 integration tests that call the real HTTP pipeline against a temporary SQLite database, including a test where two requests race for the last unit of stock.

```
Passed!  - Failed: 0, Passed: 23, Skipped: 0, Total: 23  - WorkshopDesk.UnitTests.dll (net8.0)
Passed!  - Failed: 0, Passed: 19, Skipped: 0, Total: 19  - WorkshopDesk.IntegrationTests.dll (net8.0)
```

CI also runs `dotnet ef migrations has-pending-model-changes` so a model change cannot be merged without its migration.

## Configuration

| Setting | Purpose | Default |
|---|---|---|
| `ConnectionStrings:Default` | SQLite connection string | `Data Source=workshopdesk.db` |
| `Seed:SampleData` | Load fictional sample data at startup | `true` in Development only |
| `ASPNETCORE_ENVIRONMENT` | `Development` enables Swagger | – |

No secrets are needed to run or test the project.

## Roadmap

- SQL Server provider and a `docker-compose.yml`, with the integration tests run against both providers
- A `Dockerfile` and a deployed demo
- Authentication and per-role permissions
- Paging and filtering on list endpoints
- A small front end

## License

MIT. See [LICENSE](LICENSE). The domain, names and sample data are fictional.
