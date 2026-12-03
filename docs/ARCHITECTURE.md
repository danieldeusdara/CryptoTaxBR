# CryptoTax BR — Technical Architecture

**Version:** 0.1  
**Status:** Baseline for MVP  
**Runtime:** .NET 10 LTS  
**UI:** Blazor Web App (Interactive Server initially)  
**Database:** PostgreSQL  
**Deployment:** Single-user/local or private cloud initially

## 1. Architectural decisions

### ADR-001: Modular monolith
One deployable application with explicit modules. Avoid microservices until scaling or team boundaries justify them.

### ADR-002: Clean Architecture at solution level
Dependencies point inward:
- Domain: no dependencies on infrastructure/UI.
- Application: depends on Domain.
- Infrastructure: implements interfaces defined inward.
- Web: composition root, UI and application invocation.

Do not create layers or abstractions without a clear reason. Prefer feature-oriented use cases.

### ADR-003: Blazor Web App
Use Blazor Web App with Interactive Server for MVP. It provides a productive .NET-only stack. Keep UI components thin and invoke application services/use cases. If later needed, add API endpoints for external clients without moving domain rules.

### ADR-004: PostgreSQL
Use PostgreSQL from the start. Decimal precision, constraints, relational integrity and future scale are valuable. Local development uses Docker Compose.

### ADR-005: Source data is immutable
Raw imported files and source transaction payloads are retained. Normalized records and corrections are linked to evidence. Reprocessing creates a new processing version rather than destroying source evidence.

### ADR-006: Decimal arithmetic
Use `decimal` in C# and PostgreSQL `numeric`. Do not use `double`/`float` for asset quantities, fiat values, rates or accounting calculations.

### ADR-007: Tax engine is isolated and versioned
Accounting outputs and tax outputs are separate. Tax calculations consume accounting facts and a versioned tax policy. Tax rules include jurisdiction, effective period, legal source and version.

### ADR-008: Single user, SaaS-ready
MVP authentication can be local/single-user. Include a stable OwnerId/AccountId scope in user-owned data where practical, but do not introduce complex multi-tenant infrastructure now. Future tenancy must be enforced at application and database levels.

## 2. Solution structure

Suggested solution:

```text
CryptoTaxBR.sln
src/
  1. Presentation/
    CryptoTaxBR.Web/
      Components/
      Pages/
      Layout/
      Authentication/
      Endpoints/
      DependencyInjection/
  2. Application/
    CryptoTaxBR.Application/
      Abstractions/
      Assets/
      Wallets/
      Imports/
      Transactions/
      Reconciliation/
      Accounting/
      Tax/
      Reporting/
  3. Domain/
    CryptoTaxBR.Domain/
      Common/
      Assets/
      Transactions/
      Accounting/
      Reconciliation/
      Tax/
  4. Infra/
    CryptoTaxBR.Infrastructure/
      Persistence/
        Configurations/
        Migrations/
      Importers/
      Blockchain/
      Pricing/
      Jobs/
      Clock/
tests/
  CryptoTaxBR.Domain.Tests/
  CryptoTaxBR.Application.Tests/
  CryptoTaxBR.Infrastructure.Tests/
  CryptoTaxBR.Architecture.Tests/
```

Optional later:
- `CryptoTaxBR.Worker` if import workloads need a separately deployed process.
- `CryptoTaxBR.Contracts` only if external API consumers or separate deployables warrant it.

## 3. Dependency rules

```text
Web ───────────────► Application
Web ───────────────► Infrastructure (composition root only)

Infrastructure ────► Application
Infrastructure ────► Domain

Application ───────► Domain

Domain ────────────► no project dependencies
```

Forbidden:
- Domain references EF Core, HTTP, UI, provider SDKs.
- Application directly depends on blockchain vendor SDKs.
- UI calculates tax or cost basis.
- Importer writes directly to accounting balances.
- Tax engine mutates raw transaction data.

Architecture tests should enforce these boundaries.

## 4. Module responsibilities

### Assets
- Asset identity and metadata.
- Native coin vs token.
- Network and contract/mint address.
- Symbol/name and decimals.
- Symbol is not a globally unique identity.

### Accounts / Sources
- Exchange accounts.
- Wallets.
- Public addresses.
- Source provider metadata.

### Import
- File upload and batch lifecycle.
- CSV parser adapters.
- Raw row retention.
- Validation.
- Idempotency and duplicate detection.
- Import summary.

### Transactions
- Canonical transaction records.
- Transaction legs.
- Fees.
- Event time, source time and ingestion time.
- Status and classification.

