# WorkplaceOps

WorkplaceOps is an early-stage, full-stack workplace operations platform focused on helping businesses in Québec organize business information, evaluate structured operational and regulatory rules, and ultimately turn applicable requirements into actionable workflows.

The long-term product vision is a traceable flow from **business profile → business event → rule evaluation → obligations and actions → tasks → evidence and audit history**.

> **Project status (December 2026):** Active development; not production-ready. Business management, operational profiles, persisted rules and conditions, deterministic and explainable rule evaluation, persistent Business Events, and automatic rule evaluation triggered by operational profile changes are implemented. Rule evaluation, explanations, and profile updates are available through REST API endpoints; the newer workflows are not yet integrated into the React UI. Both planned Sprint 3 stories (OWPS-16 and OWPS-17) are implemented and manually verified. The latest local test run reported **105 passing tests** on December 26, 2026. Formal story and sprint status are managed separately in Jira.

---

## Implemented Features

### Business Management

- Create and list businesses through the API and React client.
- Retrieve individual business details.
- Persist data in Microsoft SQL Server using Entity Framework Core.

Each business currently stores a legal name, optional operating name, optional Québec Enterprise Number (NEQ), employee count, and creation timestamp.

### Business Operational Profiles

A business can have an associated operational profile containing:

- **Industry** (text)
- **LocationCount** (integer)
- **HasRemoteEmployees** (Boolean)
- **HasUnionizedEmployees** (Boolean)

Profiles can be created and retrieved through the API and displayed through the React client. Existing profiles can also be updated through the PUT API endpoint introduced in OWPS-16; the React client does not yet expose that update workflow.

### Regulatory Rules and Conditions

Rules are stored in SQL Server and include a title, optional description, version, active status, and creation timestamp.

Each rule can contain multiple persisted `RuleCondition` records. A condition specifies:

- **Field:** the business or profile property to evaluate
- **Operator:** the comparison to perform
- **ComparisonValue:** the expected value, stored as text and parsed as appropriate

The API supports creating rules, listing rules, retrieving a rule with its conditions, and adding conditions to an existing rule. Rule conditions are loaded with their parent rules through EF Core.

### Deterministic Rule Evaluation — OWPS-13 (Complete)

`RuleEvaluator` in `WorkplaceOps.Application` evaluates an in-memory `Rule` against a `Business` and an optional `BusinessOperationalProfile`.

**Supported fields**

| Field | Type | Supported operators |
| --- | --- | --- |
| `EmployeeCount` | Integer | `Equal`, `NotEqual`, `GreaterThan`, `GreaterThanOrEqual`, `LessThan`, `LessThanOrEqual` |
| `LocationCount` | Integer | All six integer operators |
| `HasRemoteEmployees` | Boolean | `Equal`, `NotEqual` |
| `HasUnionizedEmployees` | Boolean | `Equal`, `NotEqual` |
| `Industry` | String | `Equal`, `NotEqual` (case-insensitive) |

**Current evaluation behavior**

- An inactive rule or a rule with no conditions returns `false`.
- All conditions are combined with **AND** logic; every condition must pass.
- Missing operational profiles, invalid comparison values, and unsupported operators cause the affected condition to evaluate to `false`.
- Industry comparisons use `StringComparison.OrdinalIgnoreCase`.
- Evaluation uses deterministic C# logic; **no AI is involved**.
- `Evaluate()` returns `bool` (`true` or `false`); `EvaluateApplicability()` converts that result into `RuleApplicability.Applicable` or `RuleApplicability.NotApplicable`. The REST API returns the applicability value as a readable string.

For example, a rule requiring `EmployeeCount >= 20`, `Industry == "Retail"`, and `HasRemoteEmployees == true` matches only when all three conditions are satisfied.

> Rule definitions and examples in this project are development fixtures; they should not be interpreted as verified legal requirements for Québec businesses.

---

