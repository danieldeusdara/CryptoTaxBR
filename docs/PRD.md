# CryptoTax BR — Product Requirements Document (PRD)

**Version:** 0.2  
**Status:** In active use — MVP ingestion, reconciliation, accounting and Brazilian preparation exports delivered; tax/legal validation and broader coverage remain ongoing  
**Product type:** Personal crypto accounting/tax preparation tool, SaaS-ready architecture  
**Initial operator:** Single user  
**Primary locale:** pt-BR  
**Currency:** BRL  
**Timezone for tax reporting:** America/Sao_Paulo

## 1. Product vision

CryptoTax BR helps a crypto investor reconstruct a complete history of cryptoasset transactions from exchange exports and public blockchain addresses, reconcile movements between owned accounts, maintain an auditable acquisition-cost ledger, and produce organized reports for Brazilian tax preparation.

The product is an accounting and tax-preparation aid. It must not silently invent missing acquisition costs, classify ambiguous activity as taxable/non-taxable, or represent its outputs as professional tax advice.

## 2. Goals

1. Import transaction histories from CSV files and public wallet addresses.
2. Preserve imported source data and make every normalized record traceable to it.
3. Consolidate exchanges, wallets, networks and assets into one ledger.
4. Detect and reconcile transfers between accounts owned by the same person.
5. Track quantities, fees, acquisition cost and disposal proceeds.
6. Support a full historical reconstruction, including incomplete and uncertain records.
7. Apply tax rules through versioned, configurable policies rather than hard-coded assumptions.
8. Produce monthly, annual, portfolio and exception reports.
9. Be maintainable by one developer using .NET and AI-assisted development.
10. Keep architecture ready for later multi-user SaaS without implementing SaaS complexity in the MVP.

## 3. Non-goals for MVP

- Custody of cryptoassets, seed phrases, private keys, signing or transaction execution.
- Trading, order placement, portfolio recommendations or investment advice.
- Mobile-native app.
- Complete support for every chain, exchange, token or DeFi protocol.
- Automatic filing/submission to Receita Federal.
- Guarantee of tax correctness without professional review.
- SaaS billing, teams, accountant portal or tenant administration.
- Arbitrary smart-contract interpretation.

## 4. Primary user and core workflows

### 4.1 Initial setup
- Set tax residence and reporting jurisdiction.
- Set report timezone and fiat currency (BRL).
- Add exchanges and wallets.
- Register public addresses and networks.
- Add assets, including contract/mint identifiers where applicable.

### 4.2 Import exchange CSV
1. Upload file.
2. Select source/exchange and import format.
3. Preview rows, detected columns, date range and asset symbols.
4. Validate rows and show warnings/errors.
5. Confirm import.
6. Persist raw rows, normalized transactions and import audit.
7. Show duplicate, unsupported and failed row counts.

### 4.3 Import public wallet address
1. Select supported network and account/wallet.
2. Enter public address.
3. Fetch activity from configured provider.
4. Store provider payload and pagination checkpoint.
5. Normalize on-chain activity.
6. Display import status and records needing review.

### 4.4 Reconcile
- Suggest matching exchange withdrawals with wallet deposits.
- Suggest matching wallet-to-wallet transfers.
- Matching must consider asset, amount net of fees, time window, network, transaction hash and source/destination addresses.
- User can accept, reject or manually link candidates.
- Matching must not create a disposal by itself.
- Preserve both source events and the reconciliation relationship.

### 4.5 Review and classify
- Review unknown, ambiguous, unsupported or incomplete transactions.
- Assign transaction type and tax/accounting classification.
- Enter missing valuation, fee, source/destination or acquisition-cost evidence.
- Add notes and evidence.
- All user corrections are auditable.

### 4.6 Accounting and tax calculation
- Rebuild balances and acquisition-cost state from ledger events.
- Calculate proceeds, allocated cost, realized result and fees using selected accounting policy.
- Tax calculation is separate from accounting calculations.
- A tax calculation is reproducible using a specific rule-set version, data snapshot and calculation timestamp.
- If critical data is missing, mark calculation as incomplete; do not silently assume zero.

