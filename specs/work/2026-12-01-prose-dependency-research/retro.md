# Research lessons

- Namespace names are insufficient evidence of project ownership: the remote StepWise.ProseMirror package exports StepWise.Prose namespaces.
- A service can remain an expensive runtime dependency even when all of its primary algorithms have no callers. Here, schema lookup initializes V8 and the embedded JavaScript bundle.
- Preserve the distinction between application JSON contracts and a library's typed collaboration objects. Similar names do not imply equivalent transport behavior.
- Existing direct schema construction in parser tests supplies a concrete managed path; no new general editing abstraction is needed.
- Keep archived source preservation separate from active application/build dependency retirement. The previous CI-only workaround intentionally deferred this decision.

The bounded dependency cleanup is implemented and tracked in the [work record](README.md). Consider the package upgrade and text-coalescing workaround independently. Future V8 services can start from the preserved local source without restoring its dependency to the document feature.