### Reconciliation
- Candidate generation.
- Match evidence.
- Confidence score (explainable, not opaque).
- Manual acceptance/rejection.
- Own-transfer links.

### Accounting
- Ledger events.
- Acquisition lots or cost pools according to selected policy.
- Quantity balances.
- Allocations for disposals.
- Realized result.
- Rebuild/replay.

### Tax
- Tax rules and versions.
- Calculation input snapshot.
- Calculation results.
- Warnings.
- Jurisdiction and effective date.
- Legal reference.

### Reporting
- Holdings.
- Transaction ledger.
- Reconciliation.
- Realized result.
- Tax-preparation exports.

## 5. Processing pipeline

```mermaid
flowchart TD
    A[CSV Upload / Wallet Address] --> B[Import Batch]
    B --> C[Raw Source Records]
    C --> D[Parser / Provider Adapter]
    D --> E[Validation and Normalization]
    E --> F[Canonical Transactions and Legs]
    F --> G[Duplicate Detection]
    G --> H[Reconciliation Suggestions]
    H --> I[User Review / Classification]
    I --> J[Accounting Ledger]
    J --> K[Accounting Calculation Snapshot]
    K --> L[Tax Policy Engine]
    L --> M[Reports and Exports]
```

Each stage must be observable and resumable. Batch statuses:
- Created
- Uploaded/Requested
- Parsing
- Validating
- AwaitingReview
- Processing
- Completed
- CompletedWithWarnings
- Failed
- Cancelled

## 6. Application patterns

Use command/query separation pragmatically, not necessarily a full CQRS framework.

Examples:
- `CreateWalletCommand`
- `UploadCsvCommand`
- `PreviewImportQuery`
- `CommitImportCommand`
- `SyncWalletCommand`
- `ReconcileTransfersCommand`
- `ReviewTransactionCommand`
- `RebuildAccountingCommand`
- `CalculateTaxPeriodCommand`
- `GetHoldingsQuery`

Use request/response DTOs at application boundaries. Domain entities should not be serialized directly into UI.

Validation:
- FluentValidation or focused validators.
- Validation errors should identify field, row and code.
- Use typed result/error objects for expected failures.

## 7. Persistence

### EF Core
- EF Core 10.
- Explicit configurations in `Persistence/Configurations`.
- Migrations committed to source control.
- No automatic production migration on application startup without controlled deployment policy.
- PostgreSQL `numeric` columns for decimals.

### Data integrity
- Unique idempotency key per source record.
- Foreign keys for account, network and asset references.
- Check constraints for positive quantities where applicable.
- Concurrency token for editable records.
- Transactions for import commit and accounting rebuild.

### Raw data
Store:
- Original file metadata and cryptographic hash.
- Raw row JSON or original file in private storage.
- Provider response JSON where licensing/privacy allows.
- Source record identifier.
- Parser version.
- Import timestamp.
- Validation messages.

Avoid retaining more data than needed; ensure local backups are protected.

## 8. Importer contracts

Proposed abstractions:

```csharp
public interface IExchangeCsvImporter
{
    string SourceKey { get; }
    ImportPreview Parse(Stream stream, ImportOptions options);
}

public interface IBlockchainActivityProvider
{
    string NetworkKey { get; }

    Task<WalletSyncResult> GetActivityAsync(
        WalletAddress address,
        SyncCursor? cursor,
        CancellationToken cancellationToken);
}

public interface IPriceProvider
{
    Task<PriceLookupResult> GetHistoricalPriceAsync(
        AssetId assetId,
        DateTimeOffset timestamp,
        string quoteCurrency,
        CancellationToken cancellationToken);
}
```

Do not let providers decide tax classification. They return source facts.

Importer responsibilities:
1. Read source.
2. Parse and preserve raw evidence.
3. Map source records into normalized facts.
4. Report warnings.
5. Emit stable external identifiers/idempotency keys.

## 9. Reconciliation

Matching candidates can use:
- Same asset identity.
- Amount adjusted for network/exchange fees.
- Source and destination addresses.
- Hash or reference.
- Timestamp difference.
- Network.
- Account ownership.

A match is not automatic merely because amount and time are similar. Candidate matches must expose reasons.

Suggested model:
- `TransferMatch`
- `TransferMatchCandidate`
- `MatchEvidence`
- `MatchStatus`: Suggested, Accepted, Rejected, Unmatched, NeedsReview

## 10. Accounting engine

Accounting engine should replay canonical events in deterministic order:
- Event timestamp.
- Chain block/transaction/log order when available.
- Stable tie-breaker.