### Explainable Rule Evaluation — OWPS-14 (Complete)

`RuleEvaluator.EvaluateWithExplanation()` reuses the deterministic condition-comparison logic introduced in OWPS-13 and evaluates every condition of an active rule, rather than stopping at the first failed condition.

Two C# records in `WorkplaceOps.Application.Rules` represent the structured result:

- `RuleEvaluationResult`: overall applicability, a human-readable explanation, and the collection of condition results.
- `RuleConditionEvaluationResult`: evaluated field, operator, actual value, expected value, satisfaction status, and individual explanation.

The explanation endpoint retrieves the persisted rule, business, and optional operational profile through `RuleService.ExplainRuleForBusinessAsync()`. It returns readable enum names and preserves the original basic evaluation endpoint.

**Evaluation behavior**

- All conditions must match for an active rule with conditions to be `Applicable`.
- Every evaluated condition is reported, including conditions after a failure.
- Overall explanations distinguish single-condition results from multiple-condition results.
- Inactive rules and rules without conditions return `NotApplicable`, a specific explanation, and an empty condition collection.
- Missing actual values are represented as `null` and described as unavailable. A failed condition means the engine could not establish satisfaction; it does not necessarily establish a real-world regulatory conclusion.

**Example response excerpt** from a manually verified test rule with three conditions (resource IDs omitted):

```json
{
  "applicability": "NotApplicable",
  "explanation": "The rule does not apply because 1 of 3 conditions failed.",
  "conditions": [
    {
      "field": "EmployeeCount",
      "operator": "GreaterThanOrEqual",
      "actualValue": "29",
      "expectedValue": "20",
      "isSatisfied": true,
      "explanation": "EmployeeCount: actual value '29' matched the condition 'GreaterThanOrEqual 20'."
    },
    {
      "field": "Industry",
      "operator": "Equal",
      "actualValue": "Technology",
      "expectedValue": "Technology",
      "isSatisfied": true,
      "explanation": "Industry: actual value 'Technology' matched the condition 'Equal Technology'."
    },
    {
      "field": "HasUnionizedEmployees",
      "operator": "Equal",
      "actualValue": "false",
      "expectedValue": "true",
      "isSatisfied": false,
      "explanation": "HasUnionizedEmployees: actual value 'false' failed the condition 'Equal true'."
    }
  ]
}
```

Explanations are generated by C# logic, not AI. They describe the evaluation at request time; persistent evaluation history and audit trails remain planned capabilities.

---

### Business Event Domain Model — OWPS-15 (Complete)

The Business Events foundation represents changes to a business as structured records, supporting event-triggered rule evaluation and preparing the platform for further downstream processing.

`BusinessEvent` and `BusinessEventType` are defined in `WorkplaceOps.Domain.Events`.

| Property | C# type | Purpose |
| --- | --- | --- |
| `Id` | `Guid` | Unique event identifier |
| `BusinessId` | `Guid` | Foreign key referencing the affected business |
| `EventType` | `BusinessEventType` | Identifies the type of change |
| `OccurredAtUtc` | `DateTime` | Timestamp intended to represent the occurrence in UTC |
| `EventData` | `string?` | Optional payload, capable of carrying JSON |
| `Business` | `Business?` | Navigation property to the associated business |

The initial event types correspond to fields supported by the existing Rules Engine:

| Event type | Stored enum value |
| --- | ---: |
| `EmployeeCountChanged` | 1 |
| `IndustryChanged` | 2 |
| `LocationCountChanged` | 3 |
| `RemoteEmployeesStatusChanged` | 4 |
| `UnionizedEmployeesStatusChanged` | 5 |

**Illustrative domain-model payload** for an employee-count change (OWPS-15 example, not an implemented employee-count recording workflow):

```json
{
  "previousEmployeeCount": 19,
  "newEmployeeCount": 25
}
```

The payload is intentionally flexible; JSON validity, event-specific payload schemas, UTC enforcement, and event immutability are not yet enforced by the entity.

