# Retrospective

- ProseMirror transaction mappings cover remote presence during rebases; no
  server mapping history or changes to the collaboration package were needed.
- Metadata-only acknowledgements advance the confirmed version. Observe plugin
  view updates, not only document-content update events.
- A cadence limit alone is not backpressure. Keep only the latest pending cursor
  update while a prior invocation completes on the shared document connection.
- Presence listeners belong to the mounted lifecycle. Null selections must clear
  pending coordinates independently of document version or unsaved local steps.
- Presentation-only cursor labels should not become editor DOM text.

## Follow-ups outside this MVP

- Resolve the existing late document initialization / local-edit overwrite race.
- Add cross-instance roster semantics if deployment requires presence across
  servers; document commit signaling alone does not provide membership recovery.
- Revisit speculative-position publication only if acknowledgment-gated cursor
  latency is noticeable in real usage.
- If operational experience warrants it, distinguish a failed presence join from
  an empty room and provide a presence-only retry; currently reload/reconnect is
  needed after a join rejection on a healthy connection.

## Simplicity correction

The initial reviews justified each boolean locally but did not sufficiently
challenge the protocol that required them. Review the combined state space and
ask whether a handshake can be eliminated before approving each flag in isolation.
Use a small local union when lifecycle phases permit different data; do not merely
move independent booleans into another object or class. Automatic enrollment
supersedes the earlier suggestion for standalone presence-join retry UX.