### 4.7 Reporting
- Portfolio holdings at a selected date.
- Transaction ledger and source traceability.
- Monthly disposal summary.
- Annual tax-preparation report.
- Acquisition-cost inventory.
- Reconciliation report.
- Unresolved exceptions report.
- CSV/Excel export initially; PDF may follow.

## 5. MVP scope and delivery status

Legend: **Done** = shipped in app; **Partial** = started or manual path only; **Planned** = not yet delivered.

### P0 — Required for first usable version
| Requirement | Status |
|-------------|--------|
| Local/single-user application setup | **Done** |
| Asset, wallet, address catalog (+ networks, owners) | **Done** |
| CSV import framework + Binance Transaction History | **Done** |
| Import preview, validation, raw-data retention | **Done** |
| Normalized `Transaction` / `TransactionLeg` model | **Done** |
| Idempotency / duplicate detection | **Done** |
| Transaction review (list, custody labels, leg `ValueBrl`) | **Done** |
| Manual correction / valuation (incomplete disposals) | **Done** |
| Internal transfer (OwnTransfer) reconciliation | **Done** |
| Acquisition lots, disposals, weighted-average accounting | **Done** |
| Manual BRL valuation on legs | **Done** |
| Reports: dashboard, ledger, accounting, monthly summary, exceptions surfaced in UI | **Done** |
| Automated tests for accounting, reconciliation, reporting | **Done** (suite growing) |

### P1 — Near-term (originally post-MVP)
| Requirement | Status |
|-------------|--------|
| EVM wallet sync (Ethereum, Polygon, Arbitrum, Avalanche) | **Done** |
| Solana (Helius), Bitcoin (Blockstream), NEAR (NearBlocks) | **Done** |
| Import checkpoints / incremental sync | **Partial** (provider cursors where supported) |
| Fee handling in fee asset | **Partial** (normalized per transaction model) |
| Exchange CSV beyond Binance | **Planned** |
| Annual IRPF asset position + JSON export | **Done** |
| Monthly GCAP / DARF / DeCripto structured JSON | **Done** (not official Receita layouts) |
| IN 2291 DeCripto bases in monthly summary | **Done** (from configured effective period) |
| National R$ 35k monthly disposal exemption | **Done** (domain rules) |
| Exportable spreadsheet reports | **Planned** |
| Background import processing | **Partial** (in-process sync; no separate worker deployable) |

### P2 — Later
| Requirement | Status |
|-------------|--------|
| DeFi protocol adapters | **Planned** |
| More chains and exchange APIs | **Planned** |
| Multi-user SaaS, billing, accountant portal | **Planned** |
| PDF reports, notifications, scheduled sync | **Planned** |
| Automatic filing to Receita Federal | **Out of scope** |

## 6. Supported event taxonomy (initial)

Transaction type and tax classification are separate dimensions.

Suggested transaction types:
- Buy
- Sell
- Swap
- Deposit
- Withdrawal
- Transfer
- Fee
- Reward
- Staking
- Airdrop
- Borrow
- Repay
- CollateralDeposit
- CollateralWithdraw
- Liquidation
- Unknown
- Adjustment

Accounting/tax treatment must be configurable and reviewed:
- Acquisition
- Disposal
- OwnTransfer
- Income
- Expense/Fee
- LoanPrincipal
- CollateralMovement
- NonTaxableMovement
- NeedsReview
- Unknown

Do not assume a classification is legally correct merely because the transaction type is known.

## 7. Product principles

1. **Traceability:** every calculated number links to its source transactions and adjustments.
2. **No silent assumptions:** unknown values remain unknown and generate review tasks.
3. **Immutable source evidence:** imported raw data is retained; corrections create audit records.
4. **Deterministic calculations:** same input snapshot and rule version produce same output.
5. **Precision:** use decimal arithmetic, never binary floating-point for money or quantities.
6. **Idempotent imports:** importing the same source again must not duplicate activity.
7. **Explainable reconciliation:** matches are suggestions with confidence/reasons.
8. **Rule versioning:** tax rules have jurisdiction, effective date, source reference and version.
9. **Read-only wallets:** only public addresses; never request private keys or seed phrases.
10. **Human review:** ambiguous transactions require explicit review.

