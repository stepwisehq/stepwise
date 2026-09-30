-- Read-only report for ownership relationships protected by this work item.
-- An empty result means no mismatches were found. Repair decisions are intentionally left to an operator.

WITH ownership_issues AS (
    SELECT
        'runbook_parent_organization' AS issue,
        child.id::text AS resource_id,
        parent.id::text AS related_id,
        child.org_id AS resource_org_id,
        parent.org_id AS related_org_id,
        jsonb_build_object(
            'resource_workspace_id', child.workspace_id,
            'related_workspace_id', parent.workspace_id
        ) AS context
    FROM runbooks child
    JOIN runbooks parent ON parent.id = child.parent_id
    WHERE child.org_id IS DISTINCT FROM parent.org_id

    UNION ALL

    SELECT
        'runbook_parent_workspace',
        child.id::text,
        parent.id::text,
        child.org_id,
        parent.org_id,
        jsonb_build_object(
            'resource_workspace_id', child.workspace_id,
            'related_workspace_id', parent.workspace_id
        )
    FROM runbooks child
    JOIN runbooks parent ON parent.id = child.parent_id
    WHERE child.workspace_id IS DISTINCT FROM parent.workspace_id

    UNION ALL

    SELECT
        'runbook_workspace_organization',
        runbook.id::text,
        workspace.id::text,
        runbook.org_id,
        workspace.org_id,
        jsonb_build_object('workspace_id', runbook.workspace_id)
    FROM runbooks runbook
    JOIN workspaces workspace ON workspace.id = runbook.workspace_id
    WHERE runbook.org_id IS DISTINCT FROM workspace.org_id

    UNION ALL

    SELECT
        'workflow_revision_organization',
        concat(revision.workflow_id, ':', revision.revision),
        workflow.id::text,
        revision.org_id,
        workflow.org_id,
        jsonb_build_object('revision', revision.revision)
    FROM wf_revisions revision
    JOIN workflows workflow ON workflow.id = revision.workflow_id
    WHERE revision.org_id IS DISTINCT FROM workflow.org_id

    UNION ALL

    SELECT
        'publication_runbook_organization',
        publication.id::text,
        runbook.id::text,
        publication.org_id,
        runbook.org_id,
        '{}'::jsonb
    FROM runbook_publications publication
    JOIN runbooks runbook ON runbook.id = publication.runbook_id
    WHERE publication.org_id IS DISTINCT FROM runbook.org_id

    UNION ALL

    SELECT
        'publication_document_organization',
        publication.id::text,
        document.id::text,
        publication.org_id,
        document.org_id,
        jsonb_build_object('document_version', publication.doc_snapshot_version)
    FROM runbook_publications publication
    JOIN docs document ON document.id = publication.doc_snapshot_doc_id
    WHERE publication.org_id IS DISTINCT FROM document.org_id

    UNION ALL

    SELECT
        'publication_workflow_revision_organization',
        publication.id::text,
        concat(revision.workflow_id, ':', revision.revision),
        publication.org_id,
        revision.org_id,
        jsonb_build_object('workflow_revision', publication.workflow_revision)
    FROM runbook_publications publication
    JOIN wf_revisions revision
        ON revision.workflow_id = publication.workflow_id
        AND revision.revision = publication.workflow_revision
    WHERE publication.org_id IS DISTINCT FROM revision.org_id

    UNION ALL

    SELECT
        'document_attachment_organization',
        attachment.id::text,
        document.id::text,
        attachment.org_id,
        document.org_id,
        jsonb_build_object('file_id', attachment.file_id)
    FROM attachments attachment
    JOIN docs document ON document.id = attachment.doc_id
    WHERE attachment.org_id IS DISTINCT FROM document.org_id

    UNION ALL

    SELECT
        'document_attachment_file_organization',
        attachment.id::text,
        file.id::text,
        attachment.org_id,
        file.org_id,
        jsonb_build_object('document_id', attachment.doc_id)
    FROM attachments attachment
    JOIN files file ON file.id = attachment.file_id
    WHERE attachment.doc_id IS NOT NULL
      AND attachment.org_id IS DISTINCT FROM file.org_id
)
SELECT
    issue,
    resource_id,
    related_id,
    resource_org_id,
    related_org_id,
    context
FROM ownership_issues
ORDER BY issue, resource_id, related_id;
