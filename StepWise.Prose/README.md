# StepWise.Prose

This project retains the original ClearScript/V8 ProseMirror integration as a
reference and a starting point for future services that need V8. Its C#, TypeScript,
schemas, project file, package manifest, and local lockfile remain here.

The running application uses the `StepWise.ProseMirror` NuGet package directly.
This project is excluded from the main solution, server project references, pnpm
workspace, and CI. Normal application restore, build, and startup need no bundle
from this directory.

## Opt-in development

From the repository root, install this project's JavaScript dependencies separately
from the workspace and generate the bundle before invoking MSBuild:

```bash
pnpm --ignore-workspace --dir StepWise.Prose install --no-lockfile
pnpm --ignore-workspace --dir StepWise.Prose build
dotnet restore StepWise.Prose/StepWise.Prose.csproj -m:1
dotnet build StepWise.Prose/StepWise.Prose.csproj -m:1 --no-restore
```

The retained local lockfile predates the current manifest and pnpm version;
`--no-lockfile` avoids rewriting it during exploratory setup. These opt-in installs
resolve the manifest's original version ranges independently of the main workspace.
The retained .NET project restores its own `StepWise.ProseMirror` 0.1.1 reference;
the application's package reference does not apply to this standalone build.

Prebuilding is necessary because the project discovers embedded bundle resources
before its TypeScript build target runs. Regenerate the bundle explicitly after
changing TypeScript, rather than relying on that target's limited input tracking.
The retained code is reference material, not an actively maintained V8 service API.
