# CryptoTax BR — Domain Model and Data Design

**Version:** 0.1  
**Purpose:** Domain glossary, entities, relationships, invariants and initial persistence design.

## 1. Domain principles

1. Imported facts and user interpretation are different.
2. A blockchain/exchange record is evidence; normalized transaction is our interpretation.
3. A transaction can contain several asset movements.
4. Accounting treatment and tax treatment are distinct.
5. Own transfers preserve acquisition history and do not inherently represent disposal.
6. No unknown cost basis should silently become zero.
7. All financial calculations use decimal precision.
8. Accounting is replayable from canonical events.
9. Tax results are versioned and reproducible.
10. Every correction is traceable.

## 2. Glossary

| Term | Definition |
|---|---|
| Asset | A cryptoasset identified by a stable identity, not merely a symbol |
| Network | Blockchain or network context |
| Account | Exchange account or wallet controlled by the user |
| Wallet | Logical wallet grouping addresses |
| Address | Public blockchain address |
| Source record | Original imported row/event |
| Raw transaction | Preserved source payload |
| Canonical transaction | Normalized application representation |
| Transaction leg | Movement of one asset in/out |
| Acquisition | Event that creates or increases an acquisition-cost position |
| Disposal | Event that reduces an asset position and may realize result |
| Lot | Acquisition unit with quantity and associated cost |
| Allocation | Link from a disposal to acquisition cost being consumed |
| Transfer | Movement between accounts, potentially owned by same user |
| Reconciliation | Linking evidence that two records represent one movement |
| Accounting classification | Accounting treatment of an event |
| Tax classification | Tax treatment under a specific jurisdiction/policy |
| Tax policy | Versioned set of calculation rules |
| Calculation snapshot | Frozen inputs used to produce a calculation |
| Exception | Data quality issue requiring user action |

## 3. Identity of assets

Asset identity must not use ticker alone.

Suggested key:
- Native asset: network + native asset identifier.
- Token: network + contract/mint address.
- Exchange-only asset: provider namespace + provider asset identifier, later mapped to on-chain identity.

`Asset` fields:
- `Id` (UUID)
- `CanonicalKey`
- `AssetType` (Native, Token, ExchangeAsset, Fiat)
- `Name`
- `Symbol`
- `NetworkId` (nullable where applicable)
- `ContractAddress` (nullable)
- `MintAddress` (nullable)
- `Decimals` (nullable)
- `IsActive`
- `MetadataSource`
- `CreatedAt`
- `UpdatedAt`

Asset mapping:
- `AssetAlias`: source, external symbol/code, external ID, asset ID, confidence, verified status.
- Symbols may collide; mapping must be explicit where ambiguous.

## 4. Entities

### 4.1 Owner / Account scope
MVP is single-user. Use an `OwnerId`/`AccountId` scope to avoid coupling every entity to a future SaaS tenant implementation.

`OwnerProfile`:
- Id
- DisplayName
- CountryCode
- TaxResidence
- ReportingCurrency (BRL)
- ReportingTimezone (America/Sao_Paulo)
- CreatedAt

Do not build SaaS tenant administration yet.

### 4.2 Exchange
- Id
- OwnerId
- Name
- ProviderKey
- Country/Location (optional, user-entered)
- AccountLabel
- IsActive
- CreatedAt

### 4.3 Wallet
- Id
- OwnerId
- Name
- WalletType (Hardware, Software, Custodial, SmartContract, Unknown)
- ProviderLabel (optional)
- IsOwnedByUser
- IsActive
- CreatedAt

### 4.4 Network
- Id
- Name
- NetworkKey (e.g. ethereum-mainnet, arbitrum-one, solana-mainnet)
- Family (EVM, Solana, Other)
- ChainId (nullable)
- ExplorerBaseUrl (optional)
- IsActive

### 4.5 WalletAddress
- Id
- WalletId
- NetworkId
- Address
- AddressLabel (optional)
- IsOwnedByUser
- FirstSeenAt (optional)
- LastSyncedAt (optional)
- SyncCursor (optional)
- Unique constraint: NetworkId + normalized address

