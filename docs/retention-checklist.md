# Retention checklist

Operator list for this lab. It is not a record of processing activities and it is not legal advice. The library does not delete data and does not start a retention clock.

Before a personal-data write:

- [ ] Home region is `EU`, `AU`, or `US`, and it is stored with the record.
- [ ] Strict mode is on for a workload whose home is EU or AU.
- [ ] `EnsureWrite` was called with the destination region.
- [ ] A cross-region write was refused, or the caller already holds a lawful transfer basis outside this library.
- [ ] Log lines passed through `PiiRedactor.Redact` before they were emitted.
- [ ] The retention period is defined by the caller. This repository has no deletion job.
- [ ] EU: the purpose of the write is specified. Storage limitation under Article 5(1)(e) stays with the operator.
- [ ] EU: a Chapter V tool (an adequacy decision, Standard Contractual Clauses, or another Article 49 condition) is outside this repository.
- [ ] AU: the APP 8 cross-border assessment stays with the entity. A refused write is the control this library provides.
- [ ] AU: APP 11.2 destruction or de-identification, once the information is no longer needed, stays with the operator.
- [ ] Backups and replicas sit in the home region, or the same `EnsureWrite` check covers them.
- [ ] Redaction tokens cannot be reversed. The original email or phone number is not written next to the redacted line.