**EF Core and SQL Server**

- `AppDbContext.BusinessEvents` exposes the event entity to EF Core.
- A business can reference multiple events via `Business.BusinessEvents`; each persisted event must reference an existing business.
- The relationship uses `DeleteBehavior.Restrict` (SQL Server `ON DELETE NO ACTION`) to prevent cascading deletion of event history.
- Migration `20261130042929_AddBusinessEvents` creates the `BusinessEvents` table with its primary key, required foreign key to `Businesses.Id`, and index on `BusinessId`.
- The migration was successfully applied to the local SQL Server database, and the EF Core migration list confirmed it was applied.

This completes the domain model and database foundation. OWPS-16 builds on it to record operational profile changes, and OWPS-17 uses those events to trigger relevant rule evaluations. Dedicated event retrieval APIs and comprehensive audit-trail functionality remain planned.

---

### Automatic Operational Profile Change Recording — OWPS-16 (Complete)

Existing operational profiles can be updated through `PUT /api/BusinessOperationalProfiles/business/{businessId}`. Relevant changes generate one `BusinessEvent` per changed property, and the updated profile and events are persisted together.

**Change detection and event generation**

| Profile property | Event type |
| --- | --- |
| `Industry` | `IndustryChanged` |
| `LocationCount` | `LocationCountChanged` |
| `HasRemoteEmployees` | `RemoteEmployeesStatusChanged` |
| `HasUnionizedEmployees` | `UnionizedEmployeesStatusChanged` |

- `BusinessOperationalProfileChangeDetector` compares the existing profile with the incoming update request.
- `BusinessOperationalProfileEventFactory` creates events before the profile is modified. Each event has a new GUID, the affected business identifier, its event type, and a UTC occurrence timestamp shared by events generated during the same update.
- The generic event construction helper serializes previous and new values using `System.Text.Json`, preserving JSON string, number, Boolean, and null values.
- `BusinessOperationalProfileService.UpdateBusinessOperationalProfileAsync()` returns the existing profile in a structured update result without saving when no relevant changes are detected. OWPS-17 adds the `NotRequired` evaluation status to this path.
- `BusinessOperationalProfileRepository.UpdateWithEventsAsync()` attaches the detached profile, marks the four operational properties as modified, adds the events, and calls `SaveChangesAsync()` once. With EF Core's default SQL Server transaction behavior, the profile update and event inserts are committed together or fail together.

**Update request example** (all operational fields should be supplied):

```json
{
  "industry": "Technology",
  "locationCount": 5,
  "hasRemoteEmployees": true,
  "hasUnionizedEmployees": false
}
```

For a location-count change from 2 to 5, the generated event has type `LocationCountChanged` (3) and the following payload:

```json
{
  "previousValue": 2,
  "newValue": 5
}
```

This consistent payload format is used for all four implemented operational profile event types. The business identifier comes from the route; the existing profile identifier, business identifier, and creation timestamp are preserved. The request validates the industry length (maximum 200 characters) and location count (1–10,000).

**Current behavior and limitations**

- Industry comparison is case-insensitive. Capitalization-only updates are no-ops; capitalization can still be saved alongside another relevant change. Whitespace and empty-string normalization are not implemented.
- Profile creation and employee-count changes do not generate events through this update workflow.
- The PUT operation is a full-profile update, not a partial PATCH; omitted Boolean values default to false.
- Optimistic concurrency control is not implemented. Simultaneous updates can overwrite changes and produce event history based on stale previous values.
- Automatic rule evaluation from recorded events is implemented in OWPS-17 (see below). Dedicated event-history APIs, frontend update integration, and automated database integration tests remain outstanding.

---

### Event-triggered Rule Evaluation — OWPS-17 (Complete)

Relevant operational profile changes now automatically initiate deterministic rule evaluation for the affected business. The application evaluates only active rules with conditions that reference at least one field affected by the generated events.

