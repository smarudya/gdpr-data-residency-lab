# ADR-001: Fail closed on cross-region writes

## Status

Accepted for this lab. This is not an organisational standard.

## Context

Personal data in this lab has a home region: EU, AU, or US. A write into a different region is a transfer. GDPR Chapter V and Australian Privacy Principle 8 both treat a cross-border disclosure as its own act. The library cannot decide that a transfer is lawful. It can refuse the write when the caller turns strict mode on.

## Decision

- `DataRegion` is `EU`, `AU`, or `US`. The value `0` is undefined so an unset field is not silently `EU`.
- `ResidencyPolicy` stores the home region and the strict flag. The caller passes the target region to `EnsureWrite`.
- Strict mode throws `CrossRegionWriteException` when the target is not the home region. The exception names both regions and carries no personal data.
- Strict mode off allows the write. That mode is for tests and for a caller that has already applied its own transfer control. This library does not check that control.
- Log text goes through `PiiRedactor.Redact` before it is stored. Redaction covers email addresses and telephone numbers.
- The guard compares labels the caller supplies. It does not locate a server, a database, or a backup.

## Consequences

- An EU or AU workload constructed with `strict: true` cannot complete a cross-region write through `EnsureWrite`.
- A caller can pass `strict: false` or skip `EnsureWrite`. Both choices are visible at the call site.
- The `US` value gives a cross-border target a name. It is not a finding that US law is adequate under GDPR Article 45.
- Regex redaction misses names, addresses, identifiers, and numbers written as words. It can also redact a non-phone token that looks like a separated number of eight or more digits with a run of three digits. ISO dates and bare digit strings are kept.

## Non-goals

Standard Contractual Clauses, transfer impact assessments, retention deletion, encryption, key management, and data-centre placement. The [retention checklist](retention-checklist.md) is an operator list. It is not a deletion engine.
