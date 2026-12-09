# Signaling

The singleton `SignalBus` delivers typed, in-process notifications. `PgNotifyService`
bridges them across instances using PostgreSQL LISTEN/NOTIFY on `stepwise_signals`.
Program registers the infrastructure with `AddStepWiseSignaling()` after database
registration. It uses scopes from the existing pooled application DbContext,
so transport connections use the same database configuration as application data.

## Feature ownership

Define records deriving from `Signal` in the owning feature. Register each in that
feature's `AddStepWise…` method with a stable, versioned wire name:

```csharp
services.AddSignal<DocumentCommitted>("documents.committed.v1");
```

Publish with `signals.Publish(new DocumentCommitted(docId, version))` after the
transaction commits. Subscribe with `signals.Subscribe<DocumentCommitted>(handler)`
and dispose the subscription when its owner stops. A singleton hosted service is
appropriate for an application-wide subscriber; create a DI scope inside its
handler when accessing scoped services. See [Documents](../Documents/DocumentSignals.cs)
and its [registration](../Documents/DocumentsFeature.cs).

The shared serializer composes feature registrations using System.Text.Json
polymorphism, without central derived-type attributes or assembly scanning. Wire
names must be unique; incompatible payload changes need a new versioned name.
Unregistered types are not transported. Unknown or malformed incoming types are
logged and skipped without ending the listener.

The bus stamps local signals with an ID, originating client ID, and assembly
informational version. Remote signals retain their identity and are not forwarded
back to PostgreSQL. Documents keeps its existing awaited local hub broadcast and
uses its relay only for remote commits. The signal contains document ID and version,
not document content; the relay loads the saved commit and sends it only to the
existing authorized write group. Duplicate hub submissions still rebroadcast the
saved commit, as before.

## Delivery contract

These are best-effort notifications, not a durable queue or a SignalR backplane.
Subscribers may run concurrently; delivery is not globally ordered. A failed handler
is logged without preventing other handlers from receiving the signal. Publishers
do not await asynchronous handlers. PostgreSQL disconnects reconnect with backoff;
notifications missed while disconnected or during startup are not replayed. A failed
send can lose that notification. Document clients retain their existing sync path.

Keep payloads small (PostgreSQL's NOTIFY limit is less than 8,000 bytes). Use IDs to
reload durable state rather than transmitting content. Do not use this bus for work
that must execute reliably; use the persistent Jobs queue for that.