**Application components**

- `RelevantRuleSelector` maps supported event types to rule-condition fields, using a set of affected fields to select relevant active rules without repeating a rule for multiple matching events. Unknown event types do not select rules.
- `BusinessEventRuleEvaluator.EvaluateEventsAsync()` validates that all events belong to the affected business, loads its business and current operational profile, retrieves rules with their conditions, and evaluates the selected rules using `RuleEvaluator.EvaluateWithExplanation()`. An empty event batch returns no evaluations.
- `BusinessEventRuleEvaluationResult` associates each evaluated rule and affected business with its structured evaluation result.
- `BusinessOperationalProfileUpdateResult` carries the saved profile, evaluation status, evaluation results, and an optional evaluation exception for internal handling.

| Event type | Affected condition field |
| --- | --- |
| `EmployeeCountChanged` | `EmployeeCount` |
| `IndustryChanged` | `Industry` |
| `LocationCountChanged` | `LocationCount` |
| `RemoteEmployeesStatusChanged` | `HasRemoteEmployees` |
| `UnionizedEmployeesStatusChanged` | `HasUnionizedEmployees` |

Employee-count event selection is supported; automatic recording of employee-count changes is not yet implemented. Relevance is determined by the event type, while applicability is calculated from the current business and operational profile. Once a rule is selected, all of its conditions are evaluated, not just the affected ones.

**Processing sequence**

```text
PUT operational profile
    -> Detect relevant changes and generate events
    -> Save profile and events together
    -> Select affected active rules
    -> Evaluate each selected rule against current business data
    -> Return profile with evaluation status; log evaluation outcomes
```

The profile update and event persistence must succeed before evaluation begins. Evaluation runs within the same HTTP request, after persistence, using the existing application services and dependency injection. A no-change update bypasses persistence and evaluation.

**API contract and error handling**

The PUT endpoint preserves its HTTP 200 profile response body and adds the `X-Rule-Evaluation-Status` response header.

| Header value | Meaning |
| --- | --- |
| `NotRequired` | No relevant profile changes; no events or rule evaluation required. |
| `Completed` | Profile and events saved; evaluation completed, including when zero relevant rules were found. |
| `Failed` | Profile and events saved, but subsequent rule evaluation failed. |

The controller logs the number of evaluated rules and their applicability results on completion; evaluation failures are logged with the exception. A non-cancellation evaluation failure does not undo an already-persisted profile and its events. Persistence failures prevent evaluation and propagate as errors; cancellation is not converted into an evaluation failure. Missing profiles continue to return HTTP 404.

**Current limitations**

- Evaluation results are returned internally and logged; they are not persisted as evaluation history or included in the profile response body.
- No background event consumer, automatic retry, or outbox is implemented. Resubmitting an unchanged profile after an evaluation failure does not retry the evaluation.
- The React client does not yet expose this workflow, and the existing concurrency limitations remain.

---

## Automated Tests

`WorkplaceOps.Tests` uses **xUnit** to test rule evaluation, the Business Event domain model, operational profile change detection, event generation, relevant rule selection, and event-triggered evaluation workflows independently from the HTTP pipeline, frontend, and SQL Server. Application workflow tests use in-memory repository test doubles.

The current test suite includes **105 passing test cases** (reported during local development on December 26, 2026), covering:

