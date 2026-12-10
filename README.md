# GDPR data residency lab

.NET 8 library with two controls a reviewer can run:

1. `PiiRedactor` replaces email addresses and telephone numbers in log text.
2. `ResidencyPolicy` refuses a personal-data write when strict mode is on and the target region is not the record's home region.

Home and target are `EU`, `AU`, or `US`. The caller supplies both.

## What this repository is

A portfolio lab: a class library, a thin sample API host, tests, and a GitHub Actions workflow on .NET 8.

## Architecture

```mermaid
flowchart LR
    Client([client]) -->|POST /records| API[GdprDataResidency.Api]
    API -->|EnsureWrite target| Policy[ResidencyPolicy<br/>home = server config]
    API -->|Redact| Redactor[PiiRedactor]
    Redactor --> Logs[(logs)]
    Policy -->|home region only| Store[(regional store)]
    Policy -.->|cross-region| Refuse[403 problem details]
```

Full write-up (trust boundaries, lab vs production): [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md).

### Sample host

```bash
dotnet run --project src/GdprDataResidency.Api
curl -X POST localhost:5000/records -H "Content-Type: application/json" \
     -d '{"subjectEmail":"ada@lab.example","targetRegion":"EU"}'   # 201, email not echoed, log shows [REDACTED_EMAIL]
curl -X POST localhost:5000/records -H "Content-Type: application/json" \
     -d '{"subjectEmail":"ada@lab.example","targetRegion":"US"}'   # 403 problem details
```

`Residency:HomeRegion` (default `EU`) and `Residency:Strict` (default `true`) come from configuration; a missing or unknown home region stops the app at startup. Tests assert the raw email never reaches any log line.

Hold the lab to these limits:

- Redaction covers email addresses and telephone numbers. Names, postal addresses, government identifiers, and numbers written as words stay in the string.
- A separated token of eight or more digits that contains a three-digit run can be redacted even when it is not a phone number. ISO dates (`2026-12-10`) and bare digit strings are left as they are.
- `EnsureWrite` compares two labels. It does not place bytes in an EU or Australian region, encrypt them, or delete them when a retention period ends.
- Strict mode throws `CrossRegionWriteException`. `strict: false` allows the write. A caller that skips `EnsureWrite` skips the guard. Both choices are visible at the call site.
- This lab is a code sample. It is not a legal opinion, a certification, or a record of processing activities.

## EU

| Lab behaviour | GDPR anchor |
| --- | --- |
| Strict mode refuses a write whose target region is not home | Chapter V governs transfers. The lab fails closed and leaves the lawful-transfer decision with the caller. |
| `PiiRedactor` on log text | Article 5(1)(c) data minimisation and Article 32 security, limited to email and phone in logs. |
| [Retention checklist](docs/retention-checklist.md) | Article 5(1)(e) storage limitation, as an operator checklist. |

Standard Contractual Clauses, adequacy decisions, and Article 49 derogations stay with the caller. The `US` enum value names a cross-border target. An Article 45 adequacy decision is a separate legal act.

## Australia

| Lab behaviour | Privacy Act anchor |
| --- | --- |
| Strict mode refuses a write whose target region is not home | APP 8 cross-border disclosure of personal information. A refused write is the control this library provides. The APP 8 assessment stays with the entity. |
| `PiiRedactor` on log text | APP 11 security of personal information, limited to email and phone in logs. |
| Retention checklist | APP 11.2 destruction or de-identification once the information is no longer needed. |

The Australian Privacy Principles apply to APP entities. Whether a given entity is covered is outside this repository.

## Use

```csharp
var policy = new ResidencyPolicy(DataRegion.EU, strict: true);
policy.EnsureWrite(DataRegion.EU);

var line = PiiRedactor.Redact("ada@lab.example called +61 412 345 678");
```

`policy.EnsureWrite(DataRegion.US)` throws `CrossRegionWriteException` while strict mode is on.

## Tests

```bash
dotnet test
```

Requires the .NET 8 SDK. `global.json` selects the 8.0 feature band.

## Docs

- [Architecture](docs/ARCHITECTURE.md)
- [ADR-001: Fail closed on cross-region writes](docs/ADR-001-data-residency.md)
- [Retention checklist](docs/retention-checklist.md)

## CI

`.github/workflows/ci.yml` runs `dotnet test` on `ubuntu-latest` with the .NET 8 SDK.

## Portfolio map

This repo is one of ten **portfolio labs for senior cloud / platform roles** (.NET 8, Azure, platform engineering).
Each lab is deliberately scoped and lists its limits; none claims to be a production system.

| Pack | Repo | Focus |
|---|---|---|
| Cloud engineering | [azure-orders-microservice](https://github.com/smarudya/azure-orders-microservice) | Orders API, transactional outbox, Service Bus, problem details |
| Cloud engineering | [dotnet-aci-k8s-lab](https://github.com/smarudya/dotnet-aci-k8s-lab) | Hardened container, Kubernetes probes, HPA, PDB, network policy |
| Cloud engineering | [iac-azure-bicep-terraform](https://github.com/smarudya/iac-azure-bicep-terraform) | Bicep + Terraform, naming and cost-tag conventions, mock-provider tests |
| Cloud engineering | [cloud-observability-demo](https://github.com/smarudya/cloud-observability-demo) | OpenTelemetry, KQL, SLIs/SLOs, burn-rate alerts, incident runbook |
| Cloud engineering | [ai-assist-api-azure](https://github.com/smarudya/ai-assist-api-azure) | Azure OpenAI assist API, per-client rate limits, request size limits |
| Institutional | [entra-oidc-secure-api](https://github.com/smarudya/entra-oidc-secure-api) | Entra ID / OIDC resource server, exact-scope policies, JWKS |
| Institutional | [multi-tenant-saas-dotnet](https://github.com/smarudya/multi-tenant-saas-dotnet) | Tenant isolation, per-tenant quotas and rate limits |
| Institutional | [event-payments-saga](https://github.com/smarudya/event-payments-saga) | Idempotent payments, saga + compensation, outbox, audit |
| Institutional | [gdpr-data-residency-lab](https://github.com/smarudya/gdpr-data-residency-lab) | Fail-closed data residency, PII log redaction |
| Institutional | [platform-golden-path](https://github.com/smarudya/platform-golden-path) | Service template, shared HTTP baseline (ADR-0002), CODEOWNERS |

Every ASP.NET Core API in the portfolio follows the same HTTP baseline: `X-Correlation-ID`, security headers,
RFC 7807 problem details and `/health` + `/ready` probes
([ADR-0002](https://github.com/smarudya/platform-golden-path/blob/main/docs/adr/0002-service-baseline.md)).
