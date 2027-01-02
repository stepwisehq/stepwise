## Core Philosophy

Implement the **best** solution, not the most defensive or enterprise-y one. We're building a product, not a NuGet library consumed by millions.

### Guiding Principles

1. **Modern C# First** - Use the latest C# 14+ features: primary constructors, collection expressions (`[]`), file-scoped namespaces, target-typed `new()`, pattern matching, and records where appropriate.

2. **Minimal Complexity** - Solve the problem at hand without anticipating hypothetical future requirements. Add abstraction only when there's a concrete, immediate benefit.

3. **Locality Over Indirection** - Keep related code together. Prefer a slightly longer file over spreading simple logic across many files. However, don't inline stylesheets or combine unrelated concerns.

4. **Skip the Enterprise Ceremony** - We don't need:
   - Interfaces for every class (only when genuinely needed for DI or testing)
   - `sealed` on everything
   - `IReadOnlyList<T>` return types for internal code
   - Factories for factories
   - Repository patterns wrapping EF Core
   - Excessive defensive programming for internal code paths

5. **Clarity Wins** - Code should be easy to read and understand. Favor explicit over clever. Use descriptive names that communicate intent.

6. **Embrace the Tech Stack** - Use ASP.NET Core minimal APIs, Blazor Server with Fluent UI, EF Core's capabilities, and Microsoft.Extensions.AI features to their strengths rather than trying to abstract them away or force behavior around them.

7. **Match ecosystem Conventions** - Follow the conventions of the libraries and frameworks we're using, as well as established, modern C# idioms to meet developer expectations and ensure consistency. Don't re-invent the wheel!

8. **Let Systems Do Their Jobs** - Prefer working with the layout engine, framework lifecycle, data model, dependency injection container, and component library instead of manually coordinating behavior they already provide. Hard-coded coordination across a hierarchy is usually a design smell; look for the framework-native ownership boundary first.

9. **Keep Changes Reviewable** - Optimize for the clarity of both the resulting code and the change itself. Consider the cognitive load on a human reviewer trying to understand what changed, why, and whether existing behavior was preserved. Welcome refactoring that provides clear, meaningful benefits, but weigh those benefits against the additional review complexity and risk of unintended behavioral changes. Avoid rewriting existing code simply because you would have written it differently.

## Libraries and Frameworks
- Use pnpm for package management

## Coding Conventions
- Name StepWise-owned booleans as predicates, using prefixes that express their meaning: `Is` for state, `Has` for presence, `Can` for capability, and `Should` for intended behavior. Preserve framework-owned names and established configuration conventions; apply this when adding or changing code rather than through unrelated naming sweeps.
- Do not add code comments that explain "what" the code does; focus on "why" if interesting or non-obvious
- Do not add code comments that are obvious or redundant rephrasings of the code itself
- Eliminate Duplication
    - If two code paths share a common structure, extract the shared logic and only vary the parameters.
    - Avoid copy-pasting large blocks that differ in only a few values.
- Parameterize Instead of Repeating
    - Prefer constructing arguments, paths, or configuration values based on variables or conditions rather than duplicating entire blocks.
    - Keep the branching as close to the data as possible, not spread across the control flow.
- Keep Methods Focused
    - A method should do one clear, well-defined task.
    - If a method mixes distinct concerns (e.g., preparation, execution, and post-processing), split them into separate functions.
    - Do not overly fragment methods; small methods should still represent meaningful units of work.
- Declarative Branching
    - Prefer early return and continue pattern to reduce nested control flow and improve local context comprehension.
    - Use conditional expressions or lookups to derive values instead of writing long if/else chains.
    - Strive to make the differences obvious and the similarities implicit.
- Consistency & Clarity
    - Centralize repeated calls or operations into one place.
    - Use descriptive variable names that communicate intent rather than technical detail.
    - Keep the flow of the function short, consistent, and easy to scan.
    - Use blank lines to separate logical sections within a method, such as setup, distinct processing phases, and completion. Keep tightly related statements together; avoid both an uninterrupted wall of code and a blank line after every statement.

# Agent Guidelines

This is an ASP.NET Core web application using .NET 11, Blazor Server, Fluent UI, Entity Framework Core with PostgreSQL, and Microsoft.Extensions.AI.