### 4.6 ImportBatch
- Id
- OwnerId
- SourceType (ExchangeCsv, WalletProvider, Manual)
- SourceKey
- AccountId (nullable)
- OriginalFileName (nullable)
- FileHash (nullable)
- ParserVersion
- Status
- StartedAt
- CompletedAt
- RowCount
- ImportedCount
- DuplicateCount
- ErrorCount
- WarningCount
- SummaryJson
- CreatedAt

### 4.7 RawSourceRecord
- Id
- ImportBatchId
- SourceRecordId (nullable)
- RowNumber (nullable)
- PayloadJson or RawText
- PayloadHash
- ReceivedAt
- ProcessingStatus
- ErrorCode (nullable)
- ErrorMessage (nullable)

Unique idempotency:
- Prefer `(SourceKey, SourceRecordId)` if stable.
- Else source-specific fingerprint from normalized fields, with documented collision strategy.
- File hash alone must not prevent importing a file containing newly added records if source supports incremental exports.

### 4.8 Transaction
Canonical event header:
- Id
- OwnerId
- ImportBatchId (nullable)
- SourceRecordId (nullable)
- AccountId (nullable)
- NetworkId (nullable)
- ExternalId (nullable)
- TransactionHash (nullable)
- EventIndex (nullable)
- TransactionType
- OccurredAt
- SourceTimestamp (nullable)
- IngestedAt
- Status (Imported, Normalized, NeedsReview, Reviewed, Reconciled, Rejected)
- AccountingClassification (nullable)
- TaxClassification (nullable)
- ClassificationConfidence (nullable)
- Description (nullable)
- UserNotes (nullable)
- IsUserAdjusted
- Version

Unique keys are source-specific and should not rely only on transaction hash: one chain transaction may contain multiple events/transfers.

### 4.9 TransactionLeg
One asset movement in a canonical transaction:
- Id
- TransactionId
- AssetId
- Direction (In, Out)
- Quantity (numeric)
- FeeQuantity (optional; generally represented separately as fee leg/event)
- AccountId (nullable)
- CounterpartyAddress (nullable)
- ValueBRL (nullable)
- ValuationSource (nullable)
- ValuationTimestamp (nullable)
- ValuationStatus (Unknown, Estimated, Verified, Manual)
- Notes (nullable)

Prefer representing fees as explicit fee movements, avoiding ambiguous double-counting. The exact representation is established in the transaction normalization contract.

### 4.10 Fee
- Id
- TransactionId
- AssetId
- Quantity
- FeeType (Network, Exchange, Protocol, Other)
- ValueBRL (nullable)
- ValuationSource (nullable)
- IsIncludedInCostOrProceeds (policy-controlled)
- Notes

### 4.11 TransferMatch
- Id
- OwnerId
- OutgoingTransactionId
- IncomingTransactionId
- Status (Suggested, Accepted, Rejected, Unmatched, NeedsReview)
- MatchMethod (Hash, Address, AmountTime, Manual)
- ConfidenceScore (nullable)
- EvidenceJson
- MatchedAt (nullable)
- ReviewedAt (nullable)
- ReviewerNotes (nullable)

Rules:
- A record may not be linked to multiple accepted matches unless the matching model explicitly supports split transfers.
- Partial transfers and fee differences need a model for quantity reconciliation.
- Accepted matches preserve source records and do not themselves create a disposal.

### 4.12 AcquisitionLot
An accounting lot/pool:
- Id
- OwnerId
- AssetId
- OriginTransactionId
- AcquiredAt
- QuantityAcquired
- QuantityRemaining
- CostBasisBRL (nullable)
- CostBasisStatus (Known, Estimated, Unknown, NeedsReview)
- CostBasisEvidence (nullable)
- AcquisitionClassification
- AccountingPolicyVersion
- CreatedAt

Lot quantity/cost changes should be derived through allocations/events or recorded with audit history; do not silently overwrite original values.

### 4.13 Disposal
- Id
- OwnerId
- TransactionId
- AssetId
- QuantityDisposed
- ProceedsBRL (nullable)
- ProceedsStatus
- DisposalDate
- AccountingPolicyVersion
- CalculationStatus

### 4.14 LotAllocation
- Id
- DisposalId
- AcquisitionLotId
- QuantityAllocated
- CostAllocatedBRL
- AllocationMethod
- CreatedAt

