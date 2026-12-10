# GDPR data residency lab

.NET 8 library with two controls a reviewer can run:

1. `PiiRedactor` replaces email addresses and telephone numbers in log text.
2. `ResidencyPolicy` refuses a personal-data write when strict mode is on and the target region is not the record's home region.

Home and target are `EU`, `AU`, or `US`. The caller supplies both.

## What this repository is

A portfolio lab: a class library, unit tests, and a GitHub Actions workflow on .NET 8.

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

- [ADR-001: Fail closed on cross-region writes](docs/ADR-001-data-residency.md)
- [Retention checklist](docs/retention-checklist.md)

## CI

`.github/workflows/ci.yml` runs `dotnet test` on `ubuntu-latest` with the .NET 8 SDK.
