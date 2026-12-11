# FSL license

Status: complete
Started: 2026-12-11

## Scope and changes

Apply FSL-1.1-ALv2 using the standard
[upstream template](https://github.com/getsentry/fsl.software/blob/main/FSL-1.1-ALv2.template.md)
with the notice `Copyright 2023-2026 StepWise contributors`.
Align the existing Server and Prose npm license declarations and Server lockfile.
Keep the root README and third-party license notices unchanged.

## Validation

- Compare the license with the upstream template after notice substitution.
- Parse changed JSON and confirm that only license values change.
- Review the scoped diff; no application tests are needed.