- Employee count and location count comparisons
- Remote and unionized employee Boolean comparisons
- Case-insensitive industry matching
- Multiple conditions with AND semantics
- Inactive rules and rules without conditions
- Missing operational profiles
- Invalid comparison values and unsupported operators
- All six integer comparison operators, including boundary cases
- Explicit `Applicable` and `NotApplicable` result mapping
- Human-readable explanations for matching conditions and mixed matched/failed conditions
- Explanation behavior for missing operational profiles, inactive rules, and rules without conditions
- Business Event property assignment and business reference
- JSON payload parsing and expected employee-count values
- In-memory one-to-many business/event relationship
- Operational profile change detection (15 cases): unchanged profiles, individual and simultaneous property changes, case-insensitive industry comparisons, and nullable industry transitions
- Event Factory behavior (7 cases): no-op updates, event identity and type, shared UTC timestamps, unique identifiers, and typed JSON payloads including nullable industry and Boolean transitions
- Relevant rule selection (15 cases): supported event-to-field mappings, active rules, unrelated and unsupported events, and overlapping affected fields
- Event-triggered rule evaluation (12 cases): affected-business validation, empty event batches, relevant and irrelevant rules, multiple events and conditions, and structured applicability results
- Operational profile service workflows (8 cases): successful updates and evaluation, no-op updates, missing profiles, persistence failures, and evaluation failures after successful persistence

Run the tests from the repository root:

```powershell
dotnet test .\WorkplaceOps.Tests\WorkplaceOps.Tests.csproj
```

The test count is a development snapshot, not a claim of complete application or integration-test coverage. The OWPS-15, OWPS-16, and OWPS-17 unit and application tests verify in-memory behavior. Test doubles simulate persistence and evaluation failures; these tests do not exercise EF Core persistence, SQL Server transaction rollback, or the HTTP pipeline. Manual development scenarios were used to check selected database and API behaviors separately.

### Manual API Verification

The rule-evaluation endpoint was manually verified through Swagger against persisted SQL Server records:

- **200 OK / Applicable:** an employee-count rule matched a business with 29 employees against a threshold of 20.
- **200 OK / NotApplicable:** the same rule did not match a business with 11 employees.
- **404 Not Found:** a nonexistent rule ID returned `Rule not found.`.
- **404 Not Found:** a nonexistent business ID returned `Business not found.`.
- **200 OK / Applicable:** a persisted Industry = Technology condition matched a business's persisted operational profile.

The OWPS-14 explanation endpoint was subsequently verified through seven manual Swagger scenarios (including a regression check of the original evaluation endpoint):

| Scenario | Verified result |
| --- | --- |
| Matching employee-count condition | 200 OK — Applicable; matching condition explained |
| Failing employee-count condition | 200 OK — NotApplicable; failed condition explained |
| Three conditions with mixed outcomes | 200 OK — NotApplicable; two matched and one failed |
| Matching industry condition from operational profile | 200 OK — Applicable; profile value explained |
| Nonexistent rule | 404 Not Found — Rule not found. |
| Nonexistent business | 404 Not Found — Business not found. |
| Original OWPS-13 evaluation endpoint | 200 OK — original applicability-only response preserved |

These are **manual API smoke tests**, not automated integration tests.

### Operational Profile Update and Event Persistence — Manual Verification

OWPS-16 was manually exercised through Swagger and SQL Server Management Studio (SSMS) on December 1, 2026. The first two requests produced five historical events for a development business: one location-count change (2 to 5), followed by four simultaneous property changes. The original event was retained and the four newer events shared the same occurrence timestamp.

| Scenario | Reported result |
| --- | --- |
| Single location-count change | HTTP 200; one persisted event with correct previous/new values; profile updated |
| Four simultaneous property changes | HTTP 200; four additional events, distinct IDs and shared timestamp; five historical events retained |
| Unchanged profile | Event count remained five |
| Capitalization-only industry change | Event count remained five |
| Nonexistent operational profile | HTTP 404 |
| Invalid location count | HTTP 400 |
| Deliberately rejected event insert | Reported successful failure-path check: profile and event history remained consistent |

The failure-path scenario used a temporary SQL Server check constraint to reject a specific event insert. The constraint is for local testing only and is not part of the committed schema; it must be removed after testing. These are manual checks, not automated integration tests. The rollback scenario confirms reported final-state consistency, not the exact SQL statement execution order.

### Event-triggered Rule Evaluation — Manual Verification

