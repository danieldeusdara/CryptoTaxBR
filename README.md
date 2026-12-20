# CryptoTax BR

Aplicação para controle de transações de criptoativos e apoio à apuração fiscal brasileira. Uso pessoal inicialmente, com evolução planejada para SaaS.

**Status:** em uso ativo — catálogo, importação, sincronização on-chain, reconciliação, contabilidade (custo médio ponderado), resumo fiscal mensal, documentos GCAP/DARF/DeCripto (JSON estruturado) e posição de bens IRPF implementados. Consulte [PRD](docs/PRD.md) e [Arquitetura](docs/ARCHITECTURE.md) para escopo detalhado e itens ainda planejados.

> **Aviso:** ferramenta de **apoio** à organização e à apuração. Não substitui contador ou advogado tributarista, nem a entrega oficial na Receita Federal (GCAP, DARF, DeCripto, IRPF). Valide resultados com profissional habilitado.

## Principais funcionalidades

- **Catálogo:** ativos, redes, carteiras (com escopo de custódia fiscal `TaxCustodyScope`) e titulares (`OwnerProfile`).
- **Importação CSV Binance** (Transaction History) → transações canônicas com pernas (`Transaction` + `TransactionLeg`), com evidência bruta e idempotência.
- **Sync blockchain** (somente leitura, endereços públicos): Ethereum, Polygon, Arbitrum e Avalanche (API compatível com Etherscan v2), Solana (Helius), Bitcoin (Blockstream/Esplora), NEAR (NearBlocks).
- **Reconciliação OwnTransfer:** sugestões com evidências e pontuação de confiança; revisão em `/reconciliacao` (limiar de revisão configurável no código).
- **Motor contábil:** custo médio ponderado (`WeightedAverageV1`), alienações (`Disposal`), lotes (`AcquisitionLot`) e trocas crypto-to-crypto com `ValueBrl` nas pernas.
- **Valuation manual** de alienações incompletas (sem assumir zero automaticamente).
- **Resumo mensal fiscal:** nacional vs exterior, isenção mensal de alienações nacionais (R$ 35 mil), bases IN 2291 para DeCripto quando aplicável.
- **Documentos fiscais:** geração estruturada de GCAP, DARF e DeCripto + exportação JSON (não é layout oficial da Receita).
- **IRPF:** posição de bens em 31/12 + exportação JSON.
- **Dashboard** consolidado do titular ativo (`/`).
- **Manual / Ajuda** (`/manual` ou `/ajuda`).

Código e nomes de domínio em **inglês**; interface em **português**. Valores e quantidades financeiras em **`decimal`** (PostgreSQL `numeric`).

## Páginas principais (após `dotnet run`)

| Rota | Descrição |
|------|-----------|
| `/` | Dashboard |
| `/networks` | Redes |
| `/assets` | Ativos |
| `/wallets` | Carteiras e titulares |
| `/imports` | Importações (CSV e sync) |
| `/transactions` | Transações e valuation |
| `/reconciliacao` | Reconciliação OwnTransfer |
| `/accounting` | Contabilidade |
| `/resumo` | Resumo mensal e GCAP/DARF/DeCripto |
| `/irpf` | Posição de bens IRPF |
| `/manual`, `/ajuda` | Manual do usuário |
| `/health` | Health check (PostgreSQL) |

## Documentação

- [PRD](docs/PRD.md)
- [Arquitetura](docs/ARCHITECTURE.md)
- [Modelo de domínio](docs/DOMAIN-MODEL.md)
- [Regras do Cursor](.cursor/rules/project.mdc)

## Stack tecnológica

| Componente | Tecnologia |
|------------|------------|
| Runtime | .NET 10 |
| UI | Blazor Web App (Interactive Server) |
| Banco | PostgreSQL 16 |
| ORM | Entity Framework Core 10 + Npgsql |
| Testes | xUnit |
| Banco local | Docker Compose (somente PostgreSQL) |

## Arquitetura (visão geral)

Monólito modular com Clean Architecture:

```text
Web ──► Application
Web ──► Infrastructure (composição)

Infrastructure ──► Application ──► Domain
```

- **Domain:** entidades, value objects e regras de negócio (sem frameworks).
- **Application:** casos de uso e interfaces (`Features/` preparado para vertical slices).
- **Infrastructure:** EF Core, importadores (Binance CSV), adaptadores blockchain, persistência e migrations.
- **Web:** Blazor Interactive Server, composição (DI), UI fina sobre handlers da Application.

## Pré-requisitos

