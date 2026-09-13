# Retrospective

The existing README explained execution mechanics but left the architect's motivation implicit. Leading with the signal/advance/persist/wait lifecycle makes the persistence, interpreter, and worker responsibilities easier to understand.

Reentrancy and retained inter-step data are foundations for debugging; they do not establish complete historical replay or safe repetition of external effects. Future retry or fork work should define the saved context needed at a chosen boundary and how repeated tasks affect external systems. Those capabilities remain separate implementation work.

Keep guiding principles focused on intent. Explain execution mechanics in the lifecycle, architectural choices with component responsibilities, and proposed debugging operations alongside their current support. This gives readers a progression from motivation to behavior to implementation without loading caveats into the opening principles.

The code reconciliation identified concrete requirements behind recovery: reset task completion/error state, reschedule work, define invocation-local reports, and decide which signal and rendered-input history to retain. Direct creation also needs the same atomic state/job boundary as resumption. These are suggested follow-ups, not implemented changes.