OWPS-17 was manually exercised through Swagger, the backend logs, and SSMS on December 26, 2026. The development business began with five persisted events from OWPS-16.

| Scenario | Reported result |
| --- | --- |
| Change industry from Retail to Technology | HTTP 200; `Completed`; two relevant rules evaluated as Applicable; one new IndustryChanged event (six total) |
| Resubmit the identical profile | HTTP 200; `NotRequired`; event count remained six |
| Change location count from 8 to 9, with no relevant stored location-count rule | HTTP 200; `Completed`; backend logged zero evaluated rules; one new LocationCountChanged event (seven total) |
| Update a nonexistent operational profile | HTTP 404 — The specified operational profile does not exist. |

These manual checks establish the acceptance criteria: a relevant business event can initiate automatic evaluation, and relevant rules are evaluated for the affected business. The industry-only update selected the two rules containing an industry condition, excluding the employee-count-only rule. Save and evaluation failure paths are covered by application tests using test doubles; they were not newly exercised against SQL Server in the OWPS-17 manual verification.

### Dependency Security Maintenance

During Sprint 2, the SQL Server driver was explicitly updated to `Microsoft.Data.SqlClient` 6.1.8, resolving the reported vulnerable `System.Security.Cryptography.Pkcs` dependency to 9.0.21. Frontend dependency updates were applied with `npm audit fix` and committed in the npm lockfile.

At the maintenance verification in November 2026, the solution built without reported warnings, the frontend production build and lint check succeeded, and npm reported zero known vulnerabilities. Subsequent frontend lockfile updates addressed reported advisories affecting cross-spawn, minimatch, and semver. These are point-in-time results, not a guarantee of ongoing security.

To check dependencies locally:

```powershell
dotnet list .\WorkplaceOps.Infrastructure\WorkplaceOps.Infrastructure.csproj package --vulnerable --include-transitive
dotnet list .\WorkplaceOps.Api\WorkplaceOps.Api.csproj package --vulnerable --include-transitive
cd .\WorkplaceOps.Client
npm audit
```

---

## Architecture

WorkplaceOps is organized into separate projects with clear responsibilities:

```text
WorkplaceOps.Client (React + Vite)
              |
          HTTP / JSON
              v
WorkplaceOps.Api (ASP.NET Core)
              |
              v
WorkplaceOps.Application (services, rule evaluation, event generation and selection)
         |                             |
         v                             v
WorkplaceOps.Domain              Repository interfaces
(entities and enums)                    ^
                                       |
                            WorkplaceOps.Infrastructure
                            (EF Core repositories, migrations)
                                       |
                                       v
                              Microsoft SQL Server

WorkplaceOps.Tests -> Domain + Application
```

### Solution Structure

```text
WorkplaceOps/
├── WorkplaceOps.Api/
├── WorkplaceOps.Application/
├── WorkplaceOps.Client/
├── WorkplaceOps.Domain/
├── WorkplaceOps.Infrastructure/
├── WorkplaceOps.Tests/
└── WorkplaceOps.slnx
```

| Project | Responsibility |
| --- | --- |
| `WorkplaceOps.Domain` | Business, operational-profile, rule, rule-condition, and business-event models and enums |
| `WorkplaceOps.Application` | Application services, request models, repository contracts, `RuleEvaluator`, structured evaluation results, profile change detection, Event Factory, `RelevantRuleSelector`, and `BusinessEventRuleEvaluator` |
| `WorkplaceOps.Infrastructure` | EF Core `AppDbContext`, SQL Server repositories, and database migrations |
| `WorkplaceOps.Api` | REST controllers, dependency injection, Swagger/OpenAPI configuration, and rule evaluation status and outcome logging |
| `WorkplaceOps.Client` | React interface for businesses and operational profiles |
| `WorkplaceOps.Tests` | xUnit tests for application and domain behavior |

### Technology Stack