Invariant: total allocations must not exceed lot remaining quantity, subject to precision tolerance.

### 4.15 AssetPrice
- Id
- AssetId
- QuoteCurrency
- Timestamp
- Price
- Provider
- ProviderReference (nullable)
- PriceType (Spot, HistoricalClose, Manual)
- IsVerified
- CreatedAt

Uniqueness can be provider/asset/currency/timestamp depending on granularity.

### 4.16 AccountingEntry
Optional explicit ledger entry, useful for audit:
- Id
- OwnerId
- TransactionId
- AssetId
- QuantityDelta
- CostBasisDeltaBRL (nullable)
- EntryType
- EffectiveAt
- SourceReference
- PolicyVersion
- CreatedAt

Entries are immutable. Corrections use reversal/adjustment entries or a new calculation generation.

### 4.17 TaxRuleSet / TaxRule
`TaxRuleSet`:
- Id
- Jurisdiction
- Name
- Version
- EffectiveFrom
- EffectiveTo
- Status (Draft, Validated, Active, Retired)
- LegalReferences
- Notes

`TaxRule`:
- Id
- TaxRuleSetId
- EventClassification
- CalculationMethod
- Rate (nullable)
- ThresholdAmount (nullable)
- ThresholdPeriod
- ExemptionLogicKey (nullable)
- ConditionsJson
- LegalReference
- EffectiveFrom
- EffectiveTo

Rules must not be activated as production rules without documented validation.

### 4.18 TaxCalculation
- Id
- OwnerId
- PeriodStart
- PeriodEnd
- Jurisdiction
- TaxRuleSetId
- InputSnapshotHash
- AccountingGenerationId
- Status (Draft, Incomplete, NeedsReview, Validated)
- GrossDisposalsBRL
- CostBasisBRL
- NetResultBRL
- TaxDueBRL (nullable)
- WarningsJson
- CalculatedAt
- CalculationVersion

### 4.19 AuditLog
- Id
- OwnerId
- EntityType
- EntityId
- Action
- BeforeJson
- AfterJson
- Reason
- CreatedAt

## 5. Relationships

```mermaid
erDiagram
    OWNER_PROFILE ||--o{ EXCHANGE : has
    OWNER_PROFILE ||--o{ WALLET : has
    WALLET ||--o{ WALLET_ADDRESS : contains
    NETWORK ||--o{ WALLET_ADDRESS : supports
    OWNER_PROFILE ||--o{ IMPORT_BATCH : runs
    IMPORT_BATCH ||--o{ RAW_SOURCE_RECORD : stores
    RAW_SOURCE_RECORD ||--o{ TRANSACTION : produces
    TRANSACTION ||--|{ TRANSACTION_LEG : contains
    TRANSACTION ||--o{ FEE : incurs
    ASSET ||--o{ TRANSACTION_LEG : identifies
    TRANSACTION ||--o{ TRANSFER_MATCH : linked
    TRANSACTION ||--o{ DISPOSAL : creates
    ASSET ||--o{ ACQUISITION_LOT : held
    ACQUISITION_LOT ||--o{ LOT_ALLOCATION : consumed
    DISPOSAL ||--o{ LOT_ALLOCATION : uses
    ASSET ||--o{ ASSET_PRICE : priced
    TAX_RULE_SET ||--o{ TAX_RULE : contains
    TAX_RULE_SET ||--o{ TAX_CALCULATION : applied
    OWNER_PROFILE ||--o{ TAX_CALCULATION : has
```

## 6. Transaction taxonomy and invariants

### Buy
- Usually creates acquisition quantity and cost.
- Incoming leg and fiat/payment leg or proceeds evidence.
- Fees captured explicitly.

### Sell
- Reduces asset quantity.
- Creates disposal.
- Requires proceeds valuation; otherwise calculation is incomplete.

### Swap
- Multiple asset legs.
- The outgoing asset may be a disposal under applicable policy.
- Incoming asset receives acquisition/cost data according to policy.
- Do not infer tax treatment without rule.

### Deposit / Withdrawal
- Source account movements.
- May be own transfer, income, purchase or unknown.
- Require reconciliation/classification.

### Own transfer
- Links source and destination evidence.
- Preserves cost basis and holding history as policy requires.
- Does not itself create a disposal.

