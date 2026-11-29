# CryptoTax BR

Personal-first, SaaS-ready cryptoasset accounting and Brazilian tax-preparation tool.

## Documentation
- [PRD](docs/PRD.md)
- [Architecture](docs/ARCHITECTURE.md)
- [Domain model](docs/DOMAIN-MODEL.md)
- [Cursor instructions](.cursor/rules/project.mdc)

## Initial stack
- .NET 10
- Blazor Web App (Interactive Server)
- PostgreSQL
- EF Core 10
- xUnit
- Docker Compose for local database

## Safety
Read-only wallet import. Never use private keys or seed phrases. Tax calculations are draft/assistive until rules are validated by a qualified professional.

## Status
Planning baseline v0.1. No implementation started.
