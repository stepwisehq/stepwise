# Development certificates outside worktrees

Status: complete

## Scope and findings

The primary AppHost started PostgreSQL successfully, but both Kestrel and Vite
exited because they read missing `stepwise.local.crt` / `stepwise.local.key`
files from the repository root. The same requirement affected fresh worktrees.
The Linux user had a valid .NET development certificate, but OpenSSL could not
find its trust directory.

## Implementation

- Remove the development/test Kestrel certificate overrides. ASP.NET Core uses
  the user's development certificate and inherits the existing HTTPS endpoint.
- Opt Vite into Aspire's `WithHttpsDeveloperCertificate()`. Aspire 13.5.3 changes
  the existing `http` endpoint's scheme to HTTPS and generates the Vite wrapper;
  the endpoint retains its name and primary port 5001. No second endpoint is added.
- Remove manual certificate reads from Vite. The private key remains in the user
  certificate store; Aspire exports a per-resource PFX under its temporary DCP
  directory outside the repository.
- Document `aspire certs trust`, Linux `SSL_CERT_DIR`, and remote browser trust.
  Development URLs use `localhost`; `stepwise.local` is no longer covered.
- On this machine, run `aspire certs trust` and add the trust directory to
  `~/.bashrc` before its noninteractive-shell return, with duplicate protection.

Primary PostgreSQL settings and isolated storage behavior are unchanged.

## Validation and review

- Reproduced both original file-not-found startup errors.
- Started the primary stack and a fresh detached worktree concurrently.
- Primary: UI 5001, server 5000, PostgreSQL 5432, SMTP UI 3000; all healthy.
- Isolated: UI 45747, server 45091, PostgreSQL 45145, SMTP UI 44863; all healthy.
  PostgreSQL had no mounted persistent volume.
- Verified HTTPS with certificate validation enabled for both UI roots and
  `/api/v1/auth`: HTTP 200, including all three provisioned development users.
- Same-origin development login through the isolated Vite proxy returned 200.
- Confirmed both Vite certificate exports were under `/tmp/aspire-dcp*/`.
- Vite configuration TypeScript check passed; all four UI tests passed.
- Reviewed Aspire 13.5.3 source to verify the endpoint name, generated wrapper,
  and temporary certificate export behavior. No dependency upgrade was needed.
- A fresh login shell passed `dotnet dev-certs https --check --trust` and an
  HTTPS API request without a per-command trust override.
- Stopped both validation AppHosts and removed the temporary worktree. The
  primary persistent PostgreSQL resource was preserved.

Browser trust on a separate client machine requires trusting this machine's
public certificate there; this cannot be established by Linux trust setup alone.

## Legacy cleanup

Removed the remaining StepWise mkcert leaf files from the old
`streamlining-dev-authentication` directory (certificate only) and the
`dotnet-restore-command` worktree (certificate and key). A search of
`~/projects` found no remaining `stepwise.local.crt` / `stepwise.local.key`
files. The primary UI still returned HTTPS 200 with certificate validation.
Older branches need this configuration fix before their next full-stack launch.

After confirming the mkcert CA was unused by other projects, removed its
`rootCA.pem` and `rootCA-key.pem` files and the empty `~/.local/share/mkcert`
directory. The CA was absent from the Linux system trust bundle and had no
installed local trust anchor. The .NET trust check and primary UI HTTPS request
still passed after removal. Retained the Git ignore entries that prevent
accidentally committing old private keys.

## PR review

Reviewed all changed files against the inherited Kestrel settings, Aspire 13.5.3
Vite behavior, and the existing frontend proxy configuration. No blocking issues
found. Documented that standalone Vite uses HTTP and Aspire owns HTTPS injection.

Pre-PR checks: AppHost build (including server dependencies) passed with zero
warnings and errors; the Vite configuration type-check and `git diff --check`
passed. The earlier concurrent-stack HTTPS/login checks and four passing UI tests
cover the runtime configuration change. Machine-local trust setup and deletion of
ignored legacy certificate files are documented here but are not Git changes.
