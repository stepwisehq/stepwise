# Notes

- The formatting cache is not needed for exact positions: live ProseMirror state
  retains the selection after the assistant composer receives focus.
- Keep the editing tool generic. Model interpretation of node types and positions
  is part of the experiment, including with the Qwen development model.
- Use the same ProseMirror history package version as Tiptap so history plugin keys
  remain shared and assistant edits can be isolated correctly for undo.
- Potential follow-ups after evaluation: bounded context reads for large documents,
  structured content/attribute edits, and transaction mapping for concurrent edits.

- Live Qwen succeeded at cursor/selection edits but expanded a word replacement into
  a sentence and duplicated the remaining paragraph. Keep deterministic tool tests
  and opt-in model evaluations separate; model failures are useful POC findings.
- The shared vLLM instance may be reachable on its existing mapped port rather than
  the README's example port. Reuse that instance; do not load a model per worktree.
- After changing and then aligning ProseMirror dependencies while Vite was running,
  its cached bundles held incompatible class instances. Restarting just the UI with
  a fresh optimizer cache restored the existing editor without source changes.
- Verify provider-bound tool schemas across client-tool continuations, not only
  frontend declarations. AGUI 1.0.0 drops argument metadata when building result
  proxies; strict generation alone cannot repair that lost contract. Keep the
  regression around the real adapter's serialized HTTP payload.
