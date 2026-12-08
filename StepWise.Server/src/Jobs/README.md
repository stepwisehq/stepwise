# Jobs

Jobs owns the persistent queue, its EF mapping, and receipt-fenced visibility operations. It does not know about Runner instances, workflow state, attempts, or execution replay policy.

Keys/paths and any consumer payload are opaque to Jobs: the consuming feature owns their meaning and encoding. Use that envelope for consumer-specific routing/context instead of adding consumer-specific queue columns or copying job metadata into another feature. The receipt and visibility remain queue-managed operations, not fields whose meaning a consumer defines. This slice needs only the existing task key; it adds no payload schema or consumer metadata.

[JobService](JobService.cs) exposes scheduling, receiving by kind, visibility renewal, acknowledgement, organization/kind/key-scoped deletion, and an exact current-receipt check. Each delivery has a fresh receipt; visibility expiry permits redelivery. Duplicate keys are allowed. The receipt is the authority for that checkout; no separate consumer ID is required. Consumers may retain its original value for durable correlation without changing queue semantics.

Receive uses a short transaction and `FOR UPDATE SKIP LOCKED`. Renewal and acknowledgement lock the message and compare its current receipt and visibility against database time. Expired or superseded receipts cannot regain ownership. These operations join an existing transaction or own a short transaction when called independently. Higher-level features compose queue operations with their own persistence changes in the shared transaction.

The workflow consumer deliberately receives before acquiring a run lock. Activation then locks the run and conditionally renews the receipt in the same transaction as recording the attempt. This avoids holding a queue lock while waiting on a workflow lock. A crash between receive and activation only postpones redelivery; it does not record an execution attempt.

`IsCurrentReceipt` checks whether that exact receipt is still unexpired for the organization, kind, and key. It does not receive, renew, or acknowledge work. Higher-level features interpret a false result; each mutating operation still validates its own receipt rather than trusting an earlier read.
