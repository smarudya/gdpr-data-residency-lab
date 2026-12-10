# Architecture — gdpr-data-residency-lab

> Portfolio lab for senior cloud / platform roles. A code sample, not a legal opinion or certification.

## 1. Context

Personal data has a **home region** (EU or AU in this lab). Two things must hold for every write path:

1. the write lands only in the home region unless someone made an explicit, visible decision otherwise;
2. operational telemetry (logs) does not become a shadow copy of personal data.

## 2. Components

```mermaid
flowchart TB
    subgraph Host[Trust boundary: GdprDataResidency.Api - thin sample host]
        MW[Correlation id + security headers]
        EP[POST /records]
        EH[ResidencyExceptionHandler<br/>403 / 400 problem details]
        MW --> EP
        EP -.throws.-> EH
    end
    subgraph Lib[GdprDataResidency library]
        RP[ResidencyPolicy<br/>fail closed in strict mode]
        PR[PiiRedactor<br/>email + phone]
    end
    EP -->|EnsureWrite target| RP
    EP -->|Redact before logging| PR
    EP --> Store[(in-memory store<br/>stands in for a regional DB)]
    EP --> Logs[(logs / telemetry<br/>often a different region)]
```

| Piece | Role |
|---|---|
| `ResidencyPolicy` | Refuses a write whose target region ≠ home when strict. Home is server configuration (`Residency:HomeRegion`), never request input. Invalid config fails at startup. |
| `PiiRedactor` | Replaces emails and phone numbers in log text. Applied before the logger sees the value. |
| `GdprDataResidency.Api` | Shows both at an HTTP boundary; the response never echoes the email. |

## 3. Trust boundaries

| Boundary | Risk | Control |
|---|---|---|
| Client → API | request asks to store data in another region | `EnsureWrite` → `403` problem details |
| Client → API | out-of-range region values (`99`) | `400`, not a 500 |
| API → logs | logs shipped to a central (possibly non-EU) workspace contain PII | redaction before logging; test asserts the raw email never appears |
| API → client | response bodies cached by proxies or stored in client logs | response omits the email |

## 4. Lab vs production

| Area | Lab | Production |
|---|---|---|
| Region decision | label comparison | per-tenant region pinned in the control plane; storage accounts / DBs deployed per region; Azure Policy "Allowed locations" |
| Redaction | email + phone regex | structured logging with data-classification attributes and `Microsoft.Extensions.Compliance.Redaction`, tested against a real log corpus |
| Transfers | strict refuses | documented transfer mechanism (SCCs, adequacy) recorded per data flow |
| Retention | checklist | automated deletion / lifecycle policies with evidence |

Decision record: [ADR-001](ADR-001-data-residency.md). Retention: [retention-checklist.md](retention-checklist.md).