- **Backend:** C#, .NET 10, ASP.NET Core Web API, Entity Framework Core 10, LINQ
- **Frontend:** React 19, JavaScript, Vite 8, HTML, CSS, ESLint
- **Database:** Microsoft SQL Server, SQL, EF Core migrations
- **Testing:** xUnit, Microsoft.NET.Test.Sdk, coverlet collector
- **Development:** Visual Studio, Git/GitHub, PowerShell, Swagger/OpenAPI, npm
- **Project management:** Jira

---

## Current API Surface

These endpoints are implemented:

| Method | Endpoint | Purpose |
| --- | --- | --- |
| `POST` | `/api/Businesses` | Create a business |
| `GET` | `/api/Businesses` | List businesses |
| `GET` | `/api/Businesses/{id}` | Retrieve a business |
| `POST` | `/api/BusinessOperationalProfiles` | Create a profile |
| `GET` | `/api/BusinessOperationalProfiles/business/{businessId}` | Retrieve a profile by business |
| `PUT` | `/api/BusinessOperationalProfiles/business/{businessId}` | Update a profile, atomically persist relevant change events, evaluate affected rules, and report evaluation status in `X-Rule-Evaluation-Status` |
| `POST` | `/api/Rules` | Create a rule |
| `GET` | `/api/Rules` | List rules |
| `GET` | `/api/Rules/{id}` | Retrieve a rule, including conditions |
| `POST` | `/api/Rules/{ruleId}/conditions` | Add a rule condition |
| `GET` | `/api/Rules/{ruleId}/evaluate/{businessId}` | Return basic applicability for a stored rule and business |
| `GET` | `/api/Rules/{ruleId}/explain/{businessId}` | Return applicability, overall explanation, and individual condition results |

Both evaluation endpoints return HTTP 404 with a resource-specific message when the rule or business does not exist. A successfully evaluated non-applicable rule returns HTTP 200.

**Not implemented yet:** React profile-update, rule-evaluation and explanation interfaces, dedicated Business Event retrieval endpoints, persistent evaluation history, reliable asynchronous event processing and retries, and automated API integration tests.

---

## Local Development

### Prerequisites

- .NET 10 SDK
- Node.js and npm
- Microsoft SQL Server
- A configured local SQL Server connection string for `WorkplaceOps.Api`

The current development setup uses local SQL Server with Windows authentication. Ensure SQL Server is running and the configured connection is accessible.

### Run the Backend

From the repository root:

```powershell
dotnet run --project .\WorkplaceOps.Api\WorkplaceOps.Api.csproj
```

Default local HTTP address: **http://localhost:5158**

Swagger UI (Development environment): **http://localhost:5158/swagger**

### Run the Frontend

Open a second terminal at the repository root:

```powershell
cd .\WorkplaceOps.Client
npm install
npm run dev
```

Configured Vite address: **http://localhost:64178**

The API's current development CORS policy allows requests from `http://localhost:64178`. If the frontend runs on a different port, the API CORS configuration must be updated accordingly.

### Build and Test

From the repository root:

```powershell
dotnet build .\WorkplaceOps.slnx
dotnet test .\WorkplaceOps.Tests\WorkplaceOps.Tests.csproj
```

From `WorkplaceOps.Client`:

```powershell
npm run build
npm run lint
```

### Database

The project uses EF Core migrations for businesses, operational profiles, rules, rule conditions, and business events. Five migrations have been applied to the local development database, including `20261130042929_AddBusinessEvents`.

The database is not provisioned automatically by starting the React client. Apply the relevant migrations to your configured local SQL Server database before using persistence-backed endpoints:

```powershell
dotnet ef database update --project .\WorkplaceOps.Infrastructure --startup-project .\WorkplaceOps.Api
dotnet ef migrations list --project .\WorkplaceOps.Infrastructure --startup-project .\WorkplaceOps.Api
```

Review generated migrations before applying them.

---

## Project Management & Development Workflow