- [.NET SDK 10](https://dotnet.microsoft.com/download/dotnet/10.0) (veja `global.json`)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/) (apenas para PostgreSQL)
- Ferramenta EF (opcional, para migrations): `dotnet tool install dotnet-ef --global`

## Estrutura da solução

```text
CryptoTaxBR/
├── src/
│   ├── 1. Presentation/
│   │   └── CryptoTaxBR.Web/
│   ├── 2. Application/
│   │   └── CryptoTaxBR.Application/
│   ├── 3. Domain/
│   │   └── CryptoTaxBR.Domain/
│   └── 4. Infra/
│       └── CryptoTaxBR.Infrastructure/
├── tests/
│   ├── CryptoTaxBR.Domain.Tests/
│   ├── CryptoTaxBR.Application.Tests/
│   └── CryptoTaxBR.IntegrationTests/
├── docs/
├── .cursor/rules/
├── docker-compose.yml
├── env.example
├── global.json
└── CryptoTaxBR.slnx   # formato de solução do .NET 10 (`dotnet sln` também funciona)
```

## PostgreSQL (Docker Compose)

1. Copie `env.example` para `.env` na raiz do repositório e ajuste `POSTGRES_PASSWORD`:

   ```powershell
   Copy-Item env.example .env
   ```

2. Inicie o banco:

   ```powershell
   docker compose up -d
   ```

3. Verifique o health check:

   ```powershell
   docker compose ps
   ```

4. Para parar (mantém os dados no volume `cryptotaxbr_pgdata`):

   ```powershell
   docker compose down
   ```

5. Para remover o volume (apaga dados):

   ```powershell
   docker compose down -v
   ```

## Conexão com o banco

A aplicação lê `ConnectionStrings:DefaultConnection`. **Não commite senhas.**

1. Copie o exemplo de desenvolvimento:

   ```powershell
   Copy-Item src/1. Presentation/CryptoTaxBR.Web/appsettings.Development.example.json src/1. Presentation/CryptoTaxBR.Web/appsettings.Development.json
   ```

2. Ajuste a senha para coincidir com `POSTGRES_PASSWORD` do `.env`.

   Formato típico:

   ```text
   Host=localhost;Port=5432;Database=cryptotaxbr;Username=cryptotaxbr;Password=SUA_SENHA
   ```

Alternativa: [User Secrets](https://learn.microsoft.com/aspnet/core/security/app-secrets):

```powershell
dotnet user-secrets init --project src/1. Presentation/CryptoTaxBR.Web
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;..." --project src/1. Presentation/CryptoTaxBR.Web
```

## Migrations (EF Core)

Na raiz do repositório:

```powershell
dotnet ef database update `
  --project src/4. Infra/CryptoTaxBR.Infrastructure/CryptoTaxBR.Infrastructure.csproj `
  --startup-project src/1. Presentation/CryptoTaxBR.Web/CryptoTaxBR.Web.csproj
```

Nova migration após alterar o modelo:

```powershell
dotnet ef migrations add NomeDaMigration `
  --project src/4. Infra/CryptoTaxBR.Infrastructure/CryptoTaxBR.Infrastructure.csproj `
  --startup-project src/1. Presentation/CryptoTaxBR.Web/CryptoTaxBR.Web.csproj `
  --output-dir Persistence/Migrations
```

## Executar a aplicação

```powershell
dotnet run --project src/1. Presentation/CryptoTaxBR.Web/CryptoTaxBR.Web.csproj
```

Abra a URL exibida no terminal (HTTPS). Health check: `GET /health` (requer PostgreSQL acessível para status *Healthy*).

## Testes

```powershell
dotnet test
```

Teste opcional com PostgreSQL real (Docker em execução):

```powershell
$env:CRYPTOTAXBR_INTEGRATION_CONNECTION = "Host=localhost;Port=5432;Database=cryptotaxbr;Username=cryptotaxbr;Password=SUA_SENHA"
dotnet test --filter "FullyQualifiedName~PostgresConnectionTests"
```

## Comandos .NET CLI úteis

| Comando | Descrição |
|---------|-----------|
| `dotnet restore` | Restaura pacotes NuGet |
| `dotnet build` | Compila a solução |
| `dotnet test` | Executa testes |
| `dotnet run --project src/1. Presentation/CryptoTaxBR.Web` | Sobe a aplicação Web |
| `dotnet ef database update ...` | Aplica migrations |

## Segurança

- Importação somente leitura; **nunca** use chaves privadas ou seed phrases.
- Cálculos fiscais são assistivos; validação por profissional habilitado é necessária.
- Não versione `.env`, `appsettings.Development.json` nem segredos.