### Reward / staking / airdrop
- Quantity received.
- Income/tax classification requires review or validated policy.
- Valuation must retain price source and timestamp.

### Borrow / repay
- Debt movement must be represented separately from asset holdings.
- Borrowed asset receipt is not automatically an acquisition with ordinary cost basis.
- Repayment can involve a separate disposal of the repayment asset.

### Collateral deposit/withdraw
- Tracks protocol/account location and position changes.
- Not automatically a disposal.
- Must support protocol-specific event details.

### Liquidation
- Explicit event with collateral outflow, debt changes, fees and proceeds/valuation evidence.
- Requires review and protocol adapter.

## 7. Accounting invariants

- Quantity balances derive from canonical movements.
- A transaction cannot create unexplained negative quantity unless the policy permits and the record is flagged.
- Own transfers cannot duplicate acquisition cost.
- Total disposal allocation quantity equals disposal quantity within configured precision.
- Allocation cannot exceed available lot quantity.
- Unknown cost is not zero.
- Fees are not counted twice.
- Replaying the same ordered ledger with same policy/version yields same output.
- Rebuild results are generation-based and traceable.
- Corrections do not erase source data.
- Transaction/leg identity and asset identity are stable.

## 8. Precision and rounding

- Quantities: `numeric(38,18)` initially, with configurable precision for assets whose decimal scale requires it.
- BRL values: `numeric(38,8)` internally; display rounding is separate.
- Price: `numeric(38,18)` or higher as required.
- Use C# `decimal`.
- Never round each intermediate step unnecessarily.
- Define rounding mode and display scale centrally.
- Test edge cases involving tiny token amounts and fee precision.

## 9. Historical reconstruction workflow

1. Import all known exchange CSVs.
2. Import public addresses for supported networks.
3. Normalize and deduplicate.
4. Identify transfers between owned accounts.
5. Map aliases and unknown assets.
6. Classify events.
7. Resolve missing fiat valuations.
8. Reconstruct acquisition lots/cost pools.
9. Review negative balances, missing lots and unexplained inflows.
10. Generate accounting snapshot.
11. Validate with reports and external records.
12. Apply validated tax policy and produce tax-preparation report.

## 10. Uncertainty and review statuses

Use explicit status values:
- Confirmed
- Estimated
- Unknown
- NeedsReview
- Rejected

A calculation must aggregate warnings:
- Missing cost basis.
- Missing BRL valuation.
- Unknown asset mapping.
- Unmatched transfer.
- Unsupported protocol.
- Uncertain classification.
- Possible duplicate.
- Negative inventory.

Reports should show whether the result is complete, partial or blocked.

## 11. Initial API/application contracts

Illustrative DTOs, not finalized public API:

```csharp
public sealed record ImportPreviewDto(
    Guid BatchId,
    int TotalRows,
    int ValidRows,
    int InvalidRows,
    int DuplicateRows,
    IReadOnlyList<ImportRowIssueDto> Issues);

public sealed record TransactionSummaryDto(
    Guid Id,
    DateTimeOffset OccurredAt,
    string Type,
    string Status,
    IReadOnlyList<TransactionLegDto> Legs,
    decimal? ValueBrl);

public sealed record ReconciliationCandidateDto(
    Guid OutgoingTransactionId,
    Guid IncomingTransactionId,
    decimal Confidence,
    IReadOnlyList<string> Evidence);

public sealed record AccountingResultDto(
    Guid GenerationId,
    DateTimeOffset CalculatedAt,
    string PolicyVersion,
    bool IsComplete,
    IReadOnlyList<AccountingWarningDto> Warnings);
```

## 12. First domain implementation order

1. `Asset` and `Network`.
2. `Account`/`Exchange`/`Wallet` and `WalletAddress`.
3. `ImportBatch` and `RawSourceRecord`.
4. `Transaction` and `TransactionLeg`.
5. Classification enums and review status.
6. Transfer reconciliation model.
7. Acquisition lot and disposal/allocation.
8. Accounting policy and calculation generation.
9. Asset prices and valuation evidence.
10. Tax policy and calculation snapshot.
11. Reports and audit log.

The first release should avoid modeling every possible DeFi position. Add protocol-specific models only when a concrete fixture and use case require them.