## Key commands

### In sandbox

Use `-m:1` with `dotnet` commands; ie `dotnet restore -m:1`. Socket creation is blocked and multi-node MSBuild will fail.

### Local app startup

- Follow [the setup and startup instructions](README.md#setup-steps). VS Code's [Install dependencies task](.vscode/tasks.json) runs `pnpm run setup` when it creates a worktree; let it finish before starting Aspire. For worktrees created elsewhere or missing dependencies, run `pnpm run setup` from the repository root; the AppHost uses `WithPnpm(install: false)`.
- For a linked worktree, use `aspire start --isolated --apphost StepWise.AppHost/StepWise.AppHost.csproj --format Json --non-interactive` and open the returned dashboard URL immediately when requested.
- Wait for the resources needed for the task, then confirm their current state once; a successful wait can precede a process exiting. Inspect logs or command help only when a failure or uncertainty calls for it, rather than running a broad diagnostic sequence for routine startup.
- `aspire ps` lists running AppHosts and does not accept `--apphost`; use `aspire describe <resource> --apphost StepWise.AppHost/StepWise.AppHost.csproj --format Json --non-interactive` for this application's resource state and endpoints.
- Run hosted integration tests and interactive Aspire smoke checks sequentially in a worktree. The test fixtures register AppHosts with the same project path, so overlapping runs can make `aspire wait` or `aspire describe` select a test host and report that `server` is missing. Let the tests finish before discovering application resources; this is not an application startup failure.

## Tech Stack Conventions

### ASP.NET Core & Blazor
- Use minimal API style where appropriate
- Keep feature composition explicit in `Program.cs`; feature-owned service registration belongs in `<Feature>Feature.cs` (see `specs/server-feature-conventions.md`).
- Use `AddServiceDefaults()` from Aspire for consistent configuration
- For Blazor components, prefer inline `@code` blocks unless the code is substantial
- Use Fluent UI components (`Microsoft.FluentUI.AspNetCore.Components`)
- Prefer `Immediate` mode for Blazor components

### Framework-Aligned Implementation
- Prefer framework and platform primitives over manual coordination: Fluent components for UI structure, flexbox/grid/intrinsic sizing for layout, EF Core for data access patterns, DI lifetimes for service ownership, and built-in ASP.NET Core/Blazor lifecycle features where they fit.
- Let the layout engine do layout work. Prefer natural flow, flex/grid constraints, intrinsic sizing, and `min-height: 0` for nested scroll regions over manual size math.
- Hard-coded viewport/header/footer calculations like `calc(100dvh - 86px)` are usually a smell, especially when size assumptions spread down a component hierarchy.
- Keep scroll ownership explicit and local: the app shell should define the viewport boundary, and individual regions should scroll only where the UI intentionally needs it.
- If a layout needs a fixed cap, keep it close to the component that owns the UX constraint and avoid making parent/child components coordinate magic numbers.
- Before adding custom plumbing, ask whether the framework already has a convention, component, configuration point, or lifecycle hook for the job.

### UI Data Loading
- Avoid request waterfalls. Start independent requests in parallel as soon as their inputs are available. For example, load organization details and memberships at sign-in alongside workspace resolution, not after the workspace shell mounts.
- When one request depends on the result of another, consider combining those reads in a backend for frontend (BFF) to reduce browser round trips.

### Entity Framework Core
- Use `DbContextPool` for better performance
- Configure the model in `OnModelCreating` using the fluent API by calling extension methods in the feature area
- Use migrations; don't use `EnsureCreated()` in production paths
- Navigation properties are fine; don't over-optimize for "purity"

### Dependency Injection
- Register services with the appropriate lifetime (scoped for request-bound, singleton for stateless)
- Use primary constructors for injection
- Use primary-constructor parameters directly; avoid private fields or properties that merely alias them. Keep explicit members only for meaningful behavior, such as derived values or intentional snapshots. Don't reassign injected dependencies.
- Don't create interfaces just because "you might need to mock it" - create them when you actually need them

### Microsoft.Extensions.AI
- Use `IChatClient` for AI interactions
- Configure via Aspire's `AddAzureOpenAIClient` and `AddChatClient`
- Use streaming responses where appropriate for better UX

## Project Architecture

We are using a flat-ish Feature-Sliced Design (FSD).

## Code Style

### Do
```csharp
// Primary constructors
public class OrderService(StepWiseDbContext db, ILogger<OrderService> logger)
{
    public async Task<Order?> GetOrder(Guid id) => await db.Orders.FindAsync(id);
}

// Collection expressions
List<string> items = ["apple", "banana", "cherry"];

// Pattern matching
if (result is { Success: true, Data: var data })
{
    // use data
}

// Target-typed new
private readonly Dictionary<string, int> _cache = new();

// Early returns
public async Task<IResult> HandleRequest(Request req)
{
    if (req.Id == Guid.Empty) return Results.BadRequest("Invalid ID");

    var item = await db.Items.FindAsync(req.Id);
    if (item == null) return Results.NotFound();

    return Results.Ok(item);
}
```

### Don't
```csharp
// ❌ Unnecessary interface
public interface IOrderService { }
public class OrderService : IOrderService { }

// ❌ Over-defensive returns
public IReadOnlyList<Order> GetOrders() => _orders.ToList().AsReadOnly();

// ❌ Excessive null checking for internal code
if (order != null && order.Items != null && order.Items.Count > 0)

// ❌ Repository pattern over EF Core
public class OrderRepository : IRepository<Order> { }

// ❌ Sealed everything
public sealed class OrderService { }
```

## File Organization

- **Top-level projects** - Use `StepWise.<Name>/` folders, matching the .NET project name where present (for example, `StepWise.Server/StepWise.Server.csproj` and `StepWise.Server.Tests/StepWise.Server.Tests.csproj`). JavaScript projects follow the same folder convention; npm package names are independent and retain their ecosystem naming.
- **Internal folders** - Preserve feature and framework folder names within each project; this convention applies to project roots, not every directory.

- **Feature folders** - Group related code by feature (e.g., `Ordering/`, `Calling/`, `Admin/`)
- **Tests alongside code** - Use `.test.cs` suffix, excluded from Release builds via `.csproj`
- **Design documentation** - Keep designs spanning features in `/specs`; put lasting feature-specific guidance in that feature's `README.md` when useful.
- **Work records** - Track scoped work in `specs/work/YYYY-MM-DD-short-name/README.md`, using its start date. Keep scope, phases, status, validation, and reviews there; record lessons and suggested follow-ups in `retro.md`. Keep the path stable after completion and mark the status in the README.

## Testing

- Tests live alongside the code they test with a `.test.cs` suffix
- Use xUnit
- Test behavior, not implementation details
- Don't mock EF Core - use the real DbContext with an in-memory or test database
- Focus tests on complex logic; simple CRUD doesn't need exhaustive testing

## Reviews

- Review test necessity as well as missing coverage. A test earns its place by catching a plausible regression with meaningful product or operational consequences, at a maintenance cost proportionate to that risk. Naming something it could catch is not sufficient; consider whether existing coverage or a simple build, startup, or smoke check already gives adequate confidence.
- Prefer permanent tests for failures that could silently compromise application results or important guarantees. Straightforward supporting plumbing usually needs verification during implementation, not ongoing regression coverage, unless there is a concrete reason to expect consequential regressions.
- Evaluate a test's incremental coverage. A few valuable assertions do not justify surrounding low-value machinery; preserve only behavior that existing tests do not adequately protect.
- Prefer tests of application outcomes and rules over assertions that mirror implementation choices. A test that mostly restates registrations, configuration values, or instrumentation structure should normally be omitted unless it protects a specific, consequential failure that would otherwise be easy to miss. Configuration and integration boundaries are not automatically worth testing just because StepWise owns them.
- Test StepWise's use of dependencies where our behavior is at risk, rather than rechecking the dependencies themselves. A real application save/reload can protect data integrity; a generic serializer roundtrip usually adds little. Favor tests that allow harmless implementation changes without assertion rewrites.
- Separate investigation checks from permanent regression tests. Temporary probes can establish that a change works without remaining in the suite. Remove or consolidate redundant and low-value tests; do not add tests merely because code was added or changed.

## Comments

- Explain **why**, not **what**
- Don't add comments that restate the code
- Use `// TODO:` for known incomplete work
- XML docs only for public APIs that genuinely need documentation

## Error Handling

- Let exceptions bubble up to global handlers for unexpected errors
- Use `Result<T>` patterns or return `null` for expected "not found" cases
- Log meaningful context, not just the exception message
- For structured logs that feed dashboards, monitors, or PR-reviewed observability, prefer the existing `[LoggerMessage]` helper pattern over inline `LogInformation`/`LogWarning` calls, and keep structured field names stable.
- Don't catch exceptions just to rethrow them

## Branching & Conditionals

- **Compute the difference, not the structure** - If two branches return the same shape with different values, compute the varying parts first, then have a single return/construction
- Avoid if/else blocks that duplicate large structures differing only in a few values
- Use `??` and `?.` to express defaults inline rather than branching

```csharp
// ✅ Good - compute the varying part, single construction
var menu = store?.MenuData?.RootElement ?? defaultMenu;
var name = store?.Company?.Name ?? store?.Name ?? "Default";
return new Context { Menu = menu, Name = name };

// ❌ Bad - duplicated structure in branches
if (store?.MenuData is null)
{
    return new Context { Menu = defaultMenu, Name = store?.Company?.Name ?? "Default" };
}
return new Context { Menu = store.MenuData.RootElement, Name = store.Company?.Name ?? store.Name };
```

# .NET Testing Conventions

## Repository Testing Style

- Keep tests near the code they validate (same feature area) with `.test.cs` suffix.
- Prefer behavior-focused test names like `Method_Scenario_ExpectedOutcome`.
- Use modern C# syntax already used in the repo (collection expressions, records, target-typed patterns where helpful).
- For JSON/schema shape assertions, prefer object-level comparison:
  - Build expected node with `JsonSerializer.SerializeToNode(new { ... })`
  - Compare with `JsonNode.DeepEquals(expected, actual)`
- Avoid over-fragmenting schema tests into many single-property assertions unless debugging a narrow mismatch.
- Use `ITestOutputHelper` and pretty JSON output when debugging serialized payloads.

## Workflow

### 1) Locate and mirror local style

1. Find neighboring tests in the same feature folder.
2. Match naming, setup structure, and assertion granularity.
3. Reuse existing helper patterns before adding new ones.

### 2) Add or update tests

1. Cover the intended behavior and one key edge case.
2. Keep fixtures minimal and explicit.
3. For serialization/schema tests, use stable deep object comparisons.

## Object Comparison in Tests

Prefer comparing objects to expected object shapes rather than asserting individual properties when validating JSON schemas or complex outputs. This provides a clearer picture of the overall structure and makes it easier to spot differences.

Use targeted assertions only for important invariants that should remain explicit (for example, non-nullable types should not include `"null"`).

### JSON/Schema Test Pattern

```csharp
var schema = options.GetJsonSchemaAsNode<MyType>();
var actual = Assert.IsType<JsonObject>(schema);

var expected = JsonSerializer.SerializeToNode(new
{
    type = "array",
    prefixItems = new object[]
    {
        new { type = "integer", title = "id" },
        new { type = "string", title = "name" }
    },
    items = false
});

Assert.True(JsonNode.DeepEquals(expected, actual));
```

### Object Comparison

Use xUnit `Assert.Equivalent` for comparing complex objects when appropriate. Avoid asserting individual properties unless they are critical to the test's intent.

`Assert.Equivalent` supports partial matches:

```csharp
var actual = new MyType { Id = 1, Name = "Test" };
var expected = new { Id = 1 };
Assert.Equivalent(expected, actual);
```

Or full expected conformance with strict:

```csharp
var actual = new MyType { Id = 1, Name = "Test" };
var expected = new MyType { Id = 1, Name = "Test" };
Assert.Equivalent(expected, actual, strict: true);
```

## Troubleshooting

- Test not discovered:
  - Confirm file suffix is `.test.cs`
  - Ensure test class/method visibility and `[Fact]` usage are correct
- JSON comparison fails:
  - Write pretty JSON to `ITestOutputHelper`
  - Compare expected/actual for ordering and nullability differences
- Filter run returns no tests:
  - Use class name filter first, then narrow to method name