It produces:
- Quantity movements.
- Acquisition cost/pools.
- Disposal allocations.
- Realized results.
- Fee effects.
- Exceptions.

Calculation version and policy must be stored.

Do not implement a tax-specific FIFO/average-cost assumption until legal/accounting requirements are confirmed. Keep calculation policy pluggable and document the method.

## 11. Tax engine

Tax engine consumes accounting facts and explicit policy:
- Jurisdiction.
- Tax year.
- Effective date.
- Asset location/custody context where relevant.
- Event classification.
- Exemption/threshold logic.
- Rates.
- Carryforward treatment if applicable.
- Reporting requirements.

Rules are data/configuration with tests, not scattered `if` statements.

A calculation result must include:
- Rule-set ID/version.
- Input snapshot ID.
- Calculation timestamp.
- Result breakdown.
- Warnings.
- Legal references.
- Review status.

Tax calculations must be marked as draft/needs-review until rules are validated.

## 12. Background processing

MVP may use a bounded in-process queue and hosted `BackgroundService` for long imports. Persist job state so restarting the app does not lose the status.

If scheduling, retries, multiple workers or persistent job orchestration become important, adopt Hangfire or a dedicated worker later.

Requirements:
- Cancellation.
- Retry policy with backoff for transient provider errors.
- Idempotent jobs.
- Structured logs.
- Progress tracking.
- No secrets in logs.

## 13. UI structure (Blazor)

Pages:
- `/dashboard`
- `/assets`
- `/accounts`
- `/wallets`
- `/imports`
- `/transactions`
- `/reconciliation`
- `/accounting`
- `/tax`
- `/reports`
- `/settings`

Components:
- Import wizard.
- CSV preview table.
- Transaction detail drawer/page.
- Classification editor.
- Reconciliation review panel.
- Holdings table.
- Result drill-down.
- Warning/exception queue.

UI should use application services; components should not contain accounting logic.

## 14. Security

MVP:
- Single-user authentication or local trusted mode with explicit deployment decision.
- Never collect wallet private keys or seed phrases.
- Public addresses are treated as sensitive financial metadata.
- Secrets stored outside source control.
- HTTPS outside local development.
- File validation and size limits.
- Rate limiting on provider requests.
- Authorization checks on every application use case.
- Audit user changes.
- Backups encrypted at rest.
- Structured logs with redaction.

## 15. Observability

- Structured logging.
- Correlation ID per request/import batch.
- Metrics for imports, rows, failures, provider rate limits and job duration.
- Health checks for DB and provider configuration.
- Error codes suitable for UI.
- No raw sensitive data in logs.

## 16. Testing strategy

### Domain unit tests
- Transaction invariants.
- Quantity arithmetic.
- Cost basis.
- Disposal allocations.
- Fees.
- Transfers.
- Missing data.

### Application tests
- Import workflow.
- Reconciliation acceptance.
- Review/correction.
- Rebuild and tax calculation.

### Infrastructure integration tests
- PostgreSQL via Testcontainers.
- CSV parser fixtures.
- Provider adapter fixtures.
- Idempotency constraints.

### Architecture tests
- Dependency rules.
- Domain does not reference infrastructure/UI.
- Application has no provider-specific dependencies.

### Golden test fixtures
Create anonymized realistic histories with expected ledger outputs. Every bug in calculations becomes a regression fixture.

## 17. Deployment

Local development:
- Docker Compose: PostgreSQL.
- Web application launched from IDE/CLI.
- `.env` or user secrets for provider configuration.

Initial private deployment:
- Azure App Service or container hosting.
- Managed PostgreSQL.
- Blob storage only if file volume requires it.
- Backup and restore tested.
- HTTPS.
- Application secrets in managed secret store.

## 18. Implementation sequence

1. Create repository and solution.
2. Build Domain and test project.
3. Define Asset, Account, Transaction, TransactionLeg.
4. Configure persistence and migrations.
5. Build import batch/raw-data flow.
6. Implement CSV preview/commit.
7. Implement transaction review.
8. Implement reconciliation.
9. Build accounting replay engine.
10. Add price-provider abstraction and manual valuation.
11. Build reports.
12. Add wallet provider adapters.
13. Add tax policy and validated rules.
14. Harden security and deployment.

## 19. Definition of done

A story is done when:
- Acceptance criteria pass.
- Domain/application tests exist for behavior.
- No secrets or private data are committed.
- UI shows expected errors/warnings.
- Data provenance is retained.
- Relevant docs updated.
- Code reviewed by developer.
- Build and test pipeline green.
