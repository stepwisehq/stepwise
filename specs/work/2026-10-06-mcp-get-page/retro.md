# Retrospective

Sharing the existing authorized page lookup kept the HTTP and MCP paths aligned. The adapter only needed the publication reference, existing document reconstruction, URL generation, and Markdown serializer; no new retrieval abstraction or serializer extension was needed.

Workflow placeholders work best as paragraphs followed by the original child prose. The editor schema restricts blockquote children, so inventing a wrapper would impose unnecessary layout constraints. Node attributes are dictionaries, and the two workflow node types expose different identifier keys.

Test readable content and stored publication metadata. Markdown escaping should not dictate projection assertions, and PostgreSQL timestamp precision can differ from an immediate publish response. Comparing against the persisted HTTP page metadata kept the pinning test focused on the revision clients actually read.