## 8. Acceptance criteria

### Import
- Uploading a file produces a preview before commit.
- Invalid rows are reported with row number and actionable error.
- Re-importing identical data does not create duplicate transactions.
- Original file metadata and raw rows can be inspected.
- Import is atomic at batch level or explicitly reports partial success.

### Transactions
- Each normalized transaction has source provenance.
- Multi-asset swaps can represent multiple legs.
- Fees can be paid in a different asset.
- Corrections are audited.
- Transactions can be filtered by date, asset, source, type, classification and review status.

### Reconciliation
- Suggested match shows evidence and confidence.
- User can accept/reject a match.
- Matching does not erase original events.
- Matched own transfers do not automatically become disposals.
- Unmatched transfer events remain visible.

### Accounting
- Balances reconcile to ledger activity.
- Acquisition cost is preserved through own transfers.
- Missing cost basis blocks or flags affected calculations.
- Calculation results include input snapshot and policy version.
- Decimal rounding policy is documented and tested.

### Reporting
- Reports can be filtered by date range and asset.
- Every reported value is drill-down traceable.
- Report clearly distinguishes realized results, unrealized valuation and tax calculation.
- Incomplete reports show warnings and unresolved items.

## 9. Key user stories

- As an investor, I can register exchanges and wallets so I can consolidate activity.
- As an investor, I can import CSV and preview results before committing.
- As an investor, I can import a public address without exposing private credentials.
- As an investor, I can see all activity in one normalized ledger.
- As an investor, I can reconcile transfers between accounts I own.
- As an investor, I can see acquisition cost and remaining quantity by asset.
- As an investor, I can inspect the transactions behind a realized result.
- As an investor, I can flag unknown transactions for review.
- As an investor, I can correct classification and preserve audit history.
- As an investor, I can export tax-preparation reports.
- As a developer, I can add an importer without changing accounting core logic.
- As a developer, I can change a tax rule without rewriting transaction ingestion.

## 10. Risks and mitigations

| Risk | Mitigation |
|---|---|
| CSV formats change | Importer adapters, sample fixtures and versioned parsers |
| Blockchain provider omissions | Provider abstraction, raw payloads, reconciliation and alternate provider support |
| Incorrect classification | Review queue, evidence, configurable policy and test cases |
| Missing historical prices | Manual overrides, source tracking and explicit incomplete state |
| Tax law changes | Versioned rules, effective dates, legal source references |
| Duplicate imports | Idempotency keys and unique constraints |
| AI-generated incorrect code | Architecture docs, test-first domain work, code review and acceptance tests |
| Sensitive financial data | Local deployment initially, encryption, least privilege and backups |

## 11. MVP success criteria

| Criterion | Met? |
|-----------|------|
| Import a representative exchange CSV (Binance) | Yes |
| Add public wallet addresses and sync supported networks | Yes |
| Reconcile own transfers across sources | Yes |
| Cost basis with documented policy (weighted average v1) | Yes |
| Realized results traceable to transactions/lots | Yes |
| Missing data surfaced (incomplete disposals, unknown valuation) | Yes |
| Automated tests for core invariants | Yes (ongoing expansion) |
| Rebuild history after DB reset (re-import + recalculate) | Yes — user-operated |

Professional validation of tax outcomes and official filing formats remains a **manual** step outside the product.

## 12. Assumptions and unresolved decisions

- Initial deployment is for one user, but records should carry an Owner/Account scope abstraction where useful.
- No SaaS tenancy enforcement or billing in MVP.
- PostgreSQL is the target database.
- Blazor Web App is the UI.
- Exact CSV schemas will be selected after the user supplies anonymized example exports.
- Chain-provider choice and pricing are evaluated during implementation.
- Tax policies are not considered production-ready until validated against official guidance and a qualified Brazilian tax professional.
