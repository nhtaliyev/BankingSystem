# Banking System

A small but complete retail-banking application: customers open accounts in several currencies, issue cards and send money; administrators manage customers, cards and the bank's money flow.

It is built as a **layered .NET 10 solution**: a REST API that owns all banking logic and data, and an ASP.NET Core MVC website that is a pure client of that API.

| Overview | Send money (phone) | Administration |
|---|---|---|
| ![Overview with accounts drawn as banknotes](docs/screenshots/overview.png) | ![Transfer form on a phone](docs/screenshots/transfer-phone.png) | ![A customer in the admin area](docs/screenshots/admin-customer.png) |

## Contents

- [Features](#features)
- [Tech stack](#tech-stack)
- [Architecture](#architecture)
- [Getting started](#getting-started)
- [Configuration reference](#configuration-reference)
- [Using the application](#using-the-application)
- [Running the tests](#running-the-tests)
- [API overview](#api-overview)
- [Security design](#security-design)
- [Business rules](#business-rules)
- [Project structure](#project-structure)
- [Known limitations and roadmap](#known-limitations-and-roadmap)
- [Credits](#credits)

## Features

**Customers**

- Register, log in (with account lockout), log out; secure sessions with automatic token refresh
- Reset a forgotten password and confirm the email address through emailed links
- Open accounts in **AZN, USD or EUR**; freeze, unfreeze and close them
- Issue cards on an account; freeze, unfreeze and close them
- Reveal a card number on demand (one-time view, hidden again after 30 seconds)
- Send money between your own accounts and cards, or **pay anyone by typing a card number or an account number**
- See every card in one place, with its balance
- The transfer form shows the available balance and only offers destinations in the same currency
- Transaction history (paged) and printable receipts

**Administrators**

- Dashboard with totals and the latest transactions
- Customers: searchable list, roles, deactivate and reactivate
- Accounts: block and unblock, deposit money (the only way money enters the bank) and withdraw it
- Audit log: who changed what, for which customer
- Cards: bank-wide list with status filter, block and unblock, **set the daily limit**
- Transactions: bank-wide list filtered by type and status

**Bank policy, not customer choice**

- The daily card limit is decided by the bank (`Cards:DefaultDailyLimit`) and only an administrator can change it afterwards.

## Tech stack

| Area | Technology |
|---|---|
| Runtime | .NET 10 |
| API | ASP.NET Core Web API, OpenAPI + Swagger UI (Development only) |
| Website | ASP.NET Core MVC (Razor, Areas), Bootstrap 5, Bootstrap Icons |
| Data | Entity Framework Core 10, PostgreSQL (Npgsql), migrations |
| Identity | ASP.NET Core Identity, JWT bearer access tokens + rotating refresh tokens |
| Mapping and validation | AutoMapper, FluentValidation |
| Logging | Serilog (console and daily rolling files in `logs/`) |
| Tests | xUnit, Testcontainers (real PostgreSQL), GitHub Actions on every push |
| Packaging | Docker and Docker Compose (website + API + PostgreSQL + Mailpit) |

## Architecture

```mermaid
flowchart LR
    Browser["Browser"] -->|HTTPS + auth cookie| MVC["BankingSystem.MVC<br/>ASP.NET Core MVC"]
    MVC -->|"JSON + Bearer JWT"| API["BankingSystem.API<br/>controllers, middleware"]
    API --> Business["BankingSystem.Business<br/>services, DTOs, validators"]
    Business --> Data["BankingSystem.Data<br/>EF Core, repositories"]
    Data --> DB[("PostgreSQL")]
    Business -.-> Core["BankingSystem.Core<br/>entities, enums, interfaces"]
    Data -.-> Core
```

| Project | Responsibility |
|---|---|
| `BankingSystem.Core` | Entities, enums and repository interfaces. No dependencies on other projects. |
| `BankingSystem.Data` | `DbContext`, EF configuration, repositories, migrations. |
| `BankingSystem.Business` | All banking rules: services, DTOs, FluentValidation validators, AutoMapper profiles, custom exceptions, card encryption. |
| `BankingSystem.API` | HTTP surface: controllers, JWT authentication, rate limiting, global exception handling (RFC 7807 problem details), startup migration and seeding. |
| `BankingSystem.MVC` | The website. It has **no database access and no reference to the other projects**: it only calls the API over HTTP with typed clients. |

Every request follows the same path: **controller → service → repository → database**. The services validate, apply the rules and throw typed exceptions; one middleware turns those into consistent HTTP error responses.

## Getting started

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/) (easiest way to get PostgreSQL), or your own PostgreSQL 16 server
- A trusted development certificate: `dotnet dev-certs https --trust`

```bash
git clone https://github.com/nhtaliyev/BankingSystem.git
cd BankingSystem/BankingSystem        # the folder that contains BankingSystem.slnx
```

### 1. Create your secrets

The application refuses to start without its keys, and none are stored in the repository. Generate them once.

**Linux, macOS or Git Bash**

```bash
openssl rand -base64 32      # run it twice: CARD_HASH_KEY and CARD_ENCRYPTION_KEY (they must differ)
openssl rand -base64 48      # JWT_KEY
openssl rand -hex 24         # DB_PASSWORD
```

**PowerShell 7**

```powershell
[Convert]::ToBase64String([System.Security.Cryptography.RandomNumberGenerator]::GetBytes(32))   # twice
[Convert]::ToBase64String([System.Security.Cryptography.RandomNumberGenerator]::GetBytes(48))   # JWT
[Convert]::ToHexString([System.Security.Cryptography.RandomNumberGenerator]::GetBytes(24))      # DB_PASSWORD
```

Copy `.env.example` to `.env` (the `.env` file is git-ignored) and fill it in:

```bash
cp .env.example .env
```

Also choose `ADMIN_EMAIL` and `ADMIN_PASSWORD` for the first administrator. The password needs 10 or more characters with upper and lower case letters, a digit and a symbol. Docker Compose names any value that is still missing.

### 2a. Run everything with Docker

```bash
docker compose up --build
```

- **Website: <http://localhost:8081>** (use Chrome, Edge or Firefox; Safari does not keep the secure login cookie over plain HTTP)
- API: <http://localhost:8080> · Swagger UI: <http://localhost:8080/swagger>
- PostgreSQL is published on `localhost:5433`, reachable from this computer only
- [Mailpit](https://mailpit.axllent.org), a local test inbox for e-mails the API sends: <http://localhost:8025>
- Database migrations are applied automatically and the admin account from `.env` is created on first start.
- On the very first start the log shows one failed query on `__EFMigrationsHistory`. That is normal: the table does not exist yet and is created right after.

Open <http://localhost:8081> and log in with the admin account from `.env`.

To work on the website itself, or to use it over HTTPS, run it from the SDK against the same API:

```bash
# Linux / macOS / Git Bash
Api__BaseUrl=http://localhost:8080/ dotnet run --project BankingSystem.MVC --launch-profile https
```

```powershell
# PowerShell
$env:Api__BaseUrl = "http://localhost:8080/"
dotnet run --project BankingSystem.MVC --launch-profile https
```

Open <https://localhost:7088>.

### 2b. Run everything locally

Start only the database from Docker, then run the API and the website from the SDK.

```bash
docker compose up db -d
```

Store the API's settings in [user secrets](https://learn.microsoft.com/aspnet/core/security/app-secrets) (they stay outside the repository):

```bash
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5433;Database=BankingSystem;Username=postgres;Password=<DB_PASSWORD>" --project BankingSystem.API
dotnet user-secrets set "JWT:secretKey" "<JWT_KEY>" --project BankingSystem.API
dotnet user-secrets set "JWT:issuer" "BankingSystem" --project BankingSystem.API
dotnet user-secrets set "JWT:audience" "BankingSystem" --project BankingSystem.API
dotnet user-secrets set "CardEncryption:HashKey" "<CARD_HASH_KEY>" --project BankingSystem.API
dotnet user-secrets set "CardEncryption:EncryptionKey" "<CARD_ENCRYPTION_KEY>" --project BankingSystem.API
dotnet user-secrets set "Database:MigrateOnStartup" "true" --project BankingSystem.API
dotnet user-secrets set "Seed:AdminEmail" "<ADMIN_EMAIL>" --project BankingSystem.API
dotnet user-secrets set "Seed:AdminPassword" "<ADMIN_PASSWORD>" --project BankingSystem.API
```

Run both projects (two terminals):

```bash
dotnet run --project BankingSystem.API --launch-profile https   # https://localhost:7139  (Swagger at /swagger)
dotnet run --project BankingSystem.MVC --launch-profile https   # https://localhost:7088
```

> **Use the `https` launch profile for the website.** Its login cookie is `Secure`, so over plain `http://localhost:5063` you could log in and still appear logged out.

## Configuration reference

| Setting | Used by | Meaning |
|---|---|---|
| `ConnectionStrings:DefaultConnection` | API | PostgreSQL connection string |
| `JWT:secretKey` | API | JWT signing key, at least 32 bytes |
| `JWT:issuer`, `JWT:audience` | API | Token issuer and audience |
| `CardEncryption:EncryptionKey` | API | Base64, exactly 32 bytes (AES-256) |
| `CardEncryption:HashKey` | API | Base64, at least 32 bytes, **different** from the encryption key |
| `Cards:DefaultDailyLimit` | API | Daily limit given to every new card (`appsettings.json`, default 1000) |
| `Database:MigrateOnStartup` | API | `true` applies pending EF migrations at startup |
| `Seed:AdminEmail`, `Seed:AdminPassword`, `Seed:AdminFullName` | API | Creates the first administrator if it does not exist yet |
| `Email:Provider` | API | `Smtp`, `File` (saves each email as an `.html` file) or `None`. Default: `File` in Development, `None` elsewhere |
| `Email:WebsiteUrl` | API | Public address of the website, used in emailed links. Default in Development: `https://localhost:7088` |
| `Email:FromAddress`, `Email:FromName` | API | Sender of the emails |
| `Email:FileDirectory` | API | Folder for the `File` provider (default `dev-emails`, inside the API's folder) |
| `Email:Smtp:Host`, `Port`, `Username`, `Password`, `Security` | API | SMTP server. Port defaults to 587; `Security` is `StartTls` (default), `SslOnConnect` or `None` (local testing only) |
| `Cors:AllowedOrigins` | API | Only needed if a browser frontend calls the API directly |
| `ForwardedHeaders:TrustedNetworks` | API | Networks the website may call from, such as `172.16.0.0/12` (a list; use `ForwardedHeaders__TrustedNetworks__0` in the environment). The API then applies its per-address limits to the visitor instead of the website. The same machine is always trusted |
| `Api:BaseUrl` | MVC | Address of the API (`appsettings.json`, default `https://localhost:7139/`) |

Environment variables use `__` instead of `:` (for example `CardEncryption__HashKey`).

> **Changing the card keys later makes existing cards unreadable** (they are encrypted and looked up with these keys). Reset the database if you rotate them during development.

### Emails

In Development nothing needs to be configured: each email is saved to `BankingSystem.API/dev-emails/`. Open the file in a browser and click the link.

To send real emails, use any provider that offers SMTP and keep its credentials out of the repository:

```bash
dotnet user-secrets set "Email:Provider" "Smtp" --project BankingSystem.API
dotnet user-secrets set "Email:WebsiteUrl" "https://localhost:7088" --project BankingSystem.API
dotnet user-secrets set "Email:FromAddress" "no-reply@your-domain.com" --project BankingSystem.API
dotnet user-secrets set "Email:Smtp:Host" "<smtp host>" --project BankingSystem.API
dotnet user-secrets set "Email:Smtp:Username" "<username>" --project BankingSystem.API
dotnet user-secrets set "Email:Smtp:Password" "<password>" --project BankingSystem.API
```

Outside Development, the API starts without a provider but logs an error, because customers cannot reset a password until one is set.

## Using the application

**First run**

1. Log in with the admin e-mail and password you configured, then open the **Admin** area from the user menu (or go to `/Admin`).
2. Register a customer account in another browser or a private window. The password must have 10 or more characters, with upper and lower case letters, a digit, a symbol and at least 4 different characters.
3. As the customer: open an account and issue a card.
4. As the admin: open the customer (Admin → Customers), and **deposit** money into the account.
5. As the customer: send money to your own card, then to another customer's card by number (reveal the card first to read its number).

Generated card numbers start with `9999` and pass the Luhn check, so they can never collide with real cards.

## Running the tests

```bash
dotnet test --solution BankingSystem.slnx
```

The tests run the real services against a real PostgreSQL database, because the balance protection depends on it. With Docker running, a temporary database is started automatically. To use your own server instead, set `BANK_TESTS_DB` to its connection string; the tests create a separate database there and drop it afterwards.

## API overview

Interactive documentation: Swagger UI at `/swagger` (Development environment). Click **Authorize** and paste the `accessToken` returned by `POST /api/auth/login`.

| Area | Endpoints |
|---|---|
| **Auth** `/api/auth` | `POST register` · `login` · `refresh` · `logout` · `change-password` · `forgot-password` · `reset-password` · `confirm-email` · `resend-confirmation` |
| **Users** `/api/users` | `GET` list (admin, paged, `?search=`) · `GET me` · `GET {id}` · `PUT {id}` · `GET {id}/roles` · `POST {id}/deactivate` · `reactivate` (admin) · `POST` and `DELETE {id}/roles/{role}` (super admin) |
| **Accounts** `/api/accounts` | `POST` · `GET my` · `GET {id}` · `GET user/{userId}` · `POST {id}/freeze` · `unfreeze` · `close` · `POST {id}/block` · `unblock` (admin) |
| **Cards** `/api/cards` | `POST` · `GET my` · `GET {id}` · `GET account/{accountId}` · `POST {id}/freeze` · `unfreeze` · `close` · `POST {id}/reveal` · `GET` all (admin, paged, `?status=`) · `PUT {id}` daily limit (admin) · `POST {id}/block` · `unblock` (admin) |
| **Transactions** `/api/transactions` | `POST transfer` · `GET` mine (paged, `?page=&pageSize=`) · `GET {id}` · `GET all` (admin, paged, `?type=&status=`) · `POST deposit` · `withdraw` (admin) |
| **Audit** `/api/audit` | `GET` administrator actions (admin, paged, `?userId=`) |

`POST transfer`, `POST deposit` and `POST withdraw` accept an optional `Idempotency-Key` header (up to 64 characters, for example a GUID). Repeating a request with the same key returns the first result and moves no money; using a key again for different details returns 422 with the code `idempotency_key_reused`. Use a new key for every intended payment.

Errors are returned as RFC 7807 problem details (validation failures include a field-to-messages dictionary). Money is always `decimal` with at most two decimal places.

## Security design

| Concern | What the project does |
|---|---|
| Passwords | ASP.NET Identity, minimum 10 characters with complexity rules; lockout for 15 minutes after 5 failed attempts |
| Account recovery | Reset links work once and for 1 hour, confirmation links for 24 hours. "Forgot password" gives the same answer whether or not the email is registered, and sends at most one link per minute to an account |
| Sessions | JWT access token (30 min) plus refresh token (7 days) that rotates on every refresh. The MVC keeps both inside an encrypted, `HttpOnly`, `Secure`, `SameSite=Strict` cookie, never in JavaScript-readable storage |
| Card numbers | Encrypted with **AES-256-GCM** (versioned payload). Only the last four digits are stored in clear. A keyed **HMAC-SHA256** hash allows looking a card up by its number without decrypting anything |
| Revealing a card | `POST` only, rate limited to 5 per minute per user, response is never cached, and the page hides the number again after 30 seconds |
| Paying by card number | Format and Luhn check first; an unknown number returns the same error as any card that cannot receive money, so numbers cannot be probed; limited to 10 transfers per minute per user |
| Authorization | Role-based. Admin endpoints are protected in the controller **and** again in the service. Users can only see their own accounts, cards and transactions |
| Money integrity | PostgreSQL row versions (optimistic concurrency) protect balances; a conflicting change returns 409 instead of silently overwriting |
| Repeated requests | Every opened transfer, deposit or withdrawal form carries its own idempotency key, stored with the transaction under a unique index. A double click or a retry after a lost reply moves the money once |
| Web hardening | Anti-forgery tokens required on every POST, state changes are never GET, local-only return URLs, no-store caching for authenticated pages |
| Abuse protection | Global, login and sensitive-action rate limits, counted per user once signed in and per address before that |
| Secrets | None in the repository; user secrets locally, `.env` and environment variables in Docker |
| Observability | Structured Serilog logs; access-denied events are logged with the acting user. Administrator actions are also stored in an audit table, in the same database transaction as the change itself |

## Business rules

- A transfer needs exactly one source (account or card) and exactly one destination (account, card, card number or account number); source and destination cannot be the same.
- Source and destination must use the **same currency**. The source must have enough funds.
- When the source is a card, the sum of its transfers for the current UTC day cannot exceed its daily limit.
- Frozen, blocked, closed or expired accounts and cards can neither send nor receive money.
- An account or card can only be closed with a **zero balance**. The exception is an expired card: closing it moves its balance back to its account.
- A customer cannot close an account or card that the bank has blocked.
- Only an administrator can deposit or withdraw money, block or unblock accounts and cards, and change a card's daily limit.
- Cards are valid for 4 years from issue.
- A customer can have at most **5 open accounts**, and an account at most **3 active cards** (closed accounts and closed or expired cards do not count).

## Project structure

```text
BankingSystem/
├─ BankingSystem.Core/        entities, enums, repository interfaces
├─ BankingSystem.Data/        DbContext, repositories, EF migrations
├─ BankingSystem.Business/    services, DTOs, validators, mapping, exceptions, card encryption
├─ BankingSystem.API/         controllers, middleware, startup, Swagger
├─ BankingSystem.MVC/
│  ├─ Controllers/            customer pages
│  ├─ Areas/Admin/            administrator pages (separate layout)
│  ├─ Services/ApiClients/    typed HTTP clients, token handler, error mapping
│  ├─ ViewModels/, Views/     page models and Razor views
│  └─ wwwroot/                styles and scripts
├─ BankingSystem.Tests/       automated tests
├─ docker-compose.yml         website + API + PostgreSQL + Mailpit
├─ Dockerfile                 API image (the website has its own in BankingSystem.MVC/)
└─ .env.example               template for local secrets
```

## Known limitations and roadmap

- Customers can log in before they confirm their email address; the profile page shows whether it is confirmed.
- Emails wait in memory until they are sent, so any still waiting when the API stops are lost. The customer can ask for a new link.
- Money can only enter the bank through an administrator deposit (there is no external payment provider).
- If the website itself runs behind a proxy, it needs forwarded-header support too, or every visitor appears to have the proxy's address.

## Credits

- [Commissioner](https://github.com/kosbarts/Commissioner) and [Public Sans](https://public-sans.digital.gov) typefaces, SIL Open Font License 1.1 (license texts in `BankingSystem.MVC/wwwroot/fonts`).
- [Bootstrap](https://getbootstrap.com) and [Bootstrap Icons](https://icons.getbootstrap.com).