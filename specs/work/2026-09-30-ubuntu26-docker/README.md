# Ubuntu 26.04 Docker images

Status: Complete

## Scope and implementation

- Upgrade the final Ubuntu base in both the [manual server Dockerfile](../../../server/Dockerfile) and the [root CI Dockerfile](../../../Dockerfile) to 26.04. Use the matching `resolute-curl` installer image for the manual build.
- Preserve the manual runtime downloads, SHA-512 checks, .NET/ASP.NET Core 10.0.11 versions, published artifact paths, and existing runtime user configuration.
- Remove the stale commented-out dependency list, redundant section comments, and unused final-stage runtime arguments. Use current Docker `ENV` and stage-alias syntax.
- Explicitly install `adduser` and `libgssapi-krb5-2`, which were present in the previous base image but absent from the inspected 26.04 image. Install packages before creating the runtime user in the root Dockerfile.
- Select Bash for manual-build `RUN` instructions through Docker's `SHELL` directive instead of reconfiguring the system's `/bin/sh` through debconf.
- Replace the removed `addgroup user group` operation with `usermod -aG` to preserve the manual image's existing supplementary group membership.

## Validation and review

- Confirmed the 26.04 base includes libc, libgcc, libstdc++, OpenSSL, and zlib. ICU remains omitted because the server enables invariant globalization, as supported by the [.NET 10 dependency guidance](https://github.com/dotnet/core/blob/main/release-notes/10.0/dotnet-dependencies.md).
- Built both complete Dockerfiles successfully using a temporary framework-dependent ASP.NET Core probe as the published payload. The manual build also passed both runtime archive checksum checks with the new installer base.
- Ran each image using its default command and configured `stepwise` user: .NET 10.0.11 started, Kestrel served an HTTP request successfully, RSA signing and verification exercised OpenSSL, and an HTTPS request to Microsoft's release metadata endpoint verified TLS and certificate trust.
- The first manual build exposed removal of `addgroup user group` in the newer package; the replacement passed the subsequent complete build and runtime checks.
- Reviewed the diff and passed `git diff --check`. Validation covers image construction and runtime compatibility; the full StepWise application and its external services were not started.