WorkplaceOps follows an iterative, Scrum-inspired development approach. Jira is used to organize the product backlog, plan sprints, define user stories and acceptance criteria, and track implementation progress.

| Tool | Purpose |
| --- | --- |
| Jira — WorkplaceOps (`OWPS`) | Backlog, sprint planning, user stories, acceptance criteria, and progress tracking |
| Git and GitHub | Version control, incremental commits, and source-code history |
| xUnit, Swagger, and SSMS | Automated tests and manual feature verification |

Development is organized around individual Jira work items:

1. Define the user story and its acceptance criteria.
2. Implement the feature incrementally, using test-driven development (TDD) where appropriate.
3. Build the solution and run automated regression tests.
4. Verify API and database behavior manually where relevant.
5. Commit the changes with the corresponding Jira work item key, update documentation, and close the work item after its acceptance criteria are met.

Git commit messages include the relevant Jira key to maintain traceability between planned work and implementation. For example:

```text
Feat: integrate automatic event-triggered rule evaluation (OWPS-17)
Test: cover operational profile rule evaluation workflow (OWPS-17)
Docs: finalize event-triggered rule evaluation documentation (OWPS-17)
```

The Jira workspace remains separate from the public repository. A direct Jira–GitHub integration is planned to automate development-activity linking; the existing commit naming convention already establishes a consistent reference to each work item.

---

## Development Roadmap

### Rules Engine

- **OWPS-10 — Define Rule model:** Complete
- **OWPS-11 — Persist Rules:** Complete
- **OWPS-12 — Define Rule conditions:** Complete
- **OWPS-13 — Evaluate Rule against Business profile:** Complete — deterministic rule evaluation, explicit applicability result, and REST API integration
- **OWPS-14 — Explain Rule evaluation:** Complete — human-readable overall explanations, matched/failed condition details, and REST API integration

### Sprint 2 — Rules & Events

- **OWPS-14 — Explain Rule evaluation:** Implementation complete; both acceptance criteria verified through Swagger
- **OWPS-15 — Define Business Event domain model:** Complete — domain entity, event types, business relationship, timestamp, payload, domain tests, and applied EF Core migration

Both planned Sprint 2 stories are implemented. Sprint closure is managed separately in Jira.

### Sprint 3 — Business Events

- **OWPS-16 — Record Operational Profile changes:** Complete — relevant change detection, typed event generation, transactional persistence, PUT endpoint, automated unit tests, and manual SQL Server verification
- **OWPS-17 — Trigger Rule evaluation from Business Event:** Complete — relevant rule selection, automatic deterministic evaluation after profile/event persistence, evaluation status header and logging, 35 additional automated test cases, and manual API/database verification

Both planned Sprint 3 stories are implemented. Formal story and sprint closure are managed separately in Jira.

### Broader Platform

Planned capabilities include:

- Persistent rule evaluation history and operational-impact determination
- Obligations, actions, workflows, and task assignment
- Evidence collection and audit trails
- Threshold monitoring
- Authentication, authorization, and tenant isolation
- Notifications, reliable asynchronous event processing, and retries
- Optimistic concurrency control, additional validation, and automated integration tests
- Security hardening, CI/CD, production configuration, and deployment

These features remain on the roadmap and are **not** represented as currently implemented.

---

## Development Purpose

WorkplaceOps is being developed as both a potential product and a substantial software engineering project. It provides hands-on experience in domain modeling, layered architecture, REST API design, EF Core, SQL Server, React, deterministic rule engines, event-driven domain modeling, event-triggered processing, and automated testing.

## Disclaimer

WorkplaceOps is intended to support workplace operations and administrative organization. It is not a source of legal, accounting, tax, or other professional advice, and it is not currently production-ready.

## License

No open-source license is currently provided for this repository.

The source code is publicly available for portfolio and review purposes. No permission for redistribution, modification, or commercial reuse is granted unless explicitly stated otherwise.
